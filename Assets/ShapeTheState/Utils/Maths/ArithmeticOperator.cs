using System;
using UnityEngine;

namespace ShapeTheState.Utils;

[Serializable]
public enum ArithmeticOperator
{
    [InspectorName("≔")] Set,
    [InspectorName("+")] Add,
    [InspectorName("-")] Subtract,
    [InspectorName("×")] Multiply,
    [InspectorName("÷")] Divide
}