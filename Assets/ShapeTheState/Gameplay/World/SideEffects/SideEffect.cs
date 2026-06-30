using System;

namespace ShapeTheState.Gameplay.World.SideEffects;

public abstract class SideEffect<T> : ISideEffect where T : ISideEffectDefinition
{
    public Type EffectType => typeof(T);

    public void Execute(ISideEffectDefinition effect)
    {
        if (effect is T typedEffect)
        {
            Execute(typedEffect);
        }
    }

    protected abstract void Execute(T spec);
}