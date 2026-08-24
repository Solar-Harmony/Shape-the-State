using System;
using ArtificeToolkit.Attributes;
using SolarHarmony.ArtificeToolkitExtensions;
using ShapeTheState.Gameplay.World.Attributes;
using ShapeTheState.Utils.Maths;
using UnityEngine;
using UnityEngine.Serialization;

namespace ShapeTheState.Gameplay.World.SideEffects.Impl;
 
[Serializable] [TypePickerName("Modify an attribute")]
public sealed class ModifyAttributeSideEffectSpec : ISideEffectDefinition
{
    [Required]
    public WorldAttributeSO Attribute;
    public ArithmeticOperator Operator = ArithmeticOperator.Add;
    public int Value;
}

public class ModifyAttributeSideEffect(
    WorldAttributesService attributesService,
    SerializedArithmeticService arithmeticService
) : SideEffect<ModifyAttributeSideEffectSpec>
{
    protected override void Execute(ModifyAttributeSideEffectSpec spec)
    {
        int currentValue = attributesService.GetAttribute(spec.Attribute);
        attributesService.SetAttribute(spec.Attribute, arithmeticService.Compute(currentValue, spec.Operator, spec.Value));
    }
}