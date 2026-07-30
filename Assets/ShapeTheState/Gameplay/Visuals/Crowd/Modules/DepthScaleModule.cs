using System;
using ShapeTheState.Crowd;
using UnityEngine;

namespace ShapeTheState.Gameplay.World.Crowd;

[Serializable]
public class DepthScaleModuleConfig : CrowdModule
{
    [Min(0f)] public float ScaleAtBottom = 0.75f;
    [Min(0f)] public float ScaleAtTop = 0.02f;

    public override string DisplayName => "Depth Scale";

    public override Type[] DependsOn => new[] { typeof(CrowdSpawnModuleConfig), typeof(CrowdSimulationModuleConfig) };
}

public class DepthScaleModule : CrowdModuleService<DepthScaleModuleConfig>
{
    protected override void OnUpdate(CrowdContext ctx, float deltaTime, DepthScaleModuleConfig config)
    {
        float ySpan = Mathf.Max(0.0001f, ctx.AreaBounds.height);
        float yMin = ctx.AreaBounds.yMin;

        for (int i = 0; i < ctx.ActiveCount; i++)
        {
            float yNorm = Mathf.Clamp01((ctx.Positions[i].y - yMin) / ySpan);
            ctx.PerInstanceScale[i] = Mathf.Lerp(config.ScaleAtBottom, config.ScaleAtTop, yNorm);
        }
    }
}
