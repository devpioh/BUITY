using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

namespace Buity.Core
{
    // Calls and hook continuations belong to one execution context.
    public sealed class UILifecycle
    {
        private readonly IUILifecycleHooks hooks;
        private readonly UILifetime instance = new UILifetime();
        private UILifetime? display;
        private UIHandle? handle;
        private OpenRequest? opening;
        private OpenRequest? pending;
        private TaskCompletionSource<bool>? closing;
        private TaskCompletionSource<bool>? disposal;
        private bool running;
        private CancellationTokenSource? openingCancellation;
        private readonly List<Exception> cancellationErrors = new List<Exception>();

        public UILifecycle(IUILifecycleHooks hooks)
        {
            this.hooks = hooks ?? throw new ArgumentNullException(nameof(hooks));
        }

        public UILifecycleState State { get; private set; } = UILifecycleState.Created;

        private static TaskCompletionSource<bool> Completion() =>
            new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);

        private sealed class OpenRequest
        {
            internal readonly TaskCompletionSource<IUIHandle> Result =
                new TaskCompletionSource<IUIHandle>(TaskCreationOptions.RunContinuationsAsynchronously);
            internal readonly CancellationToken Owner;

            private readonly CancellationTokenRegistration pendingCancellation;

            internal OpenRequest(CancellationToken owner)
            {
                Owner = owner;
                if (owner.CanBeCanceled)
                    pendingCancellation = owner.Register(() => Result.TrySetCanceled(owner));
            }

            // Once started, cancellation must wait for rollback before completing the task.
            internal void StopWaiting() => pendingCancellation.Dispose();
        }

        public Task OpenAsync(CancellationToken cancellation = default) =>
            OpenHandleAsync(cancellation);

        internal Task<IUIHandle> OpenHandleAsync(CancellationToken cancellation)
        {
            if (cancellation.IsCancellationRequested) return Task.FromCanceled<IUIHandle>(cancellation);
            if (disposal != null)
                return Task.FromException<IUIHandle>(new ObjectDisposedException(nameof(UILifecycle)));

            if (closing == null && State != UILifecycleState.Closing)
            {
                if (State == UILifecycleState.Opened) return Task.FromResult<IUIHandle>(handle!);
                if (opening != null && !openingCancellation!.IsCancellationRequested)
                    return Join(opening.Result.Task, cancellation);
            }

            if (pending != null && !pending.Owner.IsCancellationRequested)
                return Join(pending.Result.Task, cancellation);

            CancelPending();
            var request = pending = new OpenRequest(cancellation);
            Run();
            return request.Result.Task;
        }

        // A joining caller can stop waiting without cancelling the owner's operation.
        private static Task<IUIHandle> Join(Task<IUIHandle> operation, CancellationToken token) =>
            token.CanBeCanceled ? WaitForCallerAsync(operation, token) : operation;

        private static async Task<IUIHandle> WaitForCallerAsync(Task<IUIHandle> operation, CancellationToken token)
        {
            var cancelled = new TaskCompletionSource<IUIHandle>(TaskCreationOptions.RunContinuationsAsynchronously);
            using var registration = token.Register(() => cancelled.TrySetCanceled(token));
            var completed = await Task.WhenAny(operation, cancelled.Task);
            return await completed;
        }

        public Task CloseAsync(CancellationToken cancellation = default)
        {
            if (cancellation.IsCancellationRequested) return Task.FromCanceled(cancellation);
            CancelPending();
            if (closing != null) return closing.Task;
            if (State == UILifecycleState.Created || State == UILifecycleState.Closed ||
                State == UILifecycleState.Disposed) return Task.CompletedTask;

            var request = closing = Completion();
            CancelOpening();
            Run();
            return request.Task;
        }

        public Task DisposeAsync()
        {
            if (disposal != null) return disposal.Task;
            disposal = Completion();
            CancelPending();
            CancelOpening();
            Run();
            return disposal.Task;
        }

        private void CancelPending()
        {
            pending?.StopWaiting();
            pending?.Result.TrySetCanceled();
            pending = null;
        }

        private void CancelOpening()
        {
            try { openingCancellation?.Cancel(); }
            catch (Exception error) { cancellationErrors.Add(error); }
        }

        private void Run()
        {
            if (running) return;
            running = true;
            _ = DrainAsync();
        }

        // Only this loop starts transitions. Hooks may submit further requests while awaited.
        private async Task DrainAsync()
        {
            try
            {
                while (State != UILifecycleState.Disposed)
                {
                    if (closing != null || disposal != null)
                        await CloseCoreAsync();
                    else if (pending != null)
                        await OpenCoreAsync(pending);
                    else
                        break;
                }
            }
            finally { running = false; }
        }

        private async Task OpenCoreAsync(OpenRequest request)
        {
            pending = null;
            request.StopWaiting();
            if (request.Owner.IsCancellationRequested)
            {
                request.Result.TrySetCanceled(request.Owner);
                return;
            }

            opening = request;
            using var source = CancellationTokenSource.CreateLinkedTokenSource(request.Owner);
            openingCancellation = source;
            Exception? failure = null;
            try
            {
                if (State == UILifecycleState.Created)
                {
                    State = UILifecycleState.Initializing;
                    await hooks.OnInitializeAsync(instance);
                    State = UILifecycleState.Closed;
                }

                if (!source.IsCancellationRequested)
                {
                    State = UILifecycleState.Opening;
                    display = new UILifetime();
                    await hooks.OnOpenAsync(display, source.Token);
                }
            }
            catch (OperationCanceledException) when (source.IsCancellationRequested &&
                                                     State == UILifecycleState.Opening) { }
            catch (Exception error) { failure = error; }

            openingCancellation = null;
            opening = null;
            if (failure == null && !source.IsCancellationRequested)
            {
                State = UILifecycleState.Opened;
                handle = new UIHandle(this);
                request.Result.SetResult(handle);
                return;
            }

            bool initializationFailed = State == UILifecycleState.Initializing;
            State = UILifecycleState.Closing;
            var errors = new List<Exception>(cancellationErrors);
            cancellationErrors.Clear();
            await EndDisplayAsync(errors);
            if (initializationFailed || errors.Count > 0 || disposal != null)
            {
                if (failure != null) errors.Insert(0, failure);
                await DisposeCoreAsync(errors);
            }
            else
            {
                State = UILifecycleState.Closed;
                FinishClose(errors);
                if (failure != null) errors.Add(failure);
            }

            if (errors.Count == 0) request.Result.TrySetCanceled(source.Token);
            else request.Result.SetException(Failure(errors));
        }

        private async Task CloseCoreAsync()
        {
            var errors = new List<Exception>();
            bool wasOpened = State == UILifecycleState.Opened;
            State = UILifecycleState.Closing;
            if (wasOpened)
            {
                try { await hooks.OnCloseAsync(); }
                catch (Exception error) { errors.Add(error); }
            }
            await EndDisplayAsync(errors);
            if (errors.Count > 0 || disposal != null)
                await DisposeCoreAsync(errors);
            else
            {
                State = UILifecycleState.Closed;
                FinishClose(errors);
            }
        }

        private async Task EndDisplayAsync(List<Exception> errors)
        {
            if (display == null) return;
            await display.EndAsync(errors);
            handle?.Detach();
            handle = null;
            display = null;
        }

        private async Task DisposeCoreAsync(List<Exception> errors)
        {
            disposal ??= Completion();
            var queued = pending;
            queued?.StopWaiting();
            pending = null;
            try { await hooks.OnDisposeAsync(); }
            catch (Exception error) { errors.Add(error); }
            await instance.EndAsync(errors);
            State = UILifecycleState.Disposed;
            if (queued != null && !queued.Result.Task.IsCompleted) queued.Result.SetException(Failure(errors));
            FinishClose(errors);
            Finish(disposal, errors);
        }

        private void FinishClose(List<Exception> errors)
        {
            if (closing == null) return;
            Finish(closing, errors);
            closing = null;
        }

        private static void Finish(TaskCompletionSource<bool> result, List<Exception> errors)
        {
            if (errors.Count == 0) result.SetResult(true);
            else result.SetException(Failure(errors));
        }

        private static Exception Failure(List<Exception> errors) =>
            errors.Count == 1 ? errors[0] : new AggregateException(errors);
    }
}
