using System;
using ArtificeToolkit.Attributes;
using ShapeTheState.Gameplay.Kingdom;

namespace ShapeTheState.Gameplay.Events;

[Serializable]
public record ChangeKingdomState : IDialogueSideEffect
{
    [Required]
    public KingdomAspectSO Aspect;
    public int Delta;
}