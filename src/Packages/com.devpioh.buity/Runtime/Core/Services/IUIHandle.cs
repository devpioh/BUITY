using System.Threading;
using System.Threading.Tasks;

namespace Buity.Core
{
    public interface IUIHandle
    {
        bool IsOpen { get; }
        Task CloseAsync(CancellationToken cancellation = default);
    }
}
