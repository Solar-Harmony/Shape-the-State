using SolarHarmony.CQS;

namespace ShapeTheState.Gameplay;

public interface IWorldConditionSpec : ICommandSpec
{
    string Describe();
}
