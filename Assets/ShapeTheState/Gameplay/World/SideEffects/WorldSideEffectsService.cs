using System.Collections.Generic;
using SolarHarmony.CQS;

namespace ShapeTheState.Gameplay.World.SideEffects;

public class WorldSideEffectsService(List<ICommand> handlers) : CommandExecutor<ISideEffectDefinition>(handlers)
{
    public new void Execute(ISideEffectDefinition spec) => base.Execute(spec);
}
