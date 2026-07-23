using System;

namespace ShapeTheState.Utils.Maths;

public class SerializedComparator
{
    public bool Compare(int currentVal, ComparisonOperator op, int targetVal)
    {
        return op switch
        {
            ComparisonOperator.Equal => currentVal == targetVal,
            ComparisonOperator.NotEqual => currentVal != targetVal,
            ComparisonOperator.LessThan => currentVal < targetVal,
            ComparisonOperator.GreaterThan => currentVal > targetVal,
            ComparisonOperator.LessThanOrEqual => currentVal <= targetVal,
            ComparisonOperator.GreaterThanOrEqual => currentVal >= targetVal,
            _ => throw new ArgumentOutOfRangeException(nameof(op), op, null)
        };
    }
}