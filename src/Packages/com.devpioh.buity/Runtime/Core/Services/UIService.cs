using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

namespace Buity.Core
{
    public sealed class UIService : IUIService
    {
        private readonly Dictionary<Type, UILifecycle> views = new Dictionary<Type, UILifecycle>();

        public int ActiveHandleCount
        {
            get
            {
                int count = 0;
                foreach (var view in views.Values)
                    if (view.State == UILifecycleState.Opened) count++;
                return count;
            }
        }

        public void Register<TView>(TView view) where TView : class, IUILifecycleHooks
        {
            if (view == null) throw new ArgumentNullException(nameof(view));
            if (view.GetType() != typeof(TView))
                throw new ArgumentException("Register the concrete view type.", nameof(view));
            if (views.ContainsKey(typeof(TView)))
                throw new InvalidOperationException($"UI already registered: {typeof(TView).FullName}");
            views.Add(typeof(TView), new UILifecycle(view));
        }

        public Task<IUIHandle> OpenAsync<TView>(CancellationToken cancellation = default)
        {
            if (cancellation.IsCancellationRequested) return Task.FromCanceled<IUIHandle>(cancellation);
            if (views.TryGetValue(typeof(TView), out var view))
                return view.OpenHandleAsync(cancellation);

            return Task.FromException<IUIHandle>(
                new InvalidOperationException($"UI not registered: {typeof(TView).FullName}"));
        }

        public async Task UnregisterAsync<TView>()
        {
            var key = typeof(TView);
            if (!views.TryGetValue(key, out var view)) return;
            try { await view.DisposeAsync(); }
            finally
            {
                // Another waiter may already have removed this registration.
                if (views.TryGetValue(key, out var current) && ReferenceEquals(current, view))
                    views.Remove(key);
            }
        }
    }
}
