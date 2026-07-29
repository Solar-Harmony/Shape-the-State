using System;
using ShapeTheState.Crowd;
using Unity.Jobs;
using Unity.Mathematics;
using UnityEngine;
using UnityEngine.Splines;

namespace ShapeTheState.Gameplay.World.Crowd;

[Serializable]
public class PortalCullingModuleConfig : CrowdModule
{
    public SplineContainer PortalSpline;
    [Min(8)] public int SampleCount = 32;

    public override string DisplayName => "Portal Culling";
}

public class PortalCullingModule : CrowdModuleService<PortalCullingModuleConfig>
{
    protected override void OnUpdate(CrowdContext ctx, float deltaTime, PortalCullingModuleConfig config)
    {
        int portalPointCount;
        if (config.PortalSpline != null && config.PortalSpline.Spline != null && config.PortalSpline.Spline.Count >= 2)
        {
            int count = Mathf.Min(config.SampleCount, CrowdContext.MaxPortalPoints);
            for (int i = 0; i < count; i++)
            {
                float t = i / (float)count;
                float3 world = config.PortalSpline.EvaluatePosition(t);
                ctx.PortalPolygon[i] = new Vector2(world.x, world.y);
            }
            portalPointCount = count;
        }
        else
        {
            portalPointCount = 0;
        }

        ctx.PortalPointCount = portalPointCount;

        new PortalVisibilityJob
        {
            Positions        = ctx.Positions,
            IsFrozen         = ctx.IsFrozen,
            VisibleOrder     = ctx.VisibleOrder,
            VisibleCount     = ctx.VisibleCount,
            PortalPolygon    = ctx.PortalPolygon,
            PortalPointCount = portalPointCount,
            ActiveCount      = ctx.ActiveCount,
        }.Schedule().Complete();
    }
}
