using System;
using ArtificeToolkit.Attributes;
using ShapeTheState.Gameplay.Dialogue;
using ShapeTheState.Gameplay.World.Attributes;
using ShapeTheState.Gameplay.World.Utils;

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

    public string Describe()
    {
        string name = Aspect ? Aspect.name : "???";
        return $"{name} {Operator.ToSymbol()} {Value}";
    }
}

public class AspectValueCondition(
    WorldAttributesService attributesService,
    Comparator comparator
) : WorldCondition<AspectValueConditionSpec>
{
    protected override bool IsTrue(AspectValueConditionSpec condition)
    {
        int currentVal = attributesService.GetAspect(condition.Aspect);
        return comparator.Compare(currentVal, condition.Operator, condition.Value);
    }
}