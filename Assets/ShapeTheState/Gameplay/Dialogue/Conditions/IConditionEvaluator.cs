using System;

namespace ShapeTheState.Gameplay.Dialogue;

public interface IConditionEvaluator
{
    Type ConditionType { get; }
    bool IsTrue(ICondition condition);
}

public abstract class ConditionEvaluator<T> : IConditionEvaluator where T : ICondition
{
    public Type ConditionType => typeof(T);

    public bool IsTrue(ICondition condition)
    {
        if (condition is T typedCondition)
        {
            return IsTrue(typedCondition);
        }

        throw new ArgumentException("Incompatible condition type");
    }

    protected abstract bool IsTrue(T condition);
}