using System;
using System.Collections.Generic;
using System.Linq;

namespace ShapeTheState.Gameplay.Events;

public class SideEffectsService
{
    private readonly Dictionary<Type, ISideEffectHandler> _handlers;
    
    public event Action<IDialogueSideEffect> OnSideEffectExecuted;

    public SideEffectsService(List<ISideEffectHandler> handlers)
    {
        _handlers = handlers.ToDictionary(h => h.EffectType);
    }

    public void Execute(IDialogueSideEffect effect)
    {
        if (_handlers.TryGetValue(effect.GetType(), out var handler))
        {
            handler.Execute(effect);
        }
        
        OnSideEffectExecuted?.Invoke(effect);
    }
}
