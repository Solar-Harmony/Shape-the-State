using System.Threading;
using Cysharp.Threading.Tasks;
using UnityEngine;
using UnityEngine.UIElements;

namespace ShapeTheState.UI.Toast;

public class ToastView : MonoUI<NotificationViewData>
{
    [SerializeField, Min(100)]
    private int _durationMs = 2000;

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
    }

    private async UniTaskVoid AutoHideAsync(CancellationToken ct)
    {
        await UniTask.Delay(_durationMs, cancellationToken: ct).SuppressCancellationThrow();
        if (!ct.IsCancellationRequested)
            Hide();
    }
}
