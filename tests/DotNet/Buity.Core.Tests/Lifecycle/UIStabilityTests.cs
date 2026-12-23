using System;
using System.Threading;
using System.Threading.Tasks;
using NUnit.Framework;

namespace Buity.Core.Tests
{
    public class UIStabilityTests : LifecycleFixture
    {
        [TestCase(false, false)]
        [TestCase(true, false)]
        [TestCase(false, true)]
        [TestCase(true, true)]
        public async Task CancellationFailureBelongsToInterruptedOpen(bool deferred, bool cancelOwner)
        {
            using var owner = new CancellationTokenSource();
            var gate = deferred ? Gate() : new TaskCompletionSource<bool>();
            var failure = new InvalidOperationException("callback");
            Open = (_, token) =>
            {
                token.Register(() =>
                {
                    gate.SetResult(true);
                    throw failure;
                });
                return gate.Task;
            };

            var open = UI.OpenAsync(owner.Token);
            Task? close = null;
            if (cancelOwner) owner.Cancel();
            else close = UI.CloseAsync();

            await ExpectFailure(open, failure);
            if (close != null) await ExpectFailure(close, failure);
            Assert.That(UI.State, Is.EqualTo(UILifecycleState.Disposed));
            Assert.ThrowsAsync<ObjectDisposedException>(() => UI.OpenAsync());
            Assert.That(Log, Is.EqualTo(new[] { "init", "open", "release display", "dispose", "release instance" }));
        }

        [Test]
        public async Task InlineHookFailurePrecedesCallbackFailure()
        {
            var gate = new TaskCompletionSource<bool>();
            var first = new Exception("prepare");
            var second = new Exception("callback");
            Open = (_, token) =>
            {
                token.Register(() =>
                {
                    gate.SetException(first);
                    throw second;
                });
                return gate.Task;
            };
            var open = UI.OpenAsync();
            var close = UI.CloseAsync();
            await ExpectFailures(open, first, second);
            await ExpectFailures(close, first, second);
        }

        [Test]
        public async Task CancellationErrorsPrecedeLaterHookFailure()
        {
            var gate = Gate();
            var first = new Exception("callback");
            var second = new Exception("prepare");
            Open = (_, token) =>
            {
                token.Register(() => throw first);
                return gate.Task;
            };
            var open = UI.OpenAsync();
            var close = UI.CloseAsync();
            gate.SetException(second);
            await ExpectFailures(open, first, second);
            await ExpectFailures(close, first, second);
        }

        private static async Task ExpectFailures(Task task, params Exception[] errors)
        {
            try { await task; Assert.Fail("Expected failure"); }
            catch (AggregateException error)
            {
                Assert.That(error.InnerExceptions, Is.EqualTo(errors));
            }
        }

        [TestCase(false)]
        [TestCase(true)]
        public async Task DuplicateCloseWaitsThroughFailedDisposal(bool failCleanup)
        {
            var gate = Gate();
            var failure = new InvalidOperationException();
            Dispose = () => gate.Task;
            if (failCleanup)
                Open = (scope, _) =>
                {
                    scope.OnCleanup(() => Task.FromException(failure));
                    return Task.CompletedTask;
                };
            else Close = () => throw failure;

            var service = new UIService();
            service.Register(this);
            var handle = await service.OpenAsync<UIStabilityTests>();
            var first = handle.CloseAsync();
            var second = handle.CloseAsync();
            var early = second.IsCompleted;
            gate.SetResult(true);
            await ExpectFailure(first, failure);
            Assert.That(early, Is.False);
            await ExpectFailure(second, failure);
            await handle.CloseAsync();
            Assert.That(handle.IsOpen, Is.False);
            Assert.That(Log, Is.EqualTo(new[] { "init", "open", "close", "release display", "dispose", "release instance" }));
            await ExpectFailure(service.UnregisterAsync<UIStabilityTests>(), failure);
        }

        private static async Task ExpectFailure(Task task, Exception expected)
        {
            try { await task; }
            catch (Exception error)
            {
                Assert.That(error, Is.SameAs(expected));
                return;
            }
            Assert.Fail("Expected failure");
        }
    }
}
