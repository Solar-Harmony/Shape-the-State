using System;
using ArtificeToolkit.Attributes;
using ShapeTheState.Gameplay.World.Attributes;
using ShapeTheState.Gameplay.World.Utils;
using UnityEngine;
using UnityEngine.Serialization;

namespace ShapeTheState.Gameplay.World.SideEffects.Impl;

[Serializable]
public class ModifyAttributeSideEffectSpec : ISideEffectDefinition
{
    [Required] [FormerlySerializedAs("Aspect")]
    public WorldAttributeSO Attribute;

    public ArithmeticOperator Operator = ArithmeticOperator.Add;
    
    [FormerlySerializedAs("Delta")]
    public int Value;
}

public class ModifyAttributeSideEffect(
    WorldAttributesService attributesService,
    ArithmeticService arithmeticService
) : SideEffect<ModifyAttributeSideEffectSpec>
{
    protected override void Execute(ModifyAttributeSideEffectSpec spec)
    {
        int currentValue = attributesService.GetAttribute(spec.Attribute);
        attributesService.SetAttribute(spec.Attribute, arithmeticService.Compute(currentValue, spec.Operator, spec.Value));
    }
}