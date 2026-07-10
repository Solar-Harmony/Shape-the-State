using System;
using System.Collections.Generic;
using System.Linq;

namespace ShapeTheState.Gameplay.World.Attributes;

public class AttributeTrendService(
    WorldAttributesService attributes
)
{
    [Serializable]
    public enum TrendDirection { Rising, Falling, Stable }

    public int GetTrendSlope(WorldAttributeSO attribute)
    {
        return ComputeSmoothedSlope(attributes.GetAttributeHistory(attribute));
    }

    public TrendDirection GetTrendDirection(WorldAttributeSO attribute)
    {
        int slope = GetTrendSlope(attribute);
        if (slope == 0)
            return TrendDirection.Stable;
        return slope > 0 ? TrendDirection.Rising : TrendDirection.Falling;
    }

    public float GetWeeklyPercentChange(WorldAttributeSO attribute)
    {
        var history = attributes.GetAttributeHistory(attribute);
        if (history.Count < 2)
            return 0f;

        float first = history[0];
        float last = history[^1];
        if (first == 0f)
            return 0f;
        return (last - first) / first * 100f;
    }

    private static int ComputeSmoothedSlope(IReadOnlyList<int> history)
    {
        if (history.Count < 2)
            return 0;

        const int minPoints = 4;
        IReadOnlyList<int> effective = history;
        if (history.Count < minPoints)
        {
            var padded = new List<int>(minPoints);
            int padValue = history[0];
            for (int i = 0; i < minPoints - history.Count; i++)
                padded.Add(padValue);
            padded.AddRange(history);
            effective = padded;
        }

        double slope = ComputeLinearRegressionSlope(effective);
        return (int)Math.Round(slope, MidpointRounding.AwayFromZero);
    }

    private static double ComputeLinearRegressionSlope(IReadOnlyList<int> valuesY)
    {
        int numValues = valuesY.Count;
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
