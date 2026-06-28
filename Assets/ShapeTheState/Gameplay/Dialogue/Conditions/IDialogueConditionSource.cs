using System;

namespace ShapeTheState.Gameplay.Dialogue;

public interface IDialogueConditionSource
{
    Type ConditionType { get; }
    int GetValue(DialogueCondition condition);
}

public abstract class DialogueConditionSource<T> : IDialogueConditionSource where T : DialogueCondition
{
    public Type ConditionType => typeof(T);

    public int GetValue(DialogueCondition condition)
    {
        if (condition is T typedCondition)
        {
            return GetValue(typedCondition);
        }

        throw new ArgumentException("Incompatible condition type");
    }

    protected abstract int GetValue(T condition);
}