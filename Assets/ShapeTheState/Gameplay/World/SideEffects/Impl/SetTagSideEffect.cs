using System;
using ArtificeToolkit.Attributes;
using BandoWare.GameplayTags;
using SolarHarmony.ArtificeToolkitExtensions;
using UnityEngine.Scripting.APIUpdating;

namespace ShapeTheState.Gameplay;

[Serializable] [TypePickerName("Set a gameplay tag")]
[MovedFrom(false, "ShapeTheState.Gameplay.World.SideEffects.Impl")]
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