using System;
using System.Threading;
using System.Threading.Tasks;
using NUnit.Framework;

namespace Buity.Core.Tests
{
    [NonParallelizable]
    public class UIServiceTests
    {
        private class Popup : IUILifecycleHooks
        {
            public int Initializations, Opens, Releases, Disposals;
            public Task Preparation = Task.CompletedTask;
            public Task Closing = Task.CompletedTask;

            public Task OnInitializeAsync(UILifetime instance)
            {
                Initializations++;
                return Task.CompletedTask;
            }

            public Task OnOpenAsync(UILifetime display, CancellationToken cancellation)
            {
                Opens++;
                display.OnCleanup(() => Releases++);
                return Preparation;
            }

            public Task OnCloseAsync() => Closing;

            public Task OnDisposeAsync()
            {
                Disposals++;
                return Task.CompletedTask;
            }
        }

        private sealed class OtherPopup : Popup { }

        private UIService service = null!;
        private Popup popup = null!;

        [SetUp]
        public void Register()
        {
            service = new UIService();
            popup = new Popup();
            service.Register(popup);
        }

        [TearDown]
        public async Task Unregister()
        {
            UI.Unbind(service);
            await service.UnregisterAsync<Popup>();
            await service.UnregisterAsync<OtherPopup>();
        }

        [Test]
        public async Task ReopeningInvalidatesPreviousHandle()
        {
            IUIService injected = service;
            var first = await injected.OpenAsync<Popup>();
            Assert.That(await injected.OpenAsync<Popup>(), Is.SameAs(first));
            Assert.That(service.ActiveHandleCount, Is.EqualTo(1));
            await first.CloseAsync();
            await first.CloseAsync();
            var next = await injected.OpenAsync<Popup>();
            await first.CloseAsync();
            Assert.That(first.IsOpen, Is.False);
            Assert.That(next, Is.Not.SameAs(first));
            Assert.That(next.IsOpen, Is.True);
            Assert.That(popup.Initializations, Is.EqualTo(1));
            Assert.That(popup.Opens, Is.EqualTo(2));
            Assert.That(popup.Releases, Is.EqualTo(1));
        }

        [Test]
        public async Task ConcurrentOpensPublishOneHandleOnlyAfterSuccess()
        {
            var gate = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
            popup.Preparation = gate.Task;
            var first = service.OpenAsync<Popup>();
            var second = service.OpenAsync<Popup>();
            var count = service.ActiveHandleCount;
            gate.SetResult(true);
            Assert.That(await first, Is.SameAs(await second));
            Assert.That(count, Is.Zero);
            Assert.That(popup.Opens, Is.EqualTo(1));
        }

        [Test]
        public async Task PreparationFailureReleasesOnceWithoutPublishingHandle()
        {
            var error = new InvalidOperationException();
            popup.Preparation = Task.FromException(error);
            Assert.That(Assert.ThrowsAsync<InvalidOperationException>(() => service.OpenAsync<Popup>()),
                Is.SameAs(error));
            Assert.That(service.ActiveHandleCount, Is.Zero);
            Assert.That(popup.Releases, Is.EqualTo(1));
            popup.Preparation = Task.CompletedTask;
            Assert.That((await service.OpenAsync<Popup>()).IsOpen, Is.True);
            Assert.That(popup.Initializations, Is.EqualTo(1));
        }

        [Test]
        public async Task CancelledOpenDoesNotPublishHandle()
        {
            using var owner = new CancellationTokenSource();
            var gate = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
            popup.Preparation = gate.Task;
            var open = service.OpenAsync<Popup>(owner.Token);
            owner.Cancel();
            gate.SetResult(true);
            try { await open; }
            catch (OperationCanceledException) { }
            Assert.That(open.IsCanceled, Is.True);
            Assert.That(service.ActiveHandleCount, Is.Zero);
            Assert.That(popup.Releases, Is.EqualTo(1));
        }

        [Test]
        public async Task CloseInProgressSharesCompletionAndHonorsLastClose()
        {
            var handle = await service.OpenAsync<Popup>();
            var gate = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
            popup.Closing = gate.Task;
            var close = handle.CloseAsync();
            var queued = service.OpenAsync<Popup>();
            var again = handle.CloseAsync();
            gate.SetResult(true);
            await Task.WhenAll(close, again);
            Assert.That(queued.IsCanceled, Is.True);
            Assert.That(popup.Releases, Is.EqualTo(1));
            Assert.That(service.ActiveHandleCount, Is.Zero);
        }

        [Test]
        public async Task UnregisterDisposesOnlySelectedViewAndAllowsReplacement()
        {
            service.Register(new OtherPopup());
            var old = await service.OpenAsync<Popup>();
            var other = await service.OpenAsync<OtherPopup>();
            Assert.That(service.ActiveHandleCount, Is.EqualTo(2));
            await service.UnregisterAsync<Popup>();
            await service.UnregisterAsync<Popup>();
            Assert.That(popup.Disposals, Is.EqualTo(1));
            Assert.That(old.IsOpen, Is.False);
            Assert.That(other.IsOpen, Is.True);
            Assert.That(service.ActiveHandleCount, Is.EqualTo(1));
            service.Register(new Popup());
            var replacement = await service.OpenAsync<Popup>();
            await old.CloseAsync();
            Assert.That(replacement.IsOpen, Is.True);
        }

        [Test]
        public void RegistrationErrorsIdentifyView()
        {
            var missing = Assert.ThrowsAsync<InvalidOperationException>(() => service.OpenAsync<OtherPopup>());
            Assert.That(missing!.Message, Does.Contain(nameof(OtherPopup)));
            Assert.Throws<InvalidOperationException>(() => service.Register(new Popup()));
            Assert.Throws<ArgumentException>(() => service.Register<Popup>(new OtherPopup()));
            Assert.Throws<ArgumentNullException>(() => service.Register<Popup>(null!));
        }

        [Test]
        public async Task StaticApiDelegatesToBoundInstance()
        {
            UI.Bind(service);
            var other = new UIService();
            Assert.Throws<InvalidOperationException>(() => UI.Bind(other));
            UI.Unbind(other);
            Assert.That(await UI.OpenAsync<Popup>(), Is.SameAs(await service.OpenAsync<Popup>()));
            UI.Unbind(service);
            Assert.ThrowsAsync<InvalidOperationException>(() => UI.OpenAsync<Popup>());
        }
    }
}
