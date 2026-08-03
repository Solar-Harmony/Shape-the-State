using System.Threading;
using Cysharp.Threading.Tasks;

namespace ShapeTheState.Gameplay;

public interface IToastPresenter
{
    UniTask ShowToastAsync(string message, CancellationToken ct = default);
}
