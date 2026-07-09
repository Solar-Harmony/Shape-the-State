using System;
using ArtificeToolkit.Attributes;
using ShapeTheState.Gameplay.Dialogue.Sequence;

namespace ShapeTheState.Gameplay.GameplayLoop.Scheduler;

[Serializable]
public class ScheduledSequence
{
    [Required]
    public DialogueSequenceSO Sequence;

    [MinValue(1)]
    public int Day;
}