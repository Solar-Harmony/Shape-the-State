using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace ShapeTheState.Gameplay.World.SideEffects;

public class WorldSideEffectsService
{
    private readonly Dictionary<Type, ISideEffect> _handlers;
    
    public WorldSideEffectsService(List<ISideEffect> effects)
    {
        _handlers = effects.ToDictionary(h => h.EffectType);
    }
    
    public event Action<ISideEffectDefinition> OnSideEffectExecuted;

    public void Execute(ISideEffectDefinition spec)
    {
        Type effectType = spec.GetType();
        _handlers.TryGetValue(effectType, out ISideEffect effect);
        if (effect == null)
            throw new InvalidOperationException($"Side effect not registered: '{effectType.Name}'");
        
        effect.Execute(spec);
        OnSideEffectExecuted?.Invoke(spec);
    }
}
