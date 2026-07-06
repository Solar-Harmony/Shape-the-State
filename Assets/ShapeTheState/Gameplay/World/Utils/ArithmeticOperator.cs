using System;
using UnityEngine;

namespace ShapeTheState.Gameplay.World.Utils;

[Serializable]
public enum ArithmeticOperator
{
    [InspectorName("≔")] Set,
    [InspectorName("+")] Add,
    [InspectorName("-")] Subtract,
    [InspectorName("×")] Multiply,
    [InspectorName("÷")] Divide
}