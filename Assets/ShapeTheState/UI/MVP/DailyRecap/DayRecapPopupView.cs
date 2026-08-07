using UnityEngine;
using UnityEngine.UIElements;

namespace ShapeTheState.UI.World;

public class DayRecapPopupView : MonoUI<DayRecapViewData>
{
    [SerializeField]
    private VisualTreeAsset _aspectItemWidget;

    private VisualElement _panel;
    private Label _dayCount;
    private Label _summary;
    private VisualElement _rundown;
    private Label _bonus;

    protected override void BindElements(VisualElement root)
    {
        _panel = root.Q<VisualElement>("panel");
        _dayCount = root.Q<Label>("dayCounter");
        _summary = root.Q<Label>("summary");
        _rundown = root.Q<VisualElement>("rundown");
        _bonus = root.Q<Label>("bonus");

        Content = _panel;
        _panel.AddToClassList("hidden");
    }

    protected override void ShowImpl()
    {
        _dayCount.text = Data.Title;
        _rundown.Clear();

        foreach (var delta in Data.Deltas)
        {
            TemplateContainer widget = _aspectItemWidget.Instantiate();
            widget.Q<Image>("icon").image = delta.Icon;
            widget.Q<Label>("name").text = delta.Name;
            widget.Q<Label>("value").text = (delta.Delta > 0 ? "+" : "") + delta.Delta;

            _rundown.Add(widget);
        }

        _bonus.text = Data.BonusLines;
        _summary.text = Data.Summary;
    }
}
