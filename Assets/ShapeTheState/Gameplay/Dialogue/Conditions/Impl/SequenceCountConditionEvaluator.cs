namespace ShapeTheState.Gameplay.Dialogue;

public class EventCountConditionEvaluator(
    DialogueHistoryService historyService
) : ConditionEvaluator<SequenceCountCondition>
{
    protected override bool IsTrue(SequenceCountCondition condition)
    {
        var numSequences = historyService.GetPlayCount(condition.Sequence);
        return DialogueConditionService.EvaluateComparison(numSequences, condition.Operator, condition.Value);
    }
}