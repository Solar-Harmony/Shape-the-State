using System;
using ArtificeToolkit.Attributes;
using ShapeTheState.Gameplay.Events;

namespace ShapeTheState.Gameplay.Dialogue;

[Serializable]
public class EventCountCondition : DialogueCondition
{
    [Required]
    [HorizontalGroup("Condition"), HideLabel]
    public DialogueSequenceSO Sequence;
}