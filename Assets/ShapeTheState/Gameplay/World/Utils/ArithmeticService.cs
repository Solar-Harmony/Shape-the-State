using System;

namespace ShapeTheState.Gameplay.World.Utils;

public class ArithmeticService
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