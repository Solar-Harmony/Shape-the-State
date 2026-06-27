using ShapeTheState.Gameplay.Kingdom;

namespace ShapeTheState.Gameplay.Dialogue;

public class AspectConditionEvaluator(KingdomAspectsService aspectsService) : DialogueConditionEvaluator<AspectCondition>
{
    protected override bool Evaluate(AspectCondition condition)
    {
        int currentVal = aspectsService.GetAspect(condition.Aspect);
        return DialogueConditionService.EvaluateComparison(condition.ComparisonOperator, currentVal, condition.Value);
    }
}