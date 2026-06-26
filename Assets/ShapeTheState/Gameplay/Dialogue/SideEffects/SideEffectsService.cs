using System;
using ShapeTheState.Gameplay.Kingdom;
using Zenject;

namespace ShapeTheState.Gameplay.Events;

public class SideEffectsService(KingdomAspectsService aspectsService)
{
    public event Action<IDialogueSideEffect> OnSideEffectExecuted;

    public void Execute(IDialogueSideEffect effect)
    {
        if (effect is ChangeKingdomState fx)
        {
            aspectsService.ModifyAspect(fx.Aspect, fx.Delta);
        }
        OnSideEffectExecuted?.Invoke(effect);
    }
}
