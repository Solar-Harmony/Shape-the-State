using UnityEngine.UIElements;

namespace ShapeTheState.UI.World;

public class GameOutcomePopupView : MonoUI<GameOutcomeViewData>
{
    private VisualElement _panel;
    private Label _outcome;
    private Label _reason;
    private Label _daySurvived;

    protected override void BindElements(VisualElement root)
    {
        _panel = root.Q<VisualElement>("panel");
        _outcome = root.Q<Label>("outcome");
        _reason = root.Q<Label>("reason");
        _daySurvived = root.Q<Label>("daysSurvived");

        Content = _panel;
        _panel.AddToClassList("hidden");
    }

    protected override void ShowImpl()
    {
        _outcome.text = Data.Outcome;
        _reason.text = Data.Reason;
        _daySurvived.text = Data.DaysSurvived;
    }
}
