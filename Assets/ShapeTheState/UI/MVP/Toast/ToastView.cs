using System.Threading;
using Cysharp.Threading.Tasks;
using UnityEngine;
using UnityEngine.UIElements;
using Zenject;

namespace ShapeTheState.UI.Toast;

public class ToastView : MonoUI<NotificationViewData>
{
    [Inject] private ToastViewConfig _config;

    private CancellationTokenSource _autoHideCts;
    private Label _toast;

    protected override void BindElements(VisualElement root)
    {
        Bind(ref _toast, "toast");

        Content = _toast;
        _toast.AddToClassList("hidden");
    }

    protected override void ShowImpl()
    {
        _toast.text = Data.Message;

        _autoHideCts?.Cancel();
        _autoHideCts?.Dispose();
        _autoHideCts = new CancellationTokenSource();
        AutoHideAsync(_autoHideCts.Token).Forget();
    }

    protected override void HideImpl()
    {
        _autoHideCts?.Cancel();
        _autoHideCts?.Dispose();
        _autoHideCts = null;
    }

    private async UniTaskVoid AutoHideAsync(CancellationToken ct)
    {
        await UniTask.Delay(_config.DurationMs, cancellationToken: ct).SuppressCancellationThrow();
        if (ct.IsCancellationRequested)
            return;

        Hide();
    }
}
