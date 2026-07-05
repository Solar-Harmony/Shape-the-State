using System;
using ArtificeToolkit.Attributes;
using ShapeTheState.Gameplay.Dialogue;
using ShapeTheState.Gameplay.Dialogue.Sequence;
using ShapeTheState.Gameplay.GameplayLoop;
using ShapeTheState.Gameplay.World.Utils;

namespace ShapeTheState.Gameplay.World.Conditions.Impl;

[Serializable]
public class SequencePlayCountConditionSpec : IWorldConditionSpec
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

    public string Describe()
    {
        string name = Sequence ? Sequence.name : "???";
        string text = $"\"{name}\" played {Operator.ToSymbol()} {Value} times";
        if (DaysSincePlayed > 0)
            text += $" (within {DaysSincePlayed}d)";
        return text;
    }
}

public class SequencePlayCountCondition(
    DialogueHistoryService historyService,
    DayNightCycleController calendar,
    Comparator comparator
) : WorldCondition<SequencePlayCountConditionSpec>
{
    protected override bool IsTrue(SequencePlayCountConditionSpec condition)
    {
        int count = historyService.GetPlayCount(condition.Sequence);
        bool playedEnoughTimes = comparator.Compare(count, condition.Operator, condition.Value);
        if (!playedEnoughTimes) 
            return false;
        
        int lastPlayedDay = historyService.GetLastPlayedDay(condition.Sequence);
        bool beenLongEnough = calendar.CurrentDay - lastPlayedDay >= condition.DaysSincePlayed;
        return beenLongEnough;
    }
}
