using System.Threading;
using Cysharp.Threading.Tasks;
using UnityEngine.Localization;

namespace ShapeTheState.Gameplay;

public record NotificationData(LocalizedString Message, LocalizedString[] Args);

public interface INotificationService
{
    UniTask ShowToastAsync(NotificationData data, CancellationToken ct = default);
}
