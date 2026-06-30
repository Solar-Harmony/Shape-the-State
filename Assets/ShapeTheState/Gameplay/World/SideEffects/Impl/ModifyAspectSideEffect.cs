using System;
using ArtificeToolkit.Attributes;
using ShapeTheState.Gameplay.World.Attributes;

namespace ShapeTheState.Gameplay.World.SideEffects.Impl;

[Serializable]
public class ModifyAspectSideEffectSpec : ISideEffectDefinition
{
    [Required]
    public WorldAttributeSO Aspect;
    public int Delta;
}

public class ModifyAspectSideEffect(WorldAttributesService attributesService) : SideEffect<ModifyAspectSideEffectSpec>
{
    protected override void Execute(ModifyAspectSideEffectSpec spec)
    {
        attributesService.ModifyAspect(spec.Aspect, spec.Delta);
    }
}