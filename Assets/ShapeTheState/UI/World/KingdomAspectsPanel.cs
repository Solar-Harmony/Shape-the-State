using Cysharp.Threading.Tasks;
using ShapeTheState.Gameplay.World;
using ShapeTheState.Gameplay.World.Attributes;
using UnityEngine;
using UnityEngine.UIElements;
using Zenject;

namespace ShapeTheState.Gameplay.Kingdom
{
    public class KingdomAspectsPanel : MonoBehaviour
    {
        [SerializeField]
        private UIDocument _ui;

        [SerializeField]
        private VisualTreeAsset _aspectItemWidget;

        [Inject] private WorldAttributesService _attributesService;

        private VisualElement _root;
        private VisualElement _aspects;

        private void Start()
        {
            _root = _ui.rootVisualElement;
            _aspects = _root.Q<VisualElement>("aspects");

            PopulateAspects().Forget();
            
            _attributesService.OnAspectChanged += UpdateAttribute;
        }

        private async UniTaskVoid PopulateAspects()
        {
            await _attributesService.AspectsLoaded.Task;
            foreach (var aspect in _attributesService.Aspects.Keys)
            {
                TemplateContainer widget = _aspectItemWidget.Instantiate();
                widget.Q<Image>("icon").image = aspect.Icon;
                widget.Q<Label>("name").text = aspect.Name;
                widget.Q<Label>("value").text = aspect.StartingValue.ToString();
                widget.contentContainer.AddToClassList(GetAspectKey(aspect));
                
                _aspects.Add(widget);
            }
        }

        private void UpdateAttribute(WorldAttributeSO aspect, int newValue)
        {
            VisualElement parent = _aspects.Q<VisualElement>(null, GetAspectKey(aspect));
            parent.Q<Label>("value").text = newValue.ToString();
            AnimateAspect(parent.Q<VisualElement>("root")).Forget();
        }

        private static async UniTaskVoid AnimateAspect(VisualElement elem)
        {
            elem.style.scale = new StyleScale(new Vector2(1.5f, 1.5f));
            await UniTask.Delay(200);
            elem.style.scale = Vector2.one;
        }

        private static string GetAspectKey(WorldAttributeSO aspect) => $"aspect-{aspect.Name}";
    }
}