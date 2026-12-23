using System.Threading;
using System.Threading.Tasks;
using NUnit.Framework;

namespace Buity.Core.Tests
{
    public class UILifecycleTransitionTests : LifecycleFixture
    {
        [TestCase(false)]
        [TestCase(true)]
        public async Task EndDuringInitializationWaitsAndSkipsDisplay(bool dispose)
        {
            var gate = Gate();
            Initialize = _ => gate.Task;
            var open = UI.OpenAsync();
            Assert.That(UI.State, Is.EqualTo(UILifecycleState.Initializing));
            var end = dispose ? UI.DisposeAsync() : UI.CloseAsync();
            Assert.That(end.IsCompleted, Is.False);
            gate.SetResult(true);
            await end;
            Assert.CatchAsync<System.OperationCanceledException>(() => open);
            Assert.That(Log, Does.Not.Contain("open"));
            Assert.That(UI.State, Is.EqualTo(dispose ? UILifecycleState.Disposed : UILifecycleState.Closed));
            if (!dispose)
            {
                await UI.OpenAsync();
                Assert.That(Log, Is.EqualTo(new[] { "init", "open" }));
            }
        }

        [TestCase(false)]
        [TestCase(true)]
        public async Task EndDuringOpeningWaitsForUncooperativeHook(bool dispose)
        {
            var gate = Gate();
            CancellationToken token = default;
            Open = (_, t) => { token = t; return gate.Task; };
            var open = UI.OpenAsync();
            Assert.That(UI.State, Is.EqualTo(UILifecycleState.Opening));
            var end = dispose ? UI.DisposeAsync() : UI.CloseAsync();
            Assert.That(token.IsCancellationRequested, Is.True);
            Assert.That(end.IsCompleted, Is.False);
            gate.SetResult(true);
            await end;
            Assert.CatchAsync<System.OperationCanceledException>(() => open);
            Assert.That(Log, Does.Not.Contain("close"));
            Assert.That(Log, Does.Contain("release display"));
        }

        [Test]
        public async Task OnlyOwnerCancelsSharedOpening()
        {
            var gate = Gate();
            Open = (_, _) => gate.Task;
            using var owner = new CancellationTokenSource();
            using var joiner = new CancellationTokenSource();
            var first = UI.OpenAsync(owner.Token);
            var second = UI.OpenAsync(joiner.Token);
            var third = UI.OpenAsync();
            joiner.Cancel();
            Assert.CatchAsync<System.OperationCanceledException>(() => second);
            Assert.That(first.IsCompleted, Is.False);
            owner.Cancel();
            gate.SetResult(true);
            try { await Task.WhenAll(first, third); }
            catch (System.OperationCanceledException) { }
            Assert.That(first.IsCanceled && third.IsCanceled, Is.True);
            Assert.That(Log, Is.EqualTo(new[] { "init", "open", "release display" }));
        }

        [TestCase(false)]
        [TestCase(true)]
        public async Task ReopenDuringCloseHonorsLastRequest(bool closeAgain)
        {
            var gate = Gate();
            Close = () => gate.Task;
            await UI.OpenAsync();
            using var token = new CancellationTokenSource();
            var close = UI.CloseAsync(token.Token);
            token.Cancel();
            Assert.That(UI.State, Is.EqualTo(UILifecycleState.Closing));
            var first = UI.OpenAsync();
            var second = UI.OpenAsync();
            if (closeAgain) Assert.That(UI.CloseAsync(), Is.SameAs(close));
            gate.SetResult(true);
            await close;
            if (closeAgain)
            {
                Assert.CatchAsync<System.OperationCanceledException>(() => first);
                Assert.CatchAsync<System.OperationCanceledException>(() => second);
                Assert.That(UI.State, Is.EqualTo(UILifecycleState.Closed));
                Assert.That(Log.Count, Is.EqualTo(4));
            }
            else
            {
                await Task.WhenAll(first, second);
                Assert.That(Log, Is.EqualTo(new[] { "init", "open", "close", "release display", "open" }));
            }
        }

        [Test]
        public async Task DisposeDuringCloseCancelsQueuedOpen()
        {
            var gate = Gate();
            Close = () => gate.Task;
            await UI.OpenAsync();
            var close = UI.CloseAsync();
            var queued = UI.OpenAsync();
            var end = UI.DisposeAsync();
            gate.SetResult(true);
            await Task.WhenAll(end, close);
            Assert.That(queued.IsCanceled, Is.True);
            Assert.That(UI.State, Is.EqualTo(UILifecycleState.Disposed));
        }

        [Test]
        public async Task OwnerCanCancelQueuedOpenBeforeCloseCompletes()
        {
            var gate = Gate();
            Close = () => gate.Task;
            await UI.OpenAsync();
            var close = UI.CloseAsync();
            using var owner = new CancellationTokenSource();
            var first = UI.OpenAsync(owner.Token);
            var second = UI.OpenAsync();
            owner.Cancel();
            Assert.That(first.IsCanceled && second.IsCanceled, Is.True);
            Assert.That(close.IsCompleted, Is.False);
            gate.SetResult(true);
            await close;
            Assert.That(UI.State, Is.EqualTo(UILifecycleState.Closed));
            Assert.That(Log, Is.EqualTo(new[] { "init", "open", "close", "release display" }));
        }

        [Test]
        public async Task ReopenAfterInterruptedOpeningWaitsForRollback()
        {
            var gate = Gate();
            Open = (_, _) => gate.Task;
            var interrupted = UI.OpenAsync();
            var close = UI.CloseAsync();
            var next = UI.OpenAsync();
            Assert.That(next.IsCompleted, Is.False);
            gate.SetResult(true);
            await Task.WhenAll(close, next);
            Assert.That(interrupted.IsCanceled, Is.True);
            Assert.That(Log, Is.EqualTo(new[] { "init", "open", "release display", "open" }));
        }

        [Test]
        public async Task ConcurrentOpeningSharesSuccess()
        {
            var gate = Gate();
            Initialize = _ => gate.Task;
            var first = UI.OpenAsync();
            var second = UI.OpenAsync();
            Assert.That(second.IsCompleted, Is.False);
            gate.SetResult(true);
            await Task.WhenAll(first, second);
            Assert.That(Log, Is.EqualTo(new[] { "init", "open" }));
        }

        [Test]
        public async Task PreCancelledCallsDoNotChangeState()
        {
            var token = new CancellationToken(true);
            Assert.That(UI.OpenAsync(token).IsCanceled, Is.True);
            Assert.That(UI.State, Is.EqualTo(UILifecycleState.Created));
            await UI.OpenAsync();
            Assert.That(UI.CloseAsync(token).IsCanceled, Is.True);
            Assert.That(UI.State, Is.EqualTo(UILifecycleState.Opened));
        }
    }
}
