using System;
using ArtificeToolkit.Attributes;
using UnityEngine.Scripting.APIUpdating;

namespace ShapeTheState.Gameplay;

[Serializable]
[MovedFrom(false, "ShapeTheState.Gameplay.World.Conditions.Impl")]
public sealed class AttributeTrendConditionSpec : IWorldConditionSpec
{
    [Required] [HideLabel] [HorizontalGroup]
    public WorldAttributeSO Attribute;
    
    [HideLabel] [HorizontalGroup]
    public AttributeTrendService.TrendDirection TrendDirection = AttributeTrendService.TrendDirection.Rising;
    
    [HorizontalGroup] [Range(1, 100)] [HideLabel] [MeasureUnit("%")]
    public int ByPercent = 5;
    
    public string Describe()
    {
        return $"{Attribute.name} {TrendDirection.ToString().ToLower()} by {ByPercent}% in the last week";
    }
}

public class AttributeTrendCondition(
    AttributeTrendService trendService
) : WorldCondition<AttributeTrendConditionSpec>
{
    protected override bool IsTrue(AttributeTrendConditionSpec condition)
    {
        var direction = trendService.GetTrendDirection(condition.Attribute);
        if (direction != condition.TrendDirection)
            return false;

        float pct = Math.Abs(trendService.GetWeeklyPercentChange(condition.Attribute));
        return pct >= condition.ByPercent;
    }
}