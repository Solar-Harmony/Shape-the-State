using System;
using System.Collections.Generic;
using System.Linq;
using SolarHarmony.Config;

namespace ShapeTheState.Gameplay.World.Attributes;

public class WorldAttributesTrendBonusService(
    WorldAttributesService attributes,
    WorldAttributesTrendBonusService.Config config
)
{
    public IReadOnlyDictionary<WorldAttributeSO, int> LastBonuses => _lastBonuses;
    private readonly Dictionary<WorldAttributeSO, int> _lastBonuses = new();

    [Serializable, GameConfig]
    public class Config
    {
        // TODO: Is there a way to genericize this? Idk
        // So far it looks like a pretty specific mechanic.
        public WorldAttributeSO Happiness;
        public WorldAttributeSO Population;

        public int HighThreshold = 50;
        public int FlatSlopeThreshold = 1;
        public int HighRisingBonus = 1;
        public int HighFallingPenalty = 2;
        public int LowRisingBonus = 2;
        public int LowFallingPenalty = 1;
    }

    public void ApplyDailyBonuses()
    {
        _lastBonuses.Clear();
        ApplyBonus(config.Happiness, config.Population);
    }

    private void ApplyBonus(WorldAttributeSO source, WorldAttributeSO target)
    {
        int population = attributes.GetAttribute(target);
        int delta = ComputePopulationBonus(source, population);
        if (delta == 0)
            return;

        _lastBonuses[target] = delta;
        attributes.SetAttribute(target, population + delta);
    }
    
    private int ComputePopulationBonus(WorldAttributeSO source, int population)
    {
        int happiness = attributes.GetAttribute(source);
        int slope = ComputeWeeklyAttributeTrend(source);
        bool isFlat = Math.Abs(slope) < config.FlatSlopeThreshold;
        bool isRising = slope > 0;
        bool isHigh = happiness > config.HighThreshold;
        
        if (isFlat)
            return 0;

        return (isHigh, isRising) switch
        {
            (true, true)   => config.HighRisingBonus,
            (true, false)  => config.HighFallingPenalty,
            (false, true)  => config.LowRisingBonus,
            (false, false) => -config.LowFallingPenalty
        };
    }

    private int ComputeWeeklyAttributeTrend(WorldAttributeSO attribute)
    {
        var history = attributes.GetAttributeHistory(attribute);
        if (history.Count < 2)
            return 0;
        
        double result = ComputeLinearRegressionSlope(history);
        int roundedResult = (int)Math.Round(result, MidpointRounding.AwayFromZero);
        return roundedResult;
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