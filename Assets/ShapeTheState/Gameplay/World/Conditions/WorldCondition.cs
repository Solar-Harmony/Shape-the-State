using System;

namespace ShapeTheState.Gameplay.World.Conditions;

public abstract class WorldCondition<T> : IWorldCondition where T : IWorldConditionSpec
{
    public Type ConditionType => typeof(T);

    public bool IsTrue(IWorldConditionSpec condition)
    {
        if (condition is T typedCondition)
        {
            return IsTrue(typedCondition);
        }

        throw new ArgumentException("Incompatible condition type");
    }

    protected abstract bool IsTrue(T condition);
}