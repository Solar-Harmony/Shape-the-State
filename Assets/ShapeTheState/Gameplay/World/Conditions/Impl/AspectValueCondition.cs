using System;
using ArtificeToolkit.Attributes;
using ShapeTheState.Gameplay.Dialogue;
using ShapeTheState.Gameplay.World.Attributes;

namespace ShapeTheState.Gameplay.World.Conditions.Impl;

[Serializable]
public class AspectValueConditionSpec : IWorldConditionSpec
{
    [Required]
    [HorizontalGroup, HideLabel]
    public WorldAttributeSO Aspect;
    
    [HorizontalGroup, HideLabel]
    public ComparisonOperator Operator;
        
    [MinValue(0)]
    [HorizontalGroup, HideLabel]
    public int Value;
}

public class AspectValueCondition(
    WorldAttributesService attributesService
) : WorldCondition<AspectValueConditionSpec>
{
    protected override bool IsTrue(AspectValueConditionSpec condition)
    {
        int currentVal = attributesService.GetAspect(condition.Aspect);
        return WorldConditionsService.EvaluateComparison(currentVal, condition.Operator, condition.Value);
    }
}