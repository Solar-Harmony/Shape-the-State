using System;
using ArtificeToolkit.Attributes;
using ShapeTheState.Gameplay.Kingdom;
using UnityEngine;

namespace ShapeTheState.Gameplay.Dialogue
{
    [Serializable]
    public enum ComparisonOperator
    {
        [InspectorName("≥")] GreaterThanOrEqual,
        [InspectorName(">")] GreaterThan,
        [InspectorName("≤")] LessThanOrEqual,
        [InspectorName("<")] LessThan,
        [InspectorName("=")] Equal,
        [InspectorName("≠")] NotEqual,
    }
    
    [Serializable]
    public class AspectCondition : IDialogueCondition
    {
        [Required]
        [HorizontalGroup("Condition"), HideLabel]
        public KingdomAspectSO Aspect;
        
        [HorizontalGroup("Condition"), HideLabel]
        public ComparisonOperator ComparisonOperator;
        
        [MinValue(0)]
        [HorizontalGroup("Condition"), HideLabel]
        public int Value;
    }
}