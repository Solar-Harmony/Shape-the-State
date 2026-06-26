using System;
using ShapeTheState.Gameplay.Kingdom;
using Zenject;

namespace ShapeTheState.Gameplay.Events
{
    public class SideEffectsService
    {
        [Inject] private KingdomAspectsService _aspectsService;

        public event Action<IDialogueSideEffect> OnSideEffectExecuted;

        public void Execute(IDialogueSideEffect effect)
        {
            if (effect is ChangeKingdomState fx)
            {
                _aspectsService.ModifyAspect(fx.Aspect, fx.Delta);
            }
            OnSideEffectExecuted?.Invoke(effect);
        }
    }
}