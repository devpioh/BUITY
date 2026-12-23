using System;
using System.Threading.Tasks;
using NUnit.Framework;

namespace Buity.Core.Tests
{
    public class UILifetimeTests : LifecycleFixture
    {
        [Test]
        public async Task CleanupAwaitsInReverseOrderAndRejectsLateRegistration()
        {
            var gate = Gate();
            UILifetime? display = null;
            Open = (scope, _) =>
            {
                display = scope;
                scope.OnCleanup(() => Log.Add("first"));
                scope.OnCleanup(() => { Log.Add("second"); return gate.Task; });
                return Task.CompletedTask;
            };
            await UI.OpenAsync();
            var close = UI.CloseAsync();
            Assert.That(display!.IsEnded, Is.True);
            Assert.Throws<ObjectDisposedException>(() => display.OnCleanup(() => { }));
            Assert.That(Log, Does.Not.Contain("first"));
            gate.SetResult(true);
            await close;
            Assert.That(Log, Is.EqualTo(new[] { "init", "open", "close", "second", "first", "release display" }));
            var previous = display;
            await UI.OpenAsync();
            Assert.That(previous.IsEnded, Is.True);
            Assert.That(display.IsEnded, Is.False);
        }

        [Test]
        public async Task CleanupFailureStillEndsBothLifetimes()
        {
            Open = (scope, _) =>
            {
                scope.OnCleanup((Action)(() => throw new InvalidOperationException()));
                return Task.CompletedTask;
            };
            await UI.OpenAsync();
            Assert.ThrowsAsync<InvalidOperationException>(() => UI.CloseAsync());
            Assert.That(UI.State, Is.EqualTo(UILifecycleState.Disposed));
            Assert.That(Log, Is.EqualTo(new[] {
                "init", "open", "close", "release display", "dispose", "release instance"
            }));
        }
    }
}
