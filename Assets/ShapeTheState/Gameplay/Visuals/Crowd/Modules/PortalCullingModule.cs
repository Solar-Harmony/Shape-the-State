using System;
using SolarHarmony.Crowd2D;
using Unity.Mathematics;
using UnityEngine;
using UnityEngine.Scripting.APIUpdating;
using UnityEngine.Splines;

namespace ShapeTheState.Gameplay;

[Serializable]
[MovedFrom(false, "ShapeTheState.Gameplay.World.Crowd")]
public class PortalCullingModuleConfig : CrowdModule
{
    public SplineContainer PortalSpline;
    [Min(8)] public int SampleCount = 32;

    public override string DisplayName => "Portal Culling";

    public override Type[] DependsOn => new[] { typeof(CrowdSpawnModuleConfig) };
}

public class PortalCullingModule : CrowdModuleService<PortalCullingModuleConfig>
{
    protected override void OnUpdate(CrowdContext ctx, float deltaTime, PortalCullingModuleConfig config)
    {
        if (config.PortalSpline != null && config.PortalSpline.Spline != null && config.PortalSpline.Spline.Count >= 2)
        {
            int count = Mathf.Min(config.SampleCount, CrowdContext.MaxPortalPoints);
            for (int i = 0; i < count; i++)
            {
                float t = i / (float)count;
                float3 world = config.PortalSpline.EvaluatePosition(t);
                ctx.PortalPolygon[i] = new Vector2(world.x, world.y);
            }
            ctx.PortalPointCount = count;
        }
        else
        {
            ctx.PortalPointCount = 0;
        }
    }
}
