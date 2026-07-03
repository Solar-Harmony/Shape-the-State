using System;
using ArtificeToolkit.Attributes;
using ShapeTheState.Gameplay.Dialogue.Sequence;
using ShapeTheState.Gameplay.GameplayLoop;

namespace ShapeTheState.Gameplay.World.SideEffects.Impl;

[Serializable]
public class ScheduleSequenceEffectSpec : ISideEffectDefinition
{
    [Required]
    public DialogueSequenceSO Sequence;
    public int DaysFromNow;
}

public class ScheduleSequenceEffect(SequenceScheduler scheduler) : SideEffect<ScheduleSequenceEffectSpec>
{
    protected override void Execute(ScheduleSequenceEffectSpec spec)
    {
        scheduler.ScheduleIn(spec.Sequence, spec.DaysFromNow);
    }
}