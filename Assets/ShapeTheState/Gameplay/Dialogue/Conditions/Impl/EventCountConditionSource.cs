namespace ShapeTheState.Gameplay.Dialogue;

public class EventCountConditionSource(
    DialogueHistoryService historyService
) : DialogueConditionSource<EventCountCondition>
{
    protected override int GetValue(EventCountCondition condition)
    {
        return historyService.GetPlayCount(condition.Sequence);
    }
}