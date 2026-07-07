using System.Collections.Generic;

namespace ShapeTheState.Gameplay.World.Attributes;

public class WorldAttribute(WorldAttributeSO config, int historySize)
{
    public WorldAttributeSO Config { get; } = config;
    public int Value => ValueHistory[^1];
    public readonly List<int> ValueHistory = new(historySize) { config.StartingValue };
}