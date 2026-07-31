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
    [Min(0f)] public float FadeInDuration = 0.5f;
    [Min(0f)] public float FadeOutDuration = 1f;

    public override string DisplayName => "Spawn";

    public override Type[] DependsOn => Type.EmptyTypes;
}

public class CrowdSpawnModule : CrowdModuleService<CrowdSpawnModuleConfig>
{
    private readonly WorldAttributesService _attributes;
    private SpawnModuleData _data;
    private bool _debugLoggedSpawn;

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
        _debugLoggedSpawn = false;
    }

    protected override void OnUpdate(CrowdContext ctx, float deltaTime, CrowdSpawnModuleConfig config)
    {
        ctx.TryGet<TopologicalRoadGraphData>(out var graphData);
        ctx.TryGet<WanderBehaviorData>(out var wanderData);

        if (graphData != null)
            UpdateLifecycle(ctx, graphData, deltaTime, config);

        if (graphData != null)
            CompactDeadPawns(ctx, graphData, wanderData);

        int desired = ResolveDesiredCount(ctx, config, wanderData);

        if (!_debugLoggedSpawn)
        {
            _debugLoggedSpawn = true;
            Debug.Log($"[CrowdSpawnModule] Desired={desired}, Max={ctx.MaxInstances}, " +
                $"GraphRegistered={graphData != null}, " +
                $"WanderDataRegistered={wanderData != null}, " +
                $"BoundsArea valid={ctx.BoundsArea != null && ctx.BoundsArea.IsValid}, " +
                $"Sprites loaded={ctx.SpriteCount}");
        }

        SpawnNewInstances(ctx, desired, config, graphData, wanderData);
    }

    protected override void OnDispose(CrowdContext ctx, CrowdSpawnModuleConfig config)
    {
        ctx.Unregister<SpawnModuleData>();
        _data?.Dispose();
        _data = null;
    }

    private int ResolveDesiredCount(CrowdContext ctx, CrowdSpawnModuleConfig config, WanderBehaviorData wander)
    {
        float baseCount = config.FallbackCount;

        if (_attributes != null && config.PopulationAttribute != null &&
            _attributes.Attributes.ContainsKey(config.PopulationAttribute))
        {
            int population = _attributes.GetAttribute(config.PopulationAttribute);
            baseCount = Mathf.RoundToInt(population / config.PopulationPerSprite);
        }

        if (wander != null && wander.VisibleFraction > 0f)
            baseCount = Mathf.RoundToInt(baseCount * wander.VisibleFraction);

        return Mathf.Clamp(Mathf.RoundToInt(baseCount), 0, ctx.MaxInstances);
    }

    private void SpawnNewInstances(CrowdContext ctx, int desired, CrowdSpawnModuleConfig config,
        TopologicalRoadGraphData graph, WanderBehaviorData wander)
    {
        if (graph != null && graph.EdgeCount > 0)
        {
            SpawnOnSplineNetwork(ctx, graph, desired, wander);
            return;
        }

        SpawnInBounds(ctx, desired, config.TopBias, graph);
    }

    private void SpawnOnSplineNetwork(CrowdContext ctx, TopologicalRoadGraphData graph, int desired, WanderBehaviorData wander)
    {
        while (ctx.SpawnedCount < desired)
        {
            int i = ctx.SpawnedCount;
            int edgeIdx = Random.Range(0, graph.EdgeCount);
            float arcDist = Random.Range(0f, graph.EdgeLength[edgeIdx]);
            bool forward = Random.value > 0.5f;

            ctx.Positions[i] = graph.EvaluatePosition(edgeIdx, arcDist);
            ctx.Targets[i] = ctx.Positions[i];

            graph.EntityEdgeIndex[i] = edgeIdx;
            graph.EntityArcDist[i] = arcDist;
            graph.EntityForward[i] = forward;
            graph.EntityRngState[i] = (uint)(i * 0x9E3779B9u + 1u);
            graph.EntityCooldown[i] = 0f;
            graph.EntitySpeed[i] = 0f;

            graph.EntityLifecycleState[i] = EntityLifecycle.FadingIn;
            graph.EntityOpacity[i] = 0f;

            if (wander != null)
                wander.EntityTravelBudget[i] = Random.Range(wander.MinLifespan, wander.MaxLifespan);

            ctx.SpriteIndex[i] = Random.Range(0, ctx.SpriteCount);
            _data.HasNightLight[i] = Random.value < 0.5f;
            ctx.IsFrozen[i] = false;
            ctx.PerInstanceScale[i] = 1f;
            ctx.SpawnedCount++;
        }

        ctx.ActiveCount = desired;
    }

    private void SpawnInBounds(CrowdContext ctx, int desired, float topBias, TopologicalRoadGraphData graph)
    {
        if (ctx.BoundsArea == null || !ctx.BoundsArea.IsValid)
            return;

        while (ctx.SpawnedCount < desired)
        {
            int i = ctx.SpawnedCount;
            ctx.Positions[i]     = ctx.BoundsArea.RandomPointInside(topBias);
            ctx.Targets[i]       = ctx.BoundsArea.RandomPointInside(topBias);
            ctx.SpriteIndex[i]   = Random.Range(0, ctx.SpriteCount);
            _data.HasNightLight[i] = Random.value < 0.5f;
            ctx.IsFrozen[i]      = false;
            ctx.PerInstanceScale[i] = 1f;

            if (graph != null)
            {
                graph.EntityLifecycleState[i] = EntityLifecycle.FadingIn;
                graph.EntityOpacity[i] = 0f;
            }

            ctx.SpawnedCount++;
        }

        ctx.ActiveCount = desired;
    }

    private void UpdateLifecycle(CrowdContext ctx, TopologicalRoadGraphData graph, float dt, CrowdSpawnModuleConfig config)
    {
        float fadeInStep = config.FadeInDuration > 0f ? dt / config.FadeInDuration : 1f;
        float fadeOutStep = config.FadeOutDuration > 0f ? dt / config.FadeOutDuration : 1f;

        for (int i = 0; i < ctx.ActiveCount; i++)
        {
            var state = graph.EntityLifecycleState[i];

            if (state == EntityLifecycle.FadingIn)
            {
                float opacity = graph.EntityOpacity[i] + fadeInStep;
                if (opacity >= 1f)
                {
                    opacity = 1f;
                    graph.EntityLifecycleState[i] = EntityLifecycle.Active;
                }
                graph.EntityOpacity[i] = opacity;
            }
            else if (state == EntityLifecycle.FadingOut)
            {
                float opacity = graph.EntityOpacity[i] - fadeOutStep;
                if (opacity <= 0f)
                {
                    opacity = 0f;
                    graph.EntityLifecycleState[i] = EntityLifecycle.Inactive;
                }
                graph.EntityOpacity[i] = opacity;
            }
        }
    }

    private void CompactDeadPawns(CrowdContext ctx, TopologicalRoadGraphData graph, WanderBehaviorData wander)
    {
        int writeIdx = 0;
        for (int readIdx = 0; readIdx < ctx.ActiveCount; readIdx++)
        {
            if (graph.EntityLifecycleState[readIdx] != EntityLifecycle.Inactive)
            {
                if (writeIdx != readIdx)
                    SwapSlot(ctx, graph, wander, writeIdx, readIdx);
                writeIdx++;
            }
        }

        ctx.ActiveCount = writeIdx;
        ctx.SpawnedCount = writeIdx;
    }

    private void SwapSlot(CrowdContext ctx, TopologicalRoadGraphData graph, WanderBehaviorData wander, int dst, int src)
    {
        ctx.Positions[dst]      = ctx.Positions[src];
        ctx.Targets[dst]        = ctx.Targets[src];
        ctx.FacingLeft[dst]     = ctx.FacingLeft[src];
        ctx.SpriteIndex[dst]    = ctx.SpriteIndex[src];
        ctx.PoolIndices[dst]    = ctx.PoolIndices[src];
        ctx.PerInstanceScale[dst] = ctx.PerInstanceScale[src];
        ctx.IsFrozen[dst]       = ctx.IsFrozen[src];

        _data.HasNightLight[dst] = _data.HasNightLight[src];

        graph.EntityEdgeIndex[dst]  = graph.EntityEdgeIndex[src];
        graph.EntityArcDist[dst]    = graph.EntityArcDist[src];
        graph.EntityForward[dst]    = graph.EntityForward[src];
        graph.EntityRngState[dst]   = graph.EntityRngState[src];
        graph.EntityCooldown[dst]   = graph.EntityCooldown[src];
        graph.EntitySpeed[dst]      = graph.EntitySpeed[src];
        graph.EntityOpacity[dst]    = graph.EntityOpacity[src];
        graph.EntityLifecycleState[dst]  = graph.EntityLifecycleState[src];

        if (wander != null)
            wander.EntityTravelBudget[dst] = wander.EntityTravelBudget[src];
    }
}
