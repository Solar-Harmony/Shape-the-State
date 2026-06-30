namespace ShapeTheState.Gameplay.World.Attributes;

public class WorldAttribute(WorldAttributeSO config)
{
    public WorldAttributeSO Config = config;
    public int Value = config.StartingValue;
}