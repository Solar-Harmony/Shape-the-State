using UnityEngine;
using UnityEngine.UIElements;

namespace ShapeTheState.UI;

public abstract class MonoUI : MonoBehaviour
{
    [SerializeField]
    private UIDocument _ui;

    private bool _initialized;

    protected VisualElement Root { get; private set; }

    protected VisualElement Content { get; set; }

    protected void Bind<T>(ref T elem, string id) where T : VisualElement
    {
        elem = Root.Q<T>(id);
        Debug.Assert(elem != null, $"{GetType().Name}: element '{id}' not found in UIDocument.");
    }

    private void Start()
    {
        EnsureInitialized();
    }

    protected void EnsureInitialized()
    {
        if (_initialized)
            return;

        Debug.Assert(_ui, $"{GetType().Name} requires a UIDocument.");
        Root = _ui.rootVisualElement;

        BindElements(Root);
        _initialized = true;
    }

    public void Show()
    {
        EnsureInitialized();
        Debug.Assert(Content != null, $"{GetType().Name}: Content was never assigned.");
        ShowImpl();
        Content?.RemoveFromClassList("hidden");
    }

    public void Hide()
    {
        EnsureInitialized();
        Debug.Assert(Content != null, $"{GetType().Name}: Content was never assigned.");
        HideImpl();
        Content?.AddToClassList("hidden");
    }

    protected virtual void ShowImpl() { }

    protected virtual void HideImpl() { }

    protected abstract void BindElements(VisualElement root);
}

public abstract class MonoUI<TData> : MonoUI, IView<TData>
{
    protected TData Data { get; private set; }

    void IView<TData>.Show(TData data)
    {
        Data = data;
        Show();
    }
}
