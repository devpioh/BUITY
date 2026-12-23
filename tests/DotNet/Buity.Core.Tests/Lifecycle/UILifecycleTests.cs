using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using NUnit.Framework;

namespace Buity.Core.Tests
{
    public abstract class LifecycleFixture : IUILifecycleHooks
    {
        protected UILifecycle UI = null!;
        protected readonly List<string> Log = new List<string>();
        protected Func<UILifetime, Task> Initialize = null!;
        protected Func<UILifetime, CancellationToken, Task> Open = null!;
        protected Func<Task> Close = null!;
        protected Func<Task> Dispose = null!;

        protected static TaskCompletionSource<bool> Gate() =>
            new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);

        [SetUp]
        public void Reset()
        {
            Log.Clear();
            UI = new UILifecycle(this);
            Initialize = _ => Task.CompletedTask;
            Open = (_, _) => Task.CompletedTask;
            Close = Dispose = () => Task.CompletedTask;
        }

        public Task OnInitializeAsync(UILifetime instance)
        {
            Log.Add("init");
            instance.OnCleanup(() => Log.Add("release instance"));
            return Initialize(instance);
        }

        public Task OnOpenAsync(UILifetime display, CancellationToken cancellation)
        {
            Log.Add("open");
            display.OnCleanup(() => Log.Add("release display"));
            return Open(display, cancellation);
        }

        public Task OnCloseAsync()
        {
            Log.Add("close");
            return Close();
        }

        public Task OnDisposeAsync()
        {
            Log.Add("dispose");
            return Dispose();
        }
    }

    public class UILifecycleTests : LifecycleFixture
    {
        [Test]
        public async Task ReusesInstanceAcrossDisplays()
        {
            await UI.CloseAsync();
            Assert.That(UI.State, Is.EqualTo(UILifecycleState.Created));
            await UI.OpenAsync();
            await UI.OpenAsync();
            Assert.That(UI.State, Is.EqualTo(UILifecycleState.Opened));
            await UI.CloseAsync();
            await UI.CloseAsync();
            Assert.That(UI.State, Is.EqualTo(UILifecycleState.Closed));
            await UI.OpenAsync();
            await UI.CloseAsync();
            await UI.DisposeAsync();
            await UI.DisposeAsync();
            await UI.CloseAsync();
            Assert.That(UI.State, Is.EqualTo(UILifecycleState.Disposed));
            Assert.ThrowsAsync<ObjectDisposedException>(() => UI.OpenAsync());
            Assert.That(Log, Is.EqualTo(new[] {
                "init", "open", "close", "release display",
                "open", "close", "release display", "dispose", "release instance"
            }));
        }

        [Test]
        public async Task DisposeBeforeInitialization()
        {
            await UI.DisposeAsync();
            Assert.That(Log, Is.EqualTo(new[] { "dispose" }));
        }

        [Test]
        public async Task InstancesAreIndependent()
        {
            var other = new UILifecycle(this);
            await UI.OpenAsync();
            await other.OpenAsync();
            await UI.DisposeAsync();
            Assert.That(other.State, Is.EqualTo(UILifecycleState.Opened));
            await other.CloseAsync();
            Assert.That(UI.State, Is.EqualTo(UILifecycleState.Disposed));
        }

        [Test]
        public async Task DisposeBlocksOpenAndSharesCompletion()
        {
            var gate = Gate();
            Dispose = () => gate.Task;
            await UI.OpenAsync();
            var end = UI.DisposeAsync();
            Assert.That(UI.DisposeAsync(), Is.SameAs(end));
            Assert.ThrowsAsync<ObjectDisposedException>(() => UI.OpenAsync());
            gate.SetResult(true);
            await end;
            Assert.That(Log, Is.EqualTo(new[] {
                "init", "open", "close", "release display", "dispose", "release instance"
            }));
        }
    }
}
