using System;
using ArtificeToolkit.Attributes;
using ShapeTheState.Gameplay.Dialogue;
using ShapeTheState.Gameplay.Dialogue.Sequence;
using ShapeTheState.Gameplay.GameplayLoop;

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

    [MinValue(0)]
    public int DaysSincePlayed;
}

public class SequenceCountCondition(
    DialogueHistoryService historyService,
    DayNightCycleController calendar
) : WorldCondition<SequenceCountConditionSpec>
{
    protected override bool IsTrue(SequenceCountConditionSpec condition)
    {
        int count = historyService.GetPlayCount(condition.Sequence);
        bool playedEnoughTimes = WorldConditionsService.EvaluateComparison(count, condition.Operator, condition.Value);
        if (!playedEnoughTimes) 
            return false;
        
        int lastPlayedDay = historyService.GetLastPlayedDay(condition.Sequence);
        bool beenLongEnough = calendar.CurrentDay - lastPlayedDay >= condition.DaysSincePlayed;
        return beenLongEnough;
    }
}
