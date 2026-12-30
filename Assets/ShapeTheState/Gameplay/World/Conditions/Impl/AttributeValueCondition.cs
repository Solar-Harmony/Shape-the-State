using System;
using ArtificeToolkit.Attributes;
using ShapeTheState.Utils;
using SolarHarmony.ArtificeToolkitExtensions;
using UnityEngine.Scripting.APIUpdating;

namespace ShapeTheState.Gameplay;

[Serializable] [TypePickerName("Compare attribute value")]
[MovedFrom(false, "ShapeTheState.Gameplay.World.Conditions.Impl")]
public sealed class AttributeValueConditionSpec : IWorldConditionSpec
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

public class AttributeValueCondition(
    WorldAttributesService attributesService,
    SerializedComparator comparator
) : WorldCondition<AttributeValueConditionSpec>
{
    protected override bool IsTrue(AttributeValueConditionSpec condition)
    {
        int currentVal = attributesService.GetAttribute(condition.Aspect);
        return comparator.Compare(currentVal, condition.Operator, condition.Value);
    }
}