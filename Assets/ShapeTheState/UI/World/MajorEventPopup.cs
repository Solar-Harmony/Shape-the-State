using System.Collections.Generic;
using Cysharp.Threading.Tasks;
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

        [Inject] private GameplayLoopController _gameplayController;
        [Inject] private DayNightCycleController  _dayNightCycle;
        [Inject] private WorldAttributesService _attributesService;
        [Inject] private DailyAttributeBonusService _bonusService;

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

            _dayNightCycle.OnDayStart += SnapshotAttributes;
            _gameplayController.OnDayEnd += HandleDayEnd;
            _gameplayController.OnHideDayRundown += Hide;

            InitializeSnapshotAsync().Forget();
        }

        private async UniTaskVoid InitializeSnapshotAsync()
        {
            await _attributesService.AttributesLoaded.Task;
            SnapshotAttributes(_dayNightCycle.CurrentDay);
        }

        private void OnDestroy()
        {
            _dayNightCycle.OnDayStart -= SnapshotAttributes;
            _gameplayController.OnDayEnd -= HandleDayEnd;
            _gameplayController.OnHideDayRundown -= Hide;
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
            var lines = new List<string>();
            foreach (var bonus in _bonusService.LastBonuses)
            {
                if (bonus.Delta == 0 || string.IsNullOrEmpty(bonus.Message))
                    continue;

                lines.Add(bonus.Message);
            }

            return string.Join("\n", lines);
        }

        private void Hide()
        {
            _panel?.AddToClassList("hidden");
        }
    }
}
