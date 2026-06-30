using System;
using ArtificeToolkit.Attributes;
using BandoWare.GameplayTags;
using ShapeTheState.Gameplay.Dialogue;

namespace ShapeTheState.Gameplay.World.SideEffects.Impl;

[Serializable]
public class SetTagEffectSpec : ISideEffectDefinition
{
    [Required]
    public GameplayTag Tag;
}

public class SetTagEffect(WorldTagsService tags) : SideEffect<SetTagEffectSpec>
{
    protected override void Execute(SetTagEffectSpec spec)
    {
        tags.AddTag(spec.Tag);
    }
}