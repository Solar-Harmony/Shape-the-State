using System;
using ArtificeToolkit.Attributes;
using ShapeTheState.Gameplay.Events;

namespace ShapeTheState.Gameplay.Dialogue;

[Serializable]
public class SequenceCountCondition : ICondition
{
    [Required]
    [HorizontalGroup, HideLabel]
    public DialogueSequenceSO Sequence;
    
    [HorizontalGroup, HideLabel]
    public ComparisonOperator Operator;
    
    [MinValue(0)]
    [HorizontalGroup, HideLabel]
    public int Value;
}