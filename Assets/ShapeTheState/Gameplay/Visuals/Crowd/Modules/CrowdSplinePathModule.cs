using System;
using System.Collections.Generic;
using ShapeTheState.Crowd;
using Unity.Jobs;
using UnityEngine;
using UnityEngine.Splines;

namespace ShapeTheState.Gameplay.World.Crowd;

[Serializable]
public class CrowdSplinePathModuleConfig : CrowdModule
{
    public SplineContainer NetworkSplines;
    public List<BehaviorEntry> Behaviors = new();

    public override string DisplayName => "Spline Path";

    public override Type[] DependsOn => new[] { typeof(CrowdSpawnModuleConfig) };

    public override Type[] InterchangeableWith => new[] { typeof(CrowdSimulationModuleConfig) };
}

public class CrowdSplinePathModule : CrowdModuleService<CrowdSplinePathModuleConfig>
{
    private TopologicalRoadGraphData _graphData;
    private WanderBehaviorData _wanderData;
    private float[] _behaviorWeights;
    private int _maxInstances;
    private bool _debugLoggedUpdate;

    public int BehaviorCount => _behaviorWeights?.Length ?? 0;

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

    public float GetBehaviorRatio(int behaviorIndex)
    {
        if (_behaviorWeights == null || behaviorIndex < 0 || behaviorIndex >= _behaviorWeights.Length)
            return 0f;
        return _behaviorWeights[behaviorIndex];
    }

    public void ReassignBehaviors()
    {
        if (_graphData == null || _behaviorWeights == null || _behaviorWeights.Length == 0)
            return;

        float total = 0f;
        for (int i = 0; i < _behaviorWeights.Length; i++)
            total += _behaviorWeights[i];

        if (total <= 0f)
        {
            _behaviorWeights[0] = 1f;
            total = 1f;
        }

        for (int i = 0; i < _maxInstances; i++)
            _graphData.EntitySpeed[i] = 0f;
    }

    public int GetPawnCountWithBehavior(int behaviorIndex)
    {
        return _graphData != null ? _maxInstances : 0;
    }

    protected override void OnInitialize(CrowdContext ctx, CrowdSplinePathModuleConfig config)
    {
        _maxInstances = ctx.MaxInstances;

        BuildNetwork(ctx, config);

        int count = config.Behaviors.Count;
        _behaviorWeights = new float[count];

        for (int i = 0; i < count; i++)
        {
            var entry = config.Behaviors[i];
            _behaviorWeights[i] = entry.Ratio;

            if (entry.Behavior is WanderBehavior w)
            {
                _wanderData = new WanderBehaviorData();
                _wanderData.Allocate(_maxInstances);
                _wanderData.MinLifespan = w.MinLifespan;
                _wanderData.MaxLifespan = w.MaxLifespan;
                _wanderData.VisibleFraction = entry.Ratio;
                ctx.Register(_wanderData);
            }
        }

        Debug.Log($"[CrowdSplinePathModule] Initialized — Nodes={_graphData?.NodeCount ?? 0}, " +
            $"Edges={_graphData?.EdgeCount ?? 0}, " +
            $"Behaviors={count}, MaxInstances={_maxInstances}, " +
            $"NetworkSplines={(config.NetworkSplines != null ? config.NetworkSplines.name : "NULL")}");
    }

    protected override void OnUpdate(CrowdContext ctx, float deltaTime, CrowdSplinePathModuleConfig config)
    {
        if (_graphData == null)
        {
            if (!_debugLoggedUpdate)
            {
                _debugLoggedUpdate = true;
                Debug.LogWarning("[CrowdSplinePathModule] Skipping OnUpdate — _graphData is null.");
            }
            return;
        }

        if (ctx.ActiveCount > 0 && !_debugLoggedUpdate)
        {
            _debugLoggedUpdate = true;
            Debug.Log($"[CrowdSplinePathModule] First update — Active={ctx.ActiveCount}, " +
                $"pawn[0] pos=({ctx.Positions[0].x:F2},{ctx.Positions[0].y:F2}), " +
                $"edge={_graphData.EntityEdgeIndex[0]}");
        }

        float minSpeed = 0.1f;
        float maxSpeed = 0.2f;

        foreach (var entry in config.Behaviors)
        {
            if (entry.Behavior is WanderBehavior w)
            {
                minSpeed = w.MinSpeed;
                maxSpeed = w.MaxSpeed;
                break;
            }
        }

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
            Positions = ctx.Positions,
            FacingLeft = ctx.FacingLeft,
            EntityEdgeIndex = _graphData.EntityEdgeIndex,
            EntityArcDist = _graphData.EntityArcDist,
            EntityForward = _graphData.EntityForward,
            EntityRngState = _graphData.EntityRngState,
            EntityCooldown = _graphData.EntityCooldown,
            EntitySpeed = _graphData.EntitySpeed,
            EntityLifecycleState = _graphData.EntityLifecycleState,
            EntityTravelBudget = _wanderData?.EntityTravelBudget ?? default,
            ActiveCount = ctx.ActiveCount,
            DeltaTime = deltaTime,
            CooldownDuration = 0.15f,
            MinSpeed = minSpeed,
            MaxSpeed = maxSpeed,
        }.Schedule().Complete();
    }

    protected override void OnDispose(CrowdContext ctx, CrowdSplinePathModuleConfig config)
    {
        if (_wanderData != null)
        {
            ctx.Unregister<WanderBehaviorData>();
            _wanderData.Dispose();
            _wanderData = null;
        }

        ctx.Unregister<TopologicalRoadGraphData>();
        _graphData?.Dispose();
        _graphData = null;
    }

    private void BuildNetwork(CrowdContext ctx, CrowdSplinePathModuleConfig config)
    {
        var graph = new TopologicalRoadGraph(config.NetworkSplines);

        _graphData = new TopologicalRoadGraphData();
        _graphData.Allocate(_maxInstances, graph.NodeCount, graph.EdgeCount);
        graph.WriteToData(_graphData);
        ctx.Register(_graphData);
    }
}
