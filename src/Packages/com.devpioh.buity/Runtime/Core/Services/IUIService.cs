using System.Threading;
using System.Threading.Tasks;

namespace Buity.Core
{
    public interface IUIService
    {
        Task<IUIHandle> OpenAsync<TView>(CancellationToken cancellation = default);
    }
}
