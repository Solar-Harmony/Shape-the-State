using System;
using System.Linq;

namespace ShapeTheState.Gameplay.World.Attributes;

public class DerivedAttributesService(
    WorldAttributesService attributes
)
{
    public double ComputeLinearRegressionSlope(int[] valuesY)
    {
        int numValues = valuesY.Length;
        if (numValues < 2) 
            throw new ArgumentException("At least 2 values are required.");
        
        long sumX = Sum(numValues);
        long sumY = valuesY.Sum();
        long sumXY = valuesY.Select((y, x) => (long)y * x).Sum();
        long numerator = numValues * sumXY - sumX * sumY;
        long denominator = numValues * SumOfSquares(numValues) - sumX * sumX;
        return (double)numerator / denominator;

        long Sum(long n) => n * (n - 1) / 2;
        long SumOfSquares(long n) => n * (n - 1) * (2 * n - 1) / 6;
    }
}