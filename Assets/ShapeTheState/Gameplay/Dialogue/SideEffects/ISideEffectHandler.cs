using System;

namespace ShapeTheState.Gameplay.Events;

public interface ISideEffectHandler
{
    Type EffectType { get; }
    void Execute(IDialogueSideEffect effect);
}

public abstract class SideEffectHandler<T> : ISideEffectHandler where T : IDialogueSideEffect
{
    public Type EffectType => typeof(T);

    public void Execute(IDialogueSideEffect effect)
    {
        if (effect is T typedEffect)
        {
            Execute(typedEffect);
        }
    }

    protected abstract void Execute(T effect);
}