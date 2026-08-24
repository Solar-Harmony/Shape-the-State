using System;
using ArtificeToolkit.Attributes;
using SolarHarmony.ArtificeToolkitExtensions;
using BandoWare.GameplayTags;
using ShapeTheState.Gameplay.Dialogue;

namespace ShapeTheState.Gameplay.World.SideEffects.Impl;

[Serializable] [TypePickerName("Set a gameplay tag")]
public sealed class SetTagEffectSpec : ISideEffectDefinition
{
    [ValidateInput(nameof(IsValid), "Provide a valid tag.")]
    public GameplayTag Tag;

    private bool IsValid()
    {
        return Tag is { IsNone: false, IsValid: true };
    }
}

public class SetTagEffect(WorldTagsService tags) : SideEffect<SetTagEffectSpec>
{
    protected override void Execute(SetTagEffectSpec spec)
    {
        tags.AddTag(spec.Tag);
    }
}