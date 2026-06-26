using System.Collections.Generic;
using ShapeTheState.Gameplay.Events;
using ShapeTheState.Gameplay.Kingdom;
using UnityEngine;
using UnityEngine.UIElements;
using Zenject;

namespace ShapeTheState.UI.Kingdom
{
    public class MajorEventPopup : MonoBehaviour
    {
        [SerializeField]
        private UIDocument _ui;

        [SerializeField]
        private VisualTreeAsset _aspectItemWidget;

        [Inject] private GameDayCycleController _dayCycleController;

        private VisualElement _root;
        private Label _dayCount;
        private Label _summary;
        private VisualElement _rundown;
        private VisualElement _panel;

        private void Start()
        {
            _root = _ui.rootVisualElement;
            _panel = _root.Q<VisualElement>("panel");
            _dayCount = _root.Q<Label>("dayCounter");
            _summary = _root.Q<Label>("summary");
            _rundown = _root.Q<VisualElement>("rundown");
            
            _panel.AddToClassList("hidden");

            _dayCycleController.OnDayOver += HandleDayOver;
            _dayCycleController.OnHideDayRundown += Hide;
        }

        private void OnDestroy()
        {
            _dayCycleController.OnDayOver -= HandleDayOver;
            _dayCycleController.OnHideDayRundown -= Hide;
        }

        private void HandleDayOver(int day, IReadOnlyList<IDialogueSideEffect> effects)
        {
            _dayCount.text = $"Day {day}";
            _rundown.Clear();

            var summedEffects = new Dictionary<KingdomAspectSO, int>();
            foreach (var fx in effects)
            {
                if (fx is ChangeKingdomState cks)
                {
                    summedEffects.TryAdd(cks.Aspect, 0);
                    summedEffects[cks.Aspect] += cks.Delta;
                }
            }

            _summary.text = summedEffects.Count == 0 ? "Nothing happened today..." : "Today's rundown:";

            foreach (var kvp in summedEffects)
            {
                if (kvp.Value == 0) continue;

                TemplateContainer widget = _aspectItemWidget.Instantiate();
                widget.Q<Image>("icon").image = kvp.Key.Icon;
                widget.Q<Label>("name").text = kvp.Key.Name;
                widget.Q<Label>("value").text = (kvp.Value > 0 ? "+" : "") + kvp.Value;
                
                _rundown.Add(widget);
            }

            _panel.RemoveFromClassList("hidden");
        }

        private void Hide()
        {
            _panel?.AddToClassList("hidden");
        }
    }
}
