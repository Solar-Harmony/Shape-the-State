using SolarHarmony.CQS;

namespace ShapeTheState.Gameplay.World.Conditions;

public interface IWorldConditionSpec : ICommandSpec
{
    string Describe();
}
