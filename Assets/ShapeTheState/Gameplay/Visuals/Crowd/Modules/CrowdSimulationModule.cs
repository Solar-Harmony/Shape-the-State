using System;
using SolarHarmony.Crowd2D;
using Unity.Jobs;
using UnityEngine;
using UnityEngine.Scripting.APIUpdating;

namespace ShapeTheState.Gameplay;

[Serializable]
[MovedFrom(false, "ShapeTheState.Gameplay.World.Crowd")]
public class CrowdSimulationModuleConfig : CrowdModule
{
    [Min(0f)] public float MinSpeed = 0.1f;
    [Min(0f)] public float MaxSpeed = 0.2f;
    [Min(0.01f)] public float ArriveDistance = 0.15f;

    public override string DisplayName => "Simulation";

    public override Type[] DependsOn => new[] { typeof(CrowdSpawnModuleConfig) };

    public override Type[] InterchangeableWith => new[] { typeof(CrowdSplinePathModuleConfig) };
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
            ActiveCount    = ctx.ActiveCount,
            DeltaTime      = deltaTime,
            ArriveDistance = config.ArriveDistance,
            MinSpeed       = config.MinSpeed,
            MaxSpeed       = config.MaxSpeed,
        }.Schedule().Complete();
    }
}
