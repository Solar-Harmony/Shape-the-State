namespace ShapeTheState.Gameplay.Dialogue;

public class EventCountConditionEvaluator(DialogueHistoryService historyService) : DialogueConditionEvaluator<EventCountCondition>
{
    protected override bool Evaluate(EventCountCondition condition)
    {
        int currentVal = historyService.GetPlayCount(condition.Sequence);
        return DialogueConditionService.EvaluateComparison(condition.ComparisonOperator, currentVal, condition.Count);
    }
}