using System;
using ArtificeToolkit.Attributes;

namespace ShapeTheState.Gameplay.Dialogue;

[Serializable]
public abstract class DialogueCondition
{
    protected const string Group = "Condition";
    
    [HorizontalGroup(Group), HideLabel] [Sort(66)]
    public ComparisonOperator Operator;
        
    [MinValue(0)]
    [HorizontalGroup(Group), HideLabel] [Sort(67)]
    public int Value;
}