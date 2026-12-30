using System;
using SolarHarmony.Crowd2D;
using UnityEngine;
using UnityEngine.Scripting.APIUpdating;
using Zenject;

namespace ShapeTheState.Gameplay;

[Serializable]
[MovedFrom(false, "ShapeTheState.Gameplay.World.Crowd")]
public class DepthScaleModuleConfig : CrowdModule
{
    [Min(0f)] public float ScaleAtBottom = 0.75f;
    [Min(0f)] public float ScaleAtTop = 0.02f;

    public override string DisplayName => "Depth Scale";

    public override Type[] DependsOn => new[] { typeof(CrowdSpawnModuleConfig), typeof(CrowdSimulationModuleConfig) };
}

public class DepthScaleModule : CrowdModuleService<DepthScaleModuleConfig>
{
    [Inject] private IDepthScaleService _depthScaleService;

    protected override void OnUpdate(CrowdContext ctx, float deltaTime, DepthScaleModuleConfig config)
    {
        _depthScaleService.ScaleAtBottom = config.ScaleAtBottom;
        _depthScaleService.ScaleAtTop = config.ScaleAtTop;

        for (int i = 0; i < ctx.ActiveCount; i++)
        {
            ctx.PerInstanceScale[i] = _depthScaleService.GetScale(ctx.Positions[i].y);
        }
    }
}
