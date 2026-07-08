using System;
using System.Collections.Generic;
using System.Linq;
using ShapeTheState.Gameplay.GameplayLoop;
using SolarHarmony.Config;

namespace ShapeTheState.Gameplay.World.Attributes;

public class DailyPopulationBonusService(
    WorldAttributesService attributes,
    DayNightCycleController dayCycle,
    DailyPopulationBonusService.Config config
)
{
    [Serializable]
    public enum TrendDirection { Rising, Falling, Stable }

    public readonly struct BonusRecord
    {
        public readonly int Day;
        public readonly int Delta;
        public readonly int HappinessValue;

        public BonusRecord(int day, int delta, int happiness)
        {
            Day = day;
            Delta = delta;
            HappinessValue = happiness;
        }
    }

    public int LastBonus { get; private set; }
    public IReadOnlyList<BonusRecord> BonusHistory => _bonusHistory;
    private readonly List<BonusRecord> _bonusHistory = new();

    [Serializable, GameConfig]
    public class Config
    {
        public WorldAttributeSO Happiness;
        public WorldAttributeSO Population;

        public int HappyThreshold = 50;

        public float HighRisingRatio = 0.01f;
        public float HighFallingRatio = 0.02f;
        public float LowRisingRatio = 0.02f;
        public float LowFallingRatio = 0.01f;
        public int MinPopulationBonus = 1;
    }

    public void ApplyDailyPopulationBonus()
    {
        LastBonus = 0;
        ApplyBonus(config.Happiness, config.Population);
    }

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

    private void ApplyBonus(WorldAttributeSO happiness, WorldAttributeSO population)
    {
        int currentPopulation = attributes.GetAttribute(population);
        int happinessValue = attributes.GetAttribute(happiness);
        int delta = ComputePopulationBonus(happiness, currentPopulation);
        if (delta == 0)
            return;

        LastBonus = delta;
        _bonusHistory.Add(new BonusRecord(dayCycle.CurrentDay, delta, happinessValue));
        attributes.SetAttribute(population, currentPopulation + delta);
    }

    private int ComputePopulationBonus(WorldAttributeSO source, int population)
    {
        int happiness = attributes.GetAttribute(source);
        int slope = GetTrendSlope(source);
        bool isFlat = slope == 0;
        bool isRising = slope > 0;
        bool isHigh = happiness > config.HappyThreshold;

        if (isFlat)
            return 0;

        float ratio = (isHigh, isRising) switch
        {
            (true, true)   =>  config.HighRisingRatio,
            (true, false)  => -config.HighFallingRatio,
            (false, true)  =>  config.LowRisingRatio,
            (false, false) => -config.LowFallingRatio
        };

        int delta = (int)Math.Round(population * ratio);
        int min = config.MinPopulationBonus;
        if (delta > 0 && delta < min) return min;
        if (delta < 0 && delta > -min) return -min;
        return delta;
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
