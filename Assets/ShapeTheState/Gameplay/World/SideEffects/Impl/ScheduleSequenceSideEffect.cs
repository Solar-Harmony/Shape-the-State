using System;
using ArtificeToolkit.Attributes;
using SolarHarmony.ArtificeToolkitExtensions;
using ShapeTheState.Gameplay.Dialogue.Sequence;
using ShapeTheState.Gameplay.GameplayLoop;
using ShapeTheState.Gameplay.GameplayLoop.Scheduler;

namespace ShapeTheState.Gameplay.World.SideEffects.Impl;

[Serializable] [TypePickerName("Schedule a dialogue sequence")]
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