using System;
using ArtificeToolkit.Attributes;
using ShapeTheState.Gameplay.Dialogue;
using ShapeTheState.Gameplay.Dialogue.Sequence;

namespace ShapeTheState.Gameplay.World.Conditions.Impl;

[Serializable]
public class SequenceCountConditionSpec : IWorldConditionSpec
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

public class SequenceCountCondition(
    DialogueHistoryService historyService
) : WorldCondition<SequenceCountConditionSpec>
{
    protected override bool IsTrue(SequenceCountConditionSpec condition)
    {
        var numSequences = historyService.GetPlayCount(condition.Sequence);
        return WorldConditionsService.EvaluateComparison(numSequences, condition.Operator, condition.Value);
    }
}