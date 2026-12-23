using System.Threading;
using System.Threading.Tasks;

namespace Buity.Core
{
    public interface IUILifecycleHooks
    {
        Task OnInitializeAsync(UILifetime instance);
        Task OnOpenAsync(UILifetime display, CancellationToken cancellation);
        Task OnCloseAsync();
        Task OnDisposeAsync();
    }
}
