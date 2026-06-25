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

        [Inject] private KingdomAspectsService _aspectsService;

        private VisualElement _root;
        private VisualElement _aspects;

        private void Start()
        {
            _root = _ui.rootVisualElement;
            _aspects = _root.Q<VisualElement>("aspects");

            if (_aspectsService.Aspects.Count == 0)
            {
                _aspectsService.OnAspectsLoaded += PopulateAspects;
            }
            else
            {
                PopulateAspects();
            }
            
            _aspectsService.OnAspectChanged += UpdateAspect;
        }

        private void PopulateAspects()
        {
            foreach (var aspect in _aspectsService.Aspects.Keys)
            {
                TemplateContainer widget = _aspectItemWidget.Instantiate();
                widget.Q<Image>("icon").image = aspect.Icon;
                widget.Q<Label>("name").text = aspect.Name;
                widget.Q<Label>("value").text = aspect.StartingValue.ToString();
                widget.contentContainer.AddToClassList(GetAspectKey(aspect));
                
                _aspects.Add(widget);
            }
        }

        private void UpdateAspect(KingdomAspectSO aspect, int newValue)
        {
            VisualElement parent = _aspects.Q<VisualElement>(null, GetAspectKey(aspect));
            parent.Q<Label>("value").text = newValue.ToString();
        }

        private static string GetAspectKey(KingdomAspectSO aspect) => $"aspect-{aspect.Name}";
    }
}