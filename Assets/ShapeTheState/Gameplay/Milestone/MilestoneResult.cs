using System;
using ArtificeToolkit.Attributes;
using ShapeTheState.Utils;

namespace ShapeTheState.Gameplay;

[Serializable]
public class MilestoneResult
{
    public WorldAttributeSO Attribute;
    public ArithmeticOperator Operator;
    [MinValue(1)] public int Operand;
}