using SolarHarmony.CQS;
using UnityEngine.Scripting.APIUpdating;

namespace ShapeTheState.Gameplay;

[MovedFrom(false, "ShapeTheState.Gameplay.World.Conditions")]
public abstract class WorldCondition<T> : Query<T, bool> where T : IWorldConditionSpec
{
    protected sealed override bool Execute(T condition) => IsTrue(condition);

    protected abstract bool IsTrue(T condition);
}
