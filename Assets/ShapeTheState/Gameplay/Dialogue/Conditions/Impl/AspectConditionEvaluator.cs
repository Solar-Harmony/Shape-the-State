using ShapeTheState.Gameplay.Kingdom;

namespace ShapeTheState.Gameplay.Dialogue;

public class AspectConditionEvaluator(
    KingdomAspectsService aspectsService
) : ConditionEvaluator<AspectCondition>
{
    protected override bool IsTrue(AspectCondition condition)
    {
        int currentVal = aspectsService.GetAspect(condition.Aspect);
        return DialogueConditionService.EvaluateComparison(currentVal, condition.Operator, condition.Value);
    }
}