using System;
using ArtificeToolkit.Attributes;
using BandoWare.GameplayTags;

namespace ShapeTheState.Gameplay.Events;

[Serializable]
public class SetTagSideEffect : IDialogueSideEffect
{
    [Required]
    public GameplayTag Tag;
}