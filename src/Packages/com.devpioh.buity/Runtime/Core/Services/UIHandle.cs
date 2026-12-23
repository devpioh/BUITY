#nullable enable

using System.Threading;
using System.Threading.Tasks;

namespace Buity.Core
{
    internal sealed class UIHandle : IUIHandle
    {
        private UILifecycle? owner;

        internal UIHandle(UILifecycle owner) => this.owner = owner;

        public bool IsOpen => owner?.State == UILifecycleState.Opened;

        public Task CloseAsync(CancellationToken cancellation = default) =>
            owner?.CloseAsync(cancellation) ?? Task.CompletedTask;

        internal void Detach() => owner = null;
    }
}
