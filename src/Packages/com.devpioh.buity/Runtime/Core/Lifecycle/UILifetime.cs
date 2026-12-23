using System;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace Buity.Core
{
    public sealed class UILifetime
    {
        private readonly Stack<Func<Task>> cleanup = new Stack<Func<Task>>();

        internal UILifetime() { }

        public bool IsEnded { get; private set; }

        public void OnCleanup(Action cleanup)
        {
            if (cleanup == null) throw new ArgumentNullException(nameof(cleanup));
            OnCleanup(() =>
            {
                cleanup();
                return Task.CompletedTask;
            });
        }

        public void OnCleanup(Func<Task> cleanup)
        {
            if (cleanup == null) throw new ArgumentNullException(nameof(cleanup));
            if (IsEnded) throw new ObjectDisposedException(nameof(UILifetime));
            this.cleanup.Push(cleanup);
        }

        internal async Task EndAsync(List<Exception> errors)
        {
            IsEnded = true;
            while (cleanup.Count > 0)
            {
                try { await cleanup.Pop()(); }
                catch (Exception error) { errors.Add(error); }
            }
        }
    }
}
