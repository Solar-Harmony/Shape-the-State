using System;
using ShapeTheState.Crowd;

namespace ShapeTheState.Gameplay.World.Crowd;

[Serializable]
public class SpriteSelectionModuleConfig : CrowdModule
{
    public override string DisplayName => "Sprite Selection";
}

public class SpriteSelectionModule : CrowdModuleService<SpriteSelectionModuleConfig>
{
}
