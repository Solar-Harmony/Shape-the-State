using SolarHarmony.CQS;

namespace ShapeTheState.Gameplay;

public abstract class WorldCondition<T> : Query<T, bool> where T : IWorldConditionSpec
{
    protected sealed override bool Execute(T condition) => IsTrue(condition);

    protected abstract bool IsTrue(T condition);
}
