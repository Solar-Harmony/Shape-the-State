using System;
using ArtificeToolkit.Attributes;

namespace ShapeTheState.Gameplay;

[Serializable]
public class ScheduledSequence
{
    [Required]
    public DialogueSequenceSO Sequence;

    [MinValue(1)]
    public int Day;
}