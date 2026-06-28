using ShapeTheState.Gameplay.Kingdom;

namespace ShapeTheState.Gameplay.Events;

public class ChangeKingdomStateHandler(KingdomAspectsService aspectsService) : SideEffectHandler<ChangeKingdomState>
{
    protected override void Execute(ChangeKingdomState effect)
    {
        aspectsService.ModifyAspect(effect.Aspect, effect.Delta);
    }
}