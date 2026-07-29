using System;
using ShapeTheState.Crowd;
using ShapeTheState.Gameplay.World.Attributes;
using UnityEngine;
using Random = UnityEngine.Random;

namespace ShapeTheState.Gameplay.World.Crowd;

[Serializable]
public class CrowdSpawnModuleConfig : CrowdModule
{
    public WorldAttributeSO PopulationAttribute;
    [Min(1)] public float PopulationPerSprite = 5f;
    [Min(0)] public int FallbackCount = 200;

    public override string DisplayName => "Spawn";
}

public class CrowdSpawnModule : CrowdModuleService<CrowdSpawnModuleConfig>
{
    private readonly WorldAttributesService _attributes;

    public CrowdSpawnModule(WorldAttributesService attributes)
    {
        _attributes = attributes;
    }

    protected override void OnUpdate(CrowdContext ctx, float deltaTime, CrowdSpawnModuleConfig config)
    {
        int desired = ResolveDesiredCount(ctx, config);
        SpawnNewInstances(ctx, desired);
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

    private void SpawnNewInstances(CrowdContext ctx, int desired)
    {
        if (ctx.BoundsArea == null || !ctx.BoundsArea.IsValid)
            return;

        float topBias = 1.5f;

        while (ctx.SpawnedCount < desired)
        {
            int i = ctx.SpawnedCount;
            ctx.Positions[i]     = ctx.BoundsArea.RandomPointInside(topBias);
            ctx.Targets[i]       = ctx.BoundsArea.RandomPointInside(topBias);
            ctx.Speeds[i]        = Random.Range(0.4f, 1.2f);
            ctx.SpriteIndex[i]   = Random.Range(0, ctx.SpriteCount);
            ctx.HasNightLight[i] = Random.value < 0.5f;
            ctx.IsFrozen[i]      = false;
            ctx.PerInstanceScale[i] = 1f;
            ctx.SpawnedCount++;
        }

        ctx.ActiveCount = desired;
    }
}
