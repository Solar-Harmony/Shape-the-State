using ArtificeToolkit.Attributes;
using Cysharp.Threading.Tasks;
using ShapeTheState.Gameplay.World.Attributes;
using UnityEngine;
using UnityEngine.UIElements;
using Zenject;

namespace ShapeTheState.UI.World;

public class WorldAttributesPanel : MonoBehaviour
{
    [SerializeField]
    private UIDocument _ui;

    [SerializeField]
    private VisualTreeAsset _aspectItemWidget;
        
    [SerializeField] [MeasureUnit("ms")]
    private int _updateAnimDuration = 200;

    [Inject] 
    private WorldAttributesService _attributesService;

    private VisualElement _root;
    private VisualElement _aspects;

    private void Start()
    {
        _root = _ui.rootVisualElement;
        _aspects = _root.Q<VisualElement>("aspects");

        PopulateAspects().Forget();
            
        _attributesService.OnAttributeModified += UpdateAttribute;
    }

    private async UniTaskVoid PopulateAspects()
    {
        await _attributesService.AttributesLoaded.Task;
        foreach (var aspect in _attributesService.Attributes.Keys)
        {
            TemplateContainer widget = _aspectItemWidget.Instantiate();
            widget.Q<Image>("icon").image = aspect.Icon;
            widget.Q<Label>("name").text = aspect.Name;
            widget.Q<Label>("value").text = aspect.StartingValue.ToString();
            widget.contentContainer.AddToClassList(GetAspectKey(aspect));

            widget.contentContainer.style.transitionProperty = new StyleList<StylePropertyName>([new StylePropertyName("scale")]);
            widget.contentContainer.style.transitionDuration = new StyleList<TimeValue>([new TimeValue(100, TimeUnit.Millisecond)]);
            widget.contentContainer.style.transitionTimingFunction = new StyleList<EasingFunction>([new EasingFunction(EasingMode.Ease)]);

            _aspects.Add(widget);
        }
    }

    private void UpdateAttribute(WorldAttributeSO aspect, int newValue)
    {
        VisualElement parent = _aspects.Q<VisualElement>(null, GetAspectKey(aspect));
        Label label = parent.Q<Label>("value");
        label.text = newValue.ToString();

        if (newValue <= 0)
        {
            label.style.color = new StyleColor(Color.red);
        }
        else
        {
            label.style.color = StyleKeyword.Initial;
        }
            
        AnimateAspect(parent).Forget();
    }

    private async UniTaskVoid AnimateAspect(VisualElement elem)
    {
        elem.style.scale = new StyleScale(new Vector2(1.5f, 1.5f));
        await UniTask.Delay(_updateAnimDuration);
        elem.style.scale = Vector2.one;
    }

    private static string GetAspectKey(WorldAttributeSO aspect) => $"aspect-{aspect.Name}";
}