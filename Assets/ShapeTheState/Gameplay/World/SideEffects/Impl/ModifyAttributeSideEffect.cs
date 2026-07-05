using System;
using ArtificeToolkit.Attributes;
using ShapeTheState.Gameplay.World.Attributes;

namespace ShapeTheState.Gameplay.World.SideEffects.Impl;

[Serializable]
public class ModifyAttributeSideEffectSpec : ISideEffectDefinition
{
    [Required]
    public WorldAttributeSO Aspect;
    public int Delta;
}

public class ModifyAttributeSideEffect(WorldAttributesService attributesService) : SideEffect<ModifyAttributeSideEffectSpec>
{
    protected override void Execute(ModifyAttributeSideEffectSpec spec)
    {
        attributesService.ModifyAttribute(spec.Aspect, spec.Delta);
    }
}