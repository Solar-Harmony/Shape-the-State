using System;
using UnityEngine;

namespace ShapeTheState.Utils.Maths;

[Serializable]
public enum ComparisonOperator
{
    [InspectorName("≥")] GreaterThanOrEqual,
    [InspectorName("<")] LessThan,
    [InspectorName("≤")] LessThanOrEqual,
    [InspectorName(">")] GreaterThan,
    [InspectorName("=")] Equal,
    [InspectorName("≠")] NotEqual
}

public static class ComparisonOperatorExtensions
{
    public static string ToSymbol(this ComparisonOperator op)
    {
        return op switch
        {
            ComparisonOperator.GreaterThanOrEqual => "≥",
            ComparisonOperator.LessThan          => "<",
            ComparisonOperator.LessThanOrEqual   => "≤",
            ComparisonOperator.GreaterThan       => ">",
            ComparisonOperator.Equal             => "=",
            ComparisonOperator.NotEqual          => "≠",
            _                                     => "?"
        };
    }
}