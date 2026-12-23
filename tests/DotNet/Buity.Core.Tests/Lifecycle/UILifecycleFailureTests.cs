using System;
using System.Threading.Tasks;
using NUnit.Framework;

namespace Buity.Core.Tests
{
    public class UILifecycleFailureTests : LifecycleFixture
    {
        [Test]
        public void InitializationFailureDisposesPartialInstance()
        {
            var error = new InvalidOperationException();
            Initialize = _ => throw error;
            Assert.That(Assert.ThrowsAsync<InvalidOperationException>(() => UI.OpenAsync()), Is.SameAs(error));
            Assert.That(Log, Is.EqualTo(new[] { "init", "dispose", "release instance" }));
            Assert.That(UI.State, Is.EqualTo(UILifecycleState.Disposed));
            Assert.ThrowsAsync<ObjectDisposedException>(() => UI.OpenAsync());
        }

        [Test]
        public async Task PreparationFailureReleasesOnlyDisplayAndAllowsRetry()
        {
            var error = new InvalidOperationException();
            Open = (_, _) => Task.FromException(error);
            Assert.That(Assert.ThrowsAsync<InvalidOperationException>(() => UI.OpenAsync()), Is.SameAs(error));
            Assert.That(UI.State, Is.EqualTo(UILifecycleState.Closed));
            Open = (_, _) => Task.CompletedTask;
            await UI.OpenAsync();
            Assert.That(Log, Is.EqualTo(new[] { "init", "open", "release display", "open" }));
        }

        [Test]
        public async Task CloseFailureRejectsQueuedOpen()
        {
            var gate = Gate();
            Close = () => gate.Task;
            await UI.OpenAsync();
            var close = UI.CloseAsync();
            var queued = UI.OpenAsync();
            gate.SetException(new InvalidOperationException());
            Assert.ThrowsAsync<InvalidOperationException>(() => close);
            Assert.ThrowsAsync<InvalidOperationException>(() => queued);
            Assert.That(UI.State, Is.EqualTo(UILifecycleState.Disposed));
            Assert.That(Log, Is.EqualTo(new[] {
                "init", "open", "close", "release display", "dispose", "release instance"
            }));
        }

        [Test]
        public void RollbackAndDisposalKeepAllErrorsInOrder()
        {
            var original = new InvalidOperationException();
            var cleanup = new Exception();
            var dispose = new Exception();
            Open = (display, _) =>
            {
                display.OnCleanup(() => Task.FromException(cleanup));
                throw original;
            };
            Dispose = () => throw dispose;
            var result = Assert.ThrowsAsync<AggregateException>(() => UI.OpenAsync());
            Assert.That(result!.InnerExceptions, Is.EqualTo(new[] { original, cleanup, dispose }));
            Assert.That(Log, Is.EqualTo(new[] { "init", "open", "release display", "dispose", "release instance" }));
            Assert.ThrowsAsync<ObjectDisposedException>(() => UI.OpenAsync());
        }
    }
}
