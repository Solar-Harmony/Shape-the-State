using System.Threading;
using Cysharp.Threading.Tasks;
using ShapeTheState.Gameplay;

namespace ShapeTheState.UI.Toast;

public class ToastPresenter(IView<NotificationViewData> view) : INotificationService, IPresenter
{
    public async UniTask ShowToastAsync(NotificationData data, CancellationToken ct = default)
    {
        object[] args = new object[data.Args.Length];
        for (int i = 0; i < args.Length; i++)
            args[i] = await data.Args[i].GetLocalizedStringAsync();

        string message = await data.Message.GetLocalizedStringAsync(args);
        view.Show(new NotificationViewData(message));
    }
}
