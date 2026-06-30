using System;
using System.Collections.Generic;
using System.Linq;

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
        if (_handlers.TryGetValue(spec.GetType(), out ISideEffect effect))
        {
            effect.Execute(spec);
        }
        
        OnSideEffectExecuted?.Invoke(spec);
    }
}
