using ShapeTheState.Gameplay.Dialogue;

namespace ShapeTheState.Gameplay.Events;

public class SetTagSideEffectHandler(WorldTagsService tags) : SideEffectHandler<SetTagSideEffect>
{
    protected override void Execute(SetTagSideEffect effect)
    {
        tags.AddTag(effect.Tag);
    }
}