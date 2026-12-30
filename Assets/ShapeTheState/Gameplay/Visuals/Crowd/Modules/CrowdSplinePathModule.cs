using System;
using System.Collections.Generic;
using SolarHarmony.Crowd2D;
using Unity.Jobs;
using UnityEngine;
using UnityEngine.Scripting.APIUpdating;
using UnityEngine.Splines;

namespace ShapeTheState.Gameplay;

[Serializable]
[MovedFrom(false, "ShapeTheState.Gameplay.World.Crowd")]
public class CrowdSplinePathModuleConfig : CrowdModule
{
    public SplineContainer NetworkSplines;
    public List<BehaviorEntry> Behaviors = new();
    [Min(0f)] public float RoadRadius = 0f;
    [Min(0.01f)] public float MinSpeed = 0.1f;
    [Min(0.01f)] public float MaxSpeed = 0.2f;
    [Range(0f, 1f)] public float PlazaCrossChance = 0.7f;
    [Min(0f)] public float PlazaCooldown = 0.5f;
    [Min(0f)] public float JunctionCooldown = 0.15f;

    public override string DisplayName => "Spline Path";

    public override Type[] DependsOn => new[] { typeof(CrowdSpawnModuleConfig) };

    public override Type[] InterchangeableWith => new[] { typeof(CrowdSimulationModuleConfig) };
}

public class CrowdSplinePathModule : CrowdModuleService<CrowdSplinePathModuleConfig>
{
    private readonly List<ICrowdBehaviorService> _behaviorServices;

    private CrowdContext _ctx;
    private TopologicalRoadGraphData _graphData;
    private CrowdSplinePathModuleConfig _config;
    private List<ICrowdBehaviorService> _activeBehaviors;
    private float[] _behaviorWeights;
    private int _maxInstances;

    public CrowdSplinePathModule(IEnumerable<ICrowdBehaviorService> behaviorServices)
    {
        _behaviorServices = new List<ICrowdBehaviorService>(behaviorServices);
    }

    public int BehaviorCount => _behaviorWeights?.Length ?? 0;

    public float GetBehaviorRatio(int behaviorIndex)
    {
        if (_behaviorWeights == null || behaviorIndex < 0 || behaviorIndex >= _behaviorWeights.Length)
            return 0f;
        return _behaviorWeights[behaviorIndex];
    }

    public int GetPawnCountWithBehavior(int behaviorIndex)
    {
        if (_graphData == null || !_graphData.EntityBehavior.IsCreated || _ctx == null)
            return 0;

        int count = 0;
        for (int i = 0; i < _ctx.ActiveCount; i++)
        {
            if (_graphData.EntityBehavior[i] == behaviorIndex)
                count++;
        }
        return count;
    }

    public void SetBehaviorRatio(int behaviorIndex, float ratio)
    {
        if (_behaviorWeights == null || behaviorIndex < 0 || behaviorIndex >= _behaviorWeights.Length)
            return;

        ratio = Mathf.Clamp01(ratio);
        _behaviorWeights[behaviorIndex] = ratio;

        float remaining = 1f - ratio;
        float otherSum = 0f;
        for (int i = 0; i < _behaviorWeights.Length; i++)
        {
            if (i != behaviorIndex)
                otherSum += _behaviorWeights[i];
        }

        if (otherSum > 0f)
        {
            float scale = remaining / otherSum;
            for (int i = 0; i < _behaviorWeights.Length; i++)
            {
                if (i != behaviorIndex)
                    _behaviorWeights[i] *= scale;
            }
        }
        else if (remaining > 0f && _behaviorWeights.Length > 1)
        {
            float even = remaining / (_behaviorWeights.Length - 1);
            for (int i = 0; i < _behaviorWeights.Length; i++)
            {
                if (i != behaviorIndex)
                    _behaviorWeights[i] = even;
            }
        }

        if (ratio >= 1f)
        {
            for (int i = 0; i < _behaviorWeights.Length; i++)
                _behaviorWeights[i] = (i == behaviorIndex) ? 1f : 0f;
        }

        ReassignBehaviors();
    }

    public void ReassignBehaviors()
    {
        if (_graphData == null || !_graphData.EntityBehavior.IsCreated || _behaviorWeights == null)
            return;

        for (int i = 0; i < _maxInstances; i++)
        {
            _graphData.EntityBehavior[i] = -1;
            _graphData.EntitySpeed[i] = 0f;
        }
    }

    protected override void OnInitialize(CrowdContext ctx, CrowdSplinePathModuleConfig config)
    {
        _ctx = ctx;
        _maxInstances = ctx.MaxInstances;
        _config = config;

        BuildNetwork(ctx, config);

        int count = config.Behaviors.Count;
        _behaviorWeights = new float[count];
        _activeBehaviors = new List<ICrowdBehaviorService>(count);

        var servicesByType = new Dictionary<Type, ICrowdBehaviorService>();
        foreach (var svc in _behaviorServices)
            servicesByType[svc.BehaviorConfigType] = svc;

        for (int i = 0; i < count; i++)
        {
            var entry = config.Behaviors[i];
            _activeBehaviors.Add(null);

            if (entry.Behavior == null)
            {
                _behaviorWeights[i] = 0f;
                continue;
            }

            if (servicesByType.TryGetValue(entry.Behavior.GetType(), out var svc))
            {
                svc.BehaviorIndex = i;
                svc.OnInitialize(ctx, entry.Behavior);
                _activeBehaviors[i] = svc;
                _behaviorWeights[i] = entry.Ratio;
            }
            else
            {
                Debug.LogWarning(
                    $"[CrowdSplinePathModule] No ICrowdBehaviorService registered for " +
                    $"'{entry.Behavior.GetType().Name}'. Its ratio is ignored until a service exists.");
                _behaviorWeights[i] = 0f;
            }
        }
    }

    protected override void OnUpdate(CrowdContext ctx, float deltaTime, CrowdSplinePathModuleConfig config)
    {
        if (_graphData == null)
            return;

        AssignBehaviors(ctx);

        new SplineMovementJob
        {
            EdgeNodeA = _graphData.EdgeNodeA,
            EdgeNodeB = _graphData.EdgeNodeB,
            EdgeLength = _graphData.EdgeLength,
            EdgeSampleOffset = _graphData.EdgeSampleOffset,
            EdgeSampleCount = _graphData.EdgeSampleCount,
            AllSamples = _graphData.AllSamples,
            NodeEdgeOffset = _graphData.NodeEdgeOffset,
            NodeEdgeCount = _graphData.NodeEdgeCount,
            NodeEdges = _graphData.NodeEdges,
            EdgeRoles = _graphData.EdgeRoles,
            NodePositions = _graphData.NodePositions,
            Positions = ctx.Positions,
            FacingLeft = ctx.FacingLeft,
            EntityEdgeIndex = _graphData.EntityEdgeIndex,
            EntityArcDist = _graphData.EntityArcDist,
            EntityForward = _graphData.EntityForward,
            EntityRngState = _graphData.EntityRngState,
            EntityCooldown = _graphData.EntityCooldown,
            EntitySpeed = _graphData.EntitySpeed,
            EntityLifecycleState = _graphData.EntityLifecycleState,
            PlazaCrossing = _graphData.PlazaCrossing,
            EntityRoadOffset = _graphData.EntityRoadOffset,
            ActiveCount = ctx.ActiveCount,
            DeltaTime = deltaTime,
            CooldownDuration = config.JunctionCooldown,
            PlazaCrossingChance = config.PlazaCrossChance,
            PlazaCooldownDuration = config.PlazaCooldown,
            MinSpeed = config.MinSpeed,
            MaxSpeed = config.MaxSpeed,
        }.Schedule().Complete();

        for (int i = 0; i < _activeBehaviors.Count; i++)
        {
            var svc = _activeBehaviors[i];
            if (svc == null)
                continue;

            svc.OnUpdateStep(ctx, _config.Behaviors[i].Behavior, deltaTime, _graphData.EntityBehavior);
        }
    }

    private void AssignBehaviors(CrowdContext ctx)
    {
        if (_graphData == null || !_graphData.EntityBehavior.IsCreated || _behaviorWeights == null)
            return;

        float total = 0f;
        for (int i = 0; i < _behaviorWeights.Length; i++)
            total += _behaviorWeights[i];

        if (total <= 0f)
            return;

        for (int i = 0; i < ctx.ActiveCount; i++)
        {
            if (_graphData.EntityBehavior[i] != -1)
                continue;

            if (_graphData.EntityLifecycleState[i] == EntityLifecycle.Inactive)
                continue;

            float roll = UnityEngine.Random.value * total;
            float acc = 0f;
            int chosen = _behaviorWeights.Length - 1;
            for (int b = 0; b < _behaviorWeights.Length; b++)
            {
                acc += _behaviorWeights[b];
                if (roll <= acc)
                {
                    chosen = b;
                    break;
                }
            }

            _graphData.EntityBehavior[i] = chosen;

            if (chosen >= 0 && chosen < _activeBehaviors.Count && _activeBehaviors[chosen] != null)
                _activeBehaviors[chosen].OnSpawnEntity(ctx, _config.Behaviors[chosen].Behavior, i);
        }
    }

    protected override void OnDispose(CrowdContext ctx, CrowdSplinePathModuleConfig config)
    {
        if (_activeBehaviors != null)
        {
            foreach (var svc in _activeBehaviors)
                svc?.OnDispose(ctx);
            _activeBehaviors = null;
        }

        ctx.Unregister<TopologicalRoadGraphData>();
        _graphData?.Dispose();
        _graphData = null;
        _config = null;
        _ctx = null;
    }

    private void BuildNetwork(CrowdContext ctx, CrowdSplinePathModuleConfig config)
    {
        var graph = new TopologicalRoadGraph(config.NetworkSplines);

        _graphData = new TopologicalRoadGraphData();
        _graphData.Allocate(_maxInstances, graph.NodeCount, graph.EdgeCount);
        _graphData.RoadRadius = config.RoadRadius;
        graph.WriteToData(_graphData);
        ctx.Register(_graphData);
    }
}
