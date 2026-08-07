using System.Collections.Generic;
using ArtificeToolkit.Attributes;
using Cysharp.Threading.Tasks;
using UnityEngine;
using UnityEngine.UIElements;
using Zenject;

namespace ShapeTheState.UI.World;

public class WorldAttributesPanelView : MonoUI
{
    [SerializeField]
    private VisualTreeAsset _aspectItemWidget;

    [Inject] private WorldAttributesPanelViewConfig _config;

    private VisualElement _aspects;
    private readonly Dictionary<string, VisualElement> _aspectWidgets = new();

    protected override void BindElements(VisualElement root)
    {
        _aspects = root.Q<VisualElement>("aspects");
    }

    public void Render(IReadOnlyList<AspectViewData> aspects)
    {
        EnsureInitialized();

        _aspects.Clear();
        _aspectWidgets.Clear();

        foreach (var aspect in aspects)
        {
            TemplateContainer widget = _aspectItemWidget.Instantiate();
            widget.Q<Image>("icon").image = aspect.Icon;
            widget.Q<Label>("name").text = aspect.Name;
            widget.Q<Label>("value").text = aspect.Value.ToString();

            widget.contentContainer.AddToClassList(GetAspectKey(aspect.Name));
            _aspectWidgets[aspect.Name] = widget.contentContainer;

            widget.contentContainer.style.transitionProperty = new StyleList<StylePropertyName>([new StylePropertyName("scale")]);
            widget.contentContainer.style.transitionDuration = new StyleList<TimeValue>([new TimeValue(_config.UpdateAnimDuration, TimeUnit.Millisecond)]);
            widget.contentContainer.style.transitionTimingFunction = new StyleList<EasingFunction>([new EasingFunction(EasingMode.Ease)]);

            _aspects.Add(widget);
        }
    }

    public void UpdateValue(string aspectName, int newValue)
    {
        if (!_aspectWidgets.TryGetValue(aspectName, out VisualElement parent))
            return;

        Label label = parent.Q<Label>("value");
        label.text = newValue.ToString();

        label.style.color = newValue <= 0 ? new StyleColor(Color.red) : StyleKeyword.Initial;

        AnimateAspect(parent).Forget();
    }

    private async UniTaskVoid AnimateAspect(VisualElement elem)
    {
        elem.style.scale = new StyleScale(new Vector2(1.5f, 1.5f));
        await UniTask.Delay(_config.UpdateAnimDuration);
        elem.style.scale = Vector2.one;
    }

    private static string GetAspectKey(string aspectName) => $"aspect-{aspectName}";
}
