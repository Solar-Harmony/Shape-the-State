using System;
using ArtificeToolkit.Attributes;
using ShapeTheState.Gameplay.Kingdom;

namespace ShapeTheState.Gameplay.Dialogue;

[Serializable]
public class AspectCondition : ICondition
{
    [Required]
    [HorizontalGroup, HideLabel]
    public KingdomAspectSO Aspect;
    
    [HorizontalGroup, HideLabel]
    public ComparisonOperator Operator;
        
    [MinValue(0)]
    [HorizontalGroup, HideLabel]
    public int Value;
}