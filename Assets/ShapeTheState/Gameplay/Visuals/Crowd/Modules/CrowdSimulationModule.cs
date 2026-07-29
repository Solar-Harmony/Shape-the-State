using System;
using ShapeTheState.Crowd;
using Unity.Jobs;
using UnityEngine;

namespace ShapeTheState.Gameplay.World.Crowd;

[Serializable]
public class CrowdSimulationModuleConfig : CrowdModule
{
    [Min(0f)] public float MinSpeed = 0.4f;
    [Min(0f)] public float MaxSpeed = 1.2f;
    [Min(0.01f)] public float ArriveDistance = 0.15f;

    public override string DisplayName => "Simulation";
}

public class CrowdSimulationModule : CrowdModuleService<CrowdSimulationModuleConfig>
{
    protected override void OnUpdate(CrowdContext ctx, float deltaTime, CrowdSimulationModuleConfig config)
    {
        new SimulateJob
        {
            Positions      = ctx.Positions,
            Targets        = ctx.Targets,
            Speeds         = ctx.Speeds,
            FacingLeft     = ctx.FacingLeft,
            PoolIndices    = ctx.PoolIndices,
            TargetPool     = ctx.TargetPool,
            IsFrozen       = ctx.IsFrozen,
            ActiveCount    = ctx.ActiveCount,
            DeltaTime      = deltaTime,
            ArriveDistance = config.ArriveDistance,
        }.Schedule().Complete();
    }
}
