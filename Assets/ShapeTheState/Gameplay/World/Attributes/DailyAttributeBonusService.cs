using System;
using System.Collections.Generic;
using ArtificeToolkit.Attributes;
using ShapeTheState.Gameplay.GameplayLoop;
using SolarHarmony.Config;

namespace ShapeTheState.Gameplay.World.Attributes;

public class DailyAttributeBonusService(
    WorldAttributesService attributes,
    AttributeTrendService trends,
    DayNightCycleController dayCycle,
    DailyAttributeBonusService.Config config
)
{
    public readonly struct BonusRecord
    {
        public readonly int Day;
        public readonly WorldAttributeSO Target;
        public readonly int Delta;
        public readonly int SourceValue;

        public BonusRecord(int day, WorldAttributeSO target, int delta, int sourceValue)
        {
            Day = day;
            Target = target;
            Delta = delta;
            SourceValue = sourceValue;
        }
    }

    public readonly struct BonusResult
    {
        public readonly WorldAttributeSO Target;
        public readonly int Delta;
        public readonly string Message;

        public BonusResult(WorldAttributeSO target, int delta, string message)
        {
            Target = target;
            Delta = delta;
            Message = message;
        }
    }

    [Serializable, GameConfig]
    public class Config
    {
        [ForceArtifice]
        public List<BonusRule> Rules = new();
    }

    public IReadOnlyList<BonusResult> LastBonuses => _lastBonuses;
    public IReadOnlyList<BonusRecord> BonusHistory => _bonusHistory;

    private readonly List<BonusResult> _lastBonuses = new();
    private readonly List<BonusRecord> _bonusHistory = new();

    public void ApplyDailyBonuses()
    {
        _lastBonuses.Clear();
        foreach (var rule in config.Rules)
        {
            if (rule.Source == null || rule.Target == null)
                continue;

            ApplyBonus(rule);
        }
    }

    private void ApplyBonus(BonusRule rule)
    {
        int currentTarget = attributes.GetAttribute(rule.Target);
        int sourceValue = attributes.GetAttribute(rule.Source);
        int delta = ComputeBonus(rule, currentTarget);
        if (delta == 0)
            return;

        string message = delta > 0 ? rule.RisingMessage.GetLocalizedString() : rule.FallingMessage.GetLocalizedString();
        _lastBonuses.Add(new BonusResult(rule.Target, delta, message));
        _bonusHistory.Add(new BonusRecord(dayCycle.CurrentDay, rule.Target, delta, sourceValue));
        attributes.SetAttribute(rule.Target, currentTarget + delta);
    }

    private int ComputeBonus(BonusRule rule, int targetValue)
    {
        int sourceValue = attributes.GetAttribute(rule.Source);
        var direction = trends.GetTrendDirection(rule.Source);
        bool isHigh = sourceValue > rule.HighThreshold;

        if (direction == AttributeTrendService.TrendDirection.Stable)
            return 0;

        bool isRising = direction == AttributeTrendService.TrendDirection.Rising;

        float ratio = (isHigh, isRising) switch
        {
            (true, true)   =>  rule.HighRisingRatio,
            (true, false)  => -rule.HighFallingRatio,
            (false, true)  =>  rule.LowRisingRatio,
            (false, false) => -rule.LowFallingRatio
        };

        int delta = (int)Math.Round(targetValue * ratio);
        int min = rule.MinBonus;
        if (delta > 0 && delta < min) return min;
        if (delta < 0 && delta > -min) return -min;
        return delta;
    }
}
