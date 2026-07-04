using System;
using UnityEngine;

namespace ShapeTheState.Gameplay.World.Utils;

[Serializable]
public enum ComparisonOperator
{
    [InspectorName("≥")] GreaterThanOrEqual,
    [InspectorName("<")] LessThan,
    [InspectorName("≤")] LessThanOrEqual,
    [InspectorName(">")] GreaterThan,
    [InspectorName("=")] Equal,
    [InspectorName("≠")] NotEqual,
}