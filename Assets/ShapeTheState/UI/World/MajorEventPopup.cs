using System.Collections.Generic;
using ShapeTheState.Gameplay.GameplayLoop;
using ShapeTheState.Gameplay.World.Attributes;
using UnityEngine;
using UnityEngine.UIElements;
using Zenject;

namespace ShapeTheState.UI.World
{
    public class MajorEventPopup : MonoBehaviour
    {
        [SerializeField]
        private UIDocument _ui;

        [SerializeField]
        private VisualTreeAsset _aspectItemWidget;

        [Inject] private GameplayLoopController _dayCycleController;
        [Inject] private WorldAttributesService _attributesService;
        [Inject] private WorldAttributesTrendBonusService _trendBonusService;

        private readonly Dictionary<WorldAttributeSO, int> _dayStartSnapshot = new();
        private VisualElement _root;
        private Label _dayCount;
        private Label _summary;
        private VisualElement _rundown;
        private Label _bonus;
        private VisualElement _panel;

        private void Start()
        {
            _root = _ui.rootVisualElement;
            _panel = _root.Q<VisualElement>("panel");
            _dayCount = _root.Q<Label>("dayCounter");
            _summary = _root.Q<Label>("summary");
            _rundown = _root.Q<VisualElement>("rundown");
            _bonus = _root.Q<Label>("bonus");
            
            _panel.AddToClassList("hidden");

            _dayCycleController.OnDayStart += SnapshotAttributes;
            _dayCycleController.OnDayEnd += HandleDayEnd;
            _dayCycleController.OnHideDayRundown += Hide;
        }

        private void OnDestroy()
        {
            _dayCycleController.OnDayStart -= SnapshotAttributes;
            _dayCycleController.OnDayEnd -= HandleDayEnd;
            _dayCycleController.OnHideDayRundown -= Hide;
        }

        private void SnapshotAttributes(int day)
        {
            _dayStartSnapshot.Clear();
            foreach (var pair in _attributesService.Attributes)
            {
                _dayStartSnapshot[pair.Key] = pair.Value.Value;
            }
        }

        private void HandleDayEnd(int day)
        {
            _dayCount.text = $"Day {day}";
            _rundown.Clear();

            foreach (var pair in _attributesService.Attributes)
            {
                int delta = pair.Value.Value - _dayStartSnapshot.GetValueOrDefault(pair.Key, pair.Value.Value);
                if (delta == 0) 
                    continue;

                TemplateContainer widget = _aspectItemWidget.Instantiate();
                widget.Q<Image>("icon").image = pair.Key.Icon;
                widget.Q<Label>("name").text = pair.Key.Name;
                widget.Q<Label>("value").text = (delta > 0 ? "+" : "") + delta;
                
                _rundown.Add(widget);
            }

            _bonus.text = FormatDailyBonuses();
            _summary.text = _rundown.childCount == 0 && _bonus.text.Length == 0
                ? "Nothing happened today..."
                : "Today's rundown:";
            _panel.RemoveFromClassList("hidden");
        }

        private string FormatDailyBonuses()
        {
            var bonuses = _trendBonusService.LastBonuses;
            if (bonuses.Count == 0)
                return "";

            var parts = new List<string>(bonuses.Count);
            foreach (var kvp in bonuses)
            {
                string sign = kvp.Value > 0 ? "+" : "";
                parts.Add($"{kvp.Key.Name} {sign}{kvp.Value}");
            }
            return "Daily trend bonus: " + string.Join(", ", parts);
        }

        private void Hide()
        {
            _panel?.AddToClassList("hidden");
        }
    }
}
