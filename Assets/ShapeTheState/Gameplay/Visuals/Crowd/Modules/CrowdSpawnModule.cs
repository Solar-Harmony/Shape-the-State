using System;
using ShapeTheState.Crowd;
using ShapeTheState.Gameplay.World.Attributes;
using Unity.Collections;
using UnityEngine;
using Random = UnityEngine.Random;

namespace ShapeTheState.Gameplay.World.Crowd;

public class SpawnModuleData : IDisposable
{
    public NativeArray<bool> HasNightLight;

    public void Allocate(int maxInstances)
    {
        if (HasNightLight.IsCreated)
            return;

        HasNightLight = new NativeArray<bool>(maxInstances, Allocator.Persistent);
    }

    public void Dispose()
    {
        if (HasNightLight.IsCreated)
            HasNightLight.Dispose();
    }
}

[Serializable]
public class CrowdSpawnModuleConfig : CrowdModule
{
    public WorldAttributeSO PopulationAttribute;
    [Min(1)] public float PopulationPerSprite = 1f;
    [Min(0)] public int FallbackCount = 201;
    [Min(0f)] public float TopBias = 2f;

    public override string DisplayName => "Spawn";

    public override Type[] DependsOn => Type.EmptyTypes;
}

public class CrowdSpawnModule : CrowdModuleService<CrowdSpawnModuleConfig>
{
    private readonly WorldAttributesService _attributes;
    private SpawnModuleData _data;

    public CrowdSpawnModule(WorldAttributesService attributes)
    {
        _attributes = attributes;
    }

    protected override void OnInitialize(CrowdContext ctx, CrowdSpawnModuleConfig config)
    {
        _data = new SpawnModuleData();
        _data.Allocate(ctx.MaxInstances);
        ctx.Register(_data);
        ctx.GenerateTargetPool(config.TopBias);
    }

    protected override void OnUpdate(CrowdContext ctx, float deltaTime, CrowdSpawnModuleConfig config)
    {
        int desired = ResolveDesiredCount(ctx, config);
        SpawnNewInstances(ctx, desired, config);
    }

    protected override void OnDispose(CrowdContext ctx, CrowdSpawnModuleConfig config)
    {
        ctx.Unregister<SpawnModuleData>();
        _data?.Dispose();
        _data = null;
    }

    private int ResolveDesiredCount(CrowdContext ctx, CrowdSpawnModuleConfig config)
    {
        if (_attributes != null && config.PopulationAttribute != null &&
            _attributes.Attributes.ContainsKey(config.PopulationAttribute))
        {
            int population = _attributes.GetAttribute(config.PopulationAttribute);
            return Mathf.Clamp(Mathf.RoundToInt(population / config.PopulationPerSprite), 0, ctx.MaxInstances);
        }

        return Mathf.Clamp(config.FallbackCount, 0, ctx.MaxInstances);
    }

    private void SpawnNewInstances(CrowdContext ctx, int desired, CrowdSpawnModuleConfig config)
    {
        if (ctx.BoundsArea == null || !ctx.BoundsArea.IsValid)
            return;

        while (ctx.SpawnedCount < desired)
        {
            int i = ctx.SpawnedCount;
            ctx.Positions[i]     = ctx.BoundsArea.RandomPointInside(config.TopBias);
            ctx.Targets[i]       = ctx.BoundsArea.RandomPointInside(config.TopBias);
            ctx.SpriteIndex[i]   = Random.Range(0, ctx.SpriteCount);
            _data.HasNightLight[i] = Random.value < 0.5f;
            ctx.IsFrozen[i]      = false;
            ctx.PerInstanceScale[i] = 1f;
            ctx.SpawnedCount++;
        }

        ctx.ActiveCount = desired;
    }
}