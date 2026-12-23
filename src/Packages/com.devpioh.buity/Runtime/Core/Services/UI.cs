#nullable enable

using System;
using System.Threading;
using System.Threading.Tasks;

namespace Buity.Core
{
    public static class UI
    {
        private static IUIService? current;

        public static void Bind(IUIService service)
        {
            if (service == null) throw new ArgumentNullException(nameof(service));
            if (current != null && !ReferenceEquals(current, service))
                throw new InvalidOperationException("A UI service is already bound.");
            current = service;
        }

        public static void Unbind(IUIService service)
        {
            if (ReferenceEquals(current, service)) current = null;
        }

        public static Task<IUIHandle> OpenAsync<TView>(CancellationToken cancellation = default) =>
            current?.OpenAsync<TView>(cancellation) ??
            Task.FromException<IUIHandle>(new InvalidOperationException("No UI service is bound."));
    }
}
