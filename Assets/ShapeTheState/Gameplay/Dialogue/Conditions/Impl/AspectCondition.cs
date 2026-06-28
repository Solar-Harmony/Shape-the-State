using System;
using ArtificeToolkit.Attributes;
using ShapeTheState.Gameplay.Kingdom;

namespace ShapeTheState.Gameplay.Dialogue;

[Serializable]
public class AspectCondition : DialogueCondition
{
    [Required]
    [HorizontalGroup(Group), HideLabel]
    public KingdomAspectSO Aspect;
}