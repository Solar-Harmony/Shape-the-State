using System.Collections.Generic;

namespace ShapeTheState.Gameplay.World.Attributes;

public class WorldAttribute(WorldAttributeSO config, int historySize)
{
    public WorldAttributeSO Config { get; } = config;
    public int Value => ValueHistory[^1];
    public readonly List<int> ValueHistory = new(historySize) { config.StartingValue };

    // Rolling snapshot of the attribute's value captured once per day. Used for
    // day-over-day trend analysis, independent of how many changes happen intraday.
    public readonly List<int> DailyHistory = new(historySize) { config.StartingValue };
}