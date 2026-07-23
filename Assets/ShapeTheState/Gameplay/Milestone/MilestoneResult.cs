using System;
using ArtificeToolkit.Attributes;
using ShapeTheState.Gameplay.World.Attributes;
using ShapeTheState.Utils.Maths;

namespace ShapeTheState.Gameplay.Milestone;

[Serializable]
public class MilestoneResult
{
    public WorldAttributeSO Attribute;
    public ArithmeticOperator Operator;
    [MinValue(1)] public int Operand;
}