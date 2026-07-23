using System;
using UnityEngine;

namespace ShapeTheState.Utils.Maths;

public class SerializedArithmeticService
{
    public int Compute(int lhs, ArithmeticOperator @operator, int rhs)
    {
        return @operator switch
        {
            ArithmeticOperator.Set => rhs,
            ArithmeticOperator.Add => lhs + rhs,
            ArithmeticOperator.Subtract => lhs - rhs,
            ArithmeticOperator.Multiply => lhs * rhs,
            ArithmeticOperator.Divide => lhs / rhs,
            _ => throw new ArgumentOutOfRangeException(nameof(@operator), @operator, null)
        };
    }
}