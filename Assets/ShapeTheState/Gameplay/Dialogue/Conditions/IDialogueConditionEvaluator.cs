using System;

namespace ShapeTheState.Gameplay.Dialogue;

public interface IDialogueConditionEvaluator
{
    Type ConditionType { get; }
    bool Evaluate(IDialogueCondition condition);
}

public abstract class DialogueConditionEvaluator<T> : IDialogueConditionEvaluator where T : IDialogueCondition
{
    public Type ConditionType => typeof(T);

    public bool Evaluate(IDialogueCondition condition)
    {
        if (condition is T typedCondition)
        {
            return Evaluate(typedCondition);
        }
        return false;
    }

    protected abstract bool Evaluate(T condition);
}