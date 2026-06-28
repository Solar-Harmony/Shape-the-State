using ShapeTheState.Gameplay.Kingdom;

namespace ShapeTheState.Gameplay.Dialogue;

public class AspectConditionSource(
    KingdomAspectsService aspectsService
) : DialogueConditionSource<AspectCondition>
{
    protected override int GetValue(AspectCondition condition)
    {
        int currentVal = aspectsService.GetAspect(condition.Aspect);
        return currentVal;
    }
}