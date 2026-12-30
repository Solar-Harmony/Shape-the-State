using System;
using ArtificeToolkit.Attributes;
using SolarHarmony.ArtificeToolkitExtensions;
using UnityEngine.Scripting.APIUpdating;

namespace ShapeTheState.Gameplay;

[Serializable] [TypePickerName("Schedule a dialogue sequence")]
[MovedFrom(false, "ShapeTheState.Gameplay.World.SideEffects.Impl")]
public sealed class ScheduleSequenceEffectSpec : ISideEffectDefinition
{
    [Required]
    public DialogueSequenceSO Sequence;
    public int DaysFromNow;
}

public class ScheduleSequenceEffect(SequenceDayScheduler scheduler) : SideEffect<ScheduleSequenceEffectSpec>
{
    protected override void Execute(ScheduleSequenceEffectSpec spec)
    {
        scheduler.ScheduleIn(spec.Sequence, spec.DaysFromNow);
    }
}