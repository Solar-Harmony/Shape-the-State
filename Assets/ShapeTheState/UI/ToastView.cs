using System.Threading;
using Cysharp.Threading.Tasks;
using ShapeTheState.Gameplay;
using UnityEngine;
using UnityEngine.UIElements;

namespace ShapeTheState.UI;

public class ToastView : MonoBehaviour, IToastPresenter
{
    [SerializeField] 
    private UIDocument _ui;

    [SerializeField, Min(100)] 
    private int _durationMs = 2000;

    private Label _toast;
    private bool _initialized;

    private void Init()
    {
        if (_initialized)
            return;

        Debug.Assert(_ui, "ToastView requires a UIDocument.");
        _toast = _ui.rootVisualElement.Q<Label>("toast");
        _initialized = true;
    }

    public async UniTask ShowToastAsync(string message, CancellationToken ct = default)
    {
        Init();

        _toast.text = message;
        _toast.AddToClassList("visible");

        await UniTask.Delay(_durationMs, cancellationToken: ct).SuppressCancellationThrow();

        _toast.RemoveFromClassList("visible");
    }
}
