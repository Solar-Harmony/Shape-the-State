using System;
using Unity.Collections;
using Unity.Mathematics;
using UnityEngine;
using UnityEngine.Splines;

namespace SolarHarmony.Crowd2D;

public struct PlazaCrossingState
{
    public bool IsActive;
    public Vector2 Start;
    public int TargetNode;
    public float Progress;
}

public class TopologicalRoadGraphData : IDisposable
{
    public SplineContainer SplineContainer;

    public int NodeCount;
    public NativeArray<Vector2> NodePositions;

    public int EdgeCount;
    public NativeArray<int> EdgeNodeA;
    public NativeArray<int> EdgeNodeB;
    public NativeArray<float> EdgeLength;
    public NativeArray<EdgeRole> EdgeRoles;
    public NativeArray<int> EdgeSampleOffset;
    public NativeArray<int> EdgeSampleCount;

    public NativeArray<float3> AllSamples;

    public NativeArray<int> NodeEdgeOffset;
    public NativeArray<int> NodeEdgeCount;
    public NativeArray<int> NodeEdges;

    public NativeArray<int> EntityEdgeIndex;
    public NativeArray<float> EntityArcDist;
    public NativeArray<bool> EntityForward;
    public NativeArray<uint> EntityRngState;
    public NativeArray<float> EntityCooldown;
    public NativeArray<float> EntitySpeed;

    public NativeArray<float> EntityOpacity;
    public NativeArray<EntityLifecycle> EntityLifecycleState;

    public NativeArray<PlazaCrossingState> PlazaCrossing;
    public NativeArray<float> EntityRoadOffset;

    public NativeArray<int> EntityBehavior;
    public float RoadRadius;

    public const int ArcSampleResolution = 256;

    public void Allocate(int maxInstances, int nodeCount, int edgeCount)
    {
        NodeCount = nodeCount;
        EdgeCount = edgeCount;

        NodePositions = new NativeArray<Vector2>(nodeCount, Allocator.Persistent);

        EdgeNodeA = new NativeArray<int>(edgeCount, Allocator.Persistent);
        EdgeNodeB = new NativeArray<int>(edgeCount, Allocator.Persistent);
        EdgeLength = new NativeArray<float>(edgeCount, Allocator.Persistent);
        EdgeRoles = new NativeArray<EdgeRole>(edgeCount, Allocator.Persistent);
        EdgeSampleOffset = new NativeArray<int>(edgeCount, Allocator.Persistent);
        EdgeSampleCount = new NativeArray<int>(edgeCount, Allocator.Persistent);

        AllSamples = new NativeArray<float3>(edgeCount * ArcSampleResolution, Allocator.Persistent);

        NodeEdgeOffset = new NativeArray<int>(nodeCount, Allocator.Persistent);
        NodeEdgeCount = new NativeArray<int>(nodeCount, Allocator.Persistent);

        int maxIncident = edgeCount * 2;
        NodeEdges = new NativeArray<int>(maxIncident, Allocator.Persistent);

        EntityEdgeIndex = new NativeArray<int>(maxInstances, Allocator.Persistent);
        EntityArcDist = new NativeArray<float>(maxInstances, Allocator.Persistent);
        EntityForward = new NativeArray<bool>(maxInstances, Allocator.Persistent);
        EntityRngState = new NativeArray<uint>(maxInstances, Allocator.Persistent);
        EntityCooldown = new NativeArray<float>(maxInstances, Allocator.Persistent);
        EntitySpeed = new NativeArray<float>(maxInstances, Allocator.Persistent);
        EntityOpacity = new NativeArray<float>(maxInstances, Allocator.Persistent);
        EntityLifecycleState = new NativeArray<EntityLifecycle>(maxInstances, Allocator.Persistent);
        PlazaCrossing = new NativeArray<PlazaCrossingState>(maxInstances, Allocator.Persistent);
        EntityRoadOffset = new NativeArray<float>(maxInstances, Allocator.Persistent);

        EntityBehavior = new NativeArray<int>(maxInstances, Allocator.Persistent);
        for (int i = 0; i < maxInstances; i++)
            EntityBehavior[i] = -1;
    }

    public void Dispose()
    {
        if (NodePositions.IsCreated) NodePositions.Dispose();
        if (EdgeNodeA.IsCreated) EdgeNodeA.Dispose();
        if (EdgeNodeB.IsCreated) EdgeNodeB.Dispose();
        if (EdgeLength.IsCreated) EdgeLength.Dispose();
        if (EdgeRoles.IsCreated) EdgeRoles.Dispose();
        if (EdgeSampleOffset.IsCreated) EdgeSampleOffset.Dispose();
        if (EdgeSampleCount.IsCreated) EdgeSampleCount.Dispose();
        if (AllSamples.IsCreated) AllSamples.Dispose();
        if (NodeEdgeOffset.IsCreated) NodeEdgeOffset.Dispose();
        if (NodeEdgeCount.IsCreated) NodeEdgeCount.Dispose();
        if (NodeEdges.IsCreated) NodeEdges.Dispose();
        if (EntityEdgeIndex.IsCreated) EntityEdgeIndex.Dispose();
        if (EntityArcDist.IsCreated) EntityArcDist.Dispose();
        if (EntityForward.IsCreated) EntityForward.Dispose();
        if (EntityRngState.IsCreated) EntityRngState.Dispose();
        if (EntityCooldown.IsCreated) EntityCooldown.Dispose();
        if (EntitySpeed.IsCreated) EntitySpeed.Dispose();
        if (EntityOpacity.IsCreated) EntityOpacity.Dispose();
        if (EntityLifecycleState.IsCreated) EntityLifecycleState.Dispose();
        if (PlazaCrossing.IsCreated) PlazaCrossing.Dispose();
        if (EntityRoadOffset.IsCreated) EntityRoadOffset.Dispose();
        if (EntityBehavior.IsCreated) EntityBehavior.Dispose();
    }

    public Vector2 EvaluatePosition(int edgeIdx, float arcDist)
    {
        float len = EdgeLength[edgeIdx];
        if (len < 1e-6f)
            return (Vector2)AllSamples[EdgeSampleOffset[edgeIdx]].xy;

        float normArc = Mathf.Clamp01(arcDist / len);
        int cnt = EdgeSampleCount[edgeIdx];
        int offset = EdgeSampleOffset[edgeIdx];

        float sampleIdx = normArc * (cnt - 1);
        int lo = Mathf.Clamp((int)sampleIdx, 0, cnt - 1);
        int hi = Mathf.Clamp(lo + 1, 0, cnt - 1);
        float frac = sampleIdx - lo;

        float3 sLo = AllSamples[offset + lo];
        float3 sHi = AllSamples[offset + hi];

        return Vector2.Lerp(
            new Vector2(sLo.x, sLo.y),
            new Vector2(sHi.x, sHi.y),
            frac);
    }
}
