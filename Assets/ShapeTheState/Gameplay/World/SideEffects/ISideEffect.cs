using System;

namespace ShapeTheState.Gameplay.World.SideEffects;

public interface ISideEffect
{
    Type EffectType { get; }
    void Execute(ISideEffectDefinition effect);
}