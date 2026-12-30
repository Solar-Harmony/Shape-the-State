using System;
using ArtificeToolkit.Attributes;
using ShapeTheState.Utils;
using SolarHarmony.ArtificeToolkitExtensions;
using UnityEngine.Scripting.APIUpdating;

namespace ShapeTheState.Gameplay;

[Serializable] [TypePickerName("Compare dialogue play count")]
[MovedFrom(false, "ShapeTheState.Gameplay.World.Conditions.Impl")]
public sealed class SequencePlayCountConditionSpec : IWorldConditionSpec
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
    DialogueHistory history,
    DayNightCycleController calendar,
    SerializedComparator comparator
) : WorldCondition<SequencePlayCountConditionSpec>
{
    protected override bool IsTrue(SequencePlayCountConditionSpec condition)
    {
        int count = history.GetPlayCount(condition.Sequence);
        bool playedEnoughTimes = comparator.Compare(count, condition.Operator, condition.Value);
        if (!playedEnoughTimes) 
            return false;
        
        int lastPlayedDay = history.GetLastPlayedDay(condition.Sequence);
        bool beenLongEnough = calendar.CurrentDay - lastPlayedDay >= condition.DaysSincePlayed;
        return beenLongEnough;
    }
}
