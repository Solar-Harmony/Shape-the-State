using Unity.Burst;
using Unity.Collections;
using Unity.Jobs;
using Unity.Mathematics;
using UnityEngine;

namespace ShapeTheState.Crowd;

[BurstCompile]
public struct SplineMovementJob : IJob
{
    [ReadOnly] public NativeArray<int> EdgeNodeA;
    [ReadOnly] public NativeArray<int> EdgeNodeB;
    [ReadOnly] public NativeArray<float> EdgeLength;
    [ReadOnly] public NativeArray<int> EdgeSampleOffset;
    [ReadOnly] public NativeArray<int> EdgeSampleCount;
    [ReadOnly] public NativeArray<float3> AllSamples;

    [ReadOnly] public NativeArray<int> NodeEdgeOffset;
    [ReadOnly] public NativeArray<int> NodeEdgeCount;
    [ReadOnly] public NativeArray<int> NodeEdges;

    public NativeArray<Vector2> Positions;
    public NativeArray<bool> FacingLeft;

    public NativeArray<int> EntityEdgeIndex;
    public NativeArray<float> EntityArcDist;
    public NativeArray<bool> EntityForward;
    public NativeArray<uint> EntityRngState;
    public NativeArray<float> EntityCooldown;
    public NativeArray<float> EntitySpeed;

    public NativeArray<EntityLifecycle> EntityLifecycleState;
    public NativeArray<float> EntityTravelBudget;

    public int ActiveCount;
    public float DeltaTime;
    public float CooldownDuration;
    public float MinSpeed;
    public float MaxSpeed;

    public void Execute()
    {
        if (EdgeLength.Length == 0 || NodeEdges.Length == 0)
            return;

        bool hasBudget = EntityTravelBudget.IsCreated;

        for (int i = 0; i < ActiveCount; i++)
        {
            var state = EntityLifecycleState[i];
            if (state != EntityLifecycle.Active)
                continue;

            int edgeIdx = EntityEdgeIndex[i];
            if (edgeIdx < 0 || edgeIdx >= EdgeLength.Length)
            {
                EntityEdgeIndex[i] = 0;
                EntityArcDist[i] = 0f;
                EntityForward[i] = true;
                edgeIdx = 0;
            }

            float speed = EntitySpeed[i];
            if (speed <= 0f)
            {
                EntityRngState[i] = XorShift32(EntityRngState[i]);
                speed = MinSpeed + (EntityRngState[i] / (float)uint.MaxValue) * (MaxSpeed - MinSpeed);
                EntitySpeed[i] = speed;
            }

            float stepDist = speed * DeltaTime;
            float arcDist = EntityArcDist[i];
            float edgeLen = EdgeLength[edgeIdx];
            bool forward = EntityForward[i];

            if (forward)
                arcDist += stepDist;
            else
                arcDist -= stepDist;

            bool arrived = false;
            int arrivalNode = -1;

            if (forward && arcDist >= edgeLen)
            {
                arrived = true;
                arrivalNode = EdgeNodeB[edgeIdx];
                arcDist = edgeLen;
            }
            else if (!forward && arcDist <= 0f)
            {
                arrived = true;
                arrivalNode = EdgeNodeA[edgeIdx];
                arcDist = 0f;
            }

            float cooldown = EntityCooldown[i];
            if (cooldown > 0f)
            {
                cooldown -= DeltaTime;
                arrived = false;
            }
            EntityCooldown[i] = cooldown;

            if (arrived)
            {
                int nextEdge = PickIncidentEdge(arrivalNode, edgeIdx);
                EntityEdgeIndex[i] = nextEdge;
                EntityForward[i] = (EdgeNodeA[nextEdge] == arrivalNode);
                EntityArcDist[i] = EntityForward[i] ? 0f : EdgeLength[nextEdge];
                EntityCooldown[i] = CooldownDuration;
                edgeIdx = nextEdge;
                arcDist = EntityArcDist[i];
                forward = EntityForward[i];
            }
            else
            {
                EntityArcDist[i] = arcDist;
            }

            Vector2 pos = SampleArcPosition(edgeIdx, arcDist);
            Vector2 prevPos = Positions[i];

            float dx = pos.x - prevPos.x;
            if (dx > 0.0001f)
                FacingLeft[i] = false;
            else if (dx < -0.0001f)
                FacingLeft[i] = true;

            Positions[i] = pos;

            if (hasBudget)
            {
                float budget = EntityTravelBudget[i] - DeltaTime;
                if (budget <= 0f)
                {
                    EntityLifecycleState[i] = EntityLifecycle.FadingOut;
                    EntityTravelBudget[i] = 0f;
                }
                else
                {
                    EntityTravelBudget[i] = budget;
                }
            }
        }
    }

    private Vector2 SampleArcPosition(int edgeIdx, float arcDist)
    {
        float len = EdgeLength[edgeIdx];
        if (len < 1e-6f)
            return AllSamples[EdgeSampleOffset[edgeIdx]].xy;

        float normArc = math.clamp(arcDist / len, 0f, 1f);
        int cnt = EdgeSampleCount[edgeIdx];
        int offset = EdgeSampleOffset[edgeIdx];

        float sampleIdx = normArc * (cnt - 1);
        int lo = (int)sampleIdx;
        lo = math.clamp(lo, 0, cnt - 1);
        int hi = math.min(lo + 1, cnt - 1);
        float frac = sampleIdx - lo;

        float3 sLo = AllSamples[offset + lo];
        float3 sHi = AllSamples[offset + hi];

        return new Vector2(
            sLo.x + (sHi.x - sLo.x) * frac,
            sLo.y + (sHi.y - sLo.y) * frac);
    }

    private int PickIncidentEdge(int nodeIdx, int excludeEdge)
    {
        int off = NodeEdgeOffset[nodeIdx];
        int cnt = NodeEdgeCount[nodeIdx];

        if (cnt <= 0)
            return excludeEdge;

        int firstCandidate = -1;
        int candidateCount = 0;

        for (int j = 0; j < cnt; j++)
        {
            int e = NodeEdges[off + j];
            if (e != excludeEdge)
            {
                if (firstCandidate < 0)
                    firstCandidate = e;
                candidateCount++;
            }
        }

        if (candidateCount == 0)
            return NodeEdges[off];

        if (candidateCount == 1)
            return firstCandidate;

        uint seed = (uint)(nodeIdx * 0x9E3779B9u + (uint)0x85EBCA6Bu + 1u);
        seed = XorShift32(seed);
        int pick = (int)(seed % (uint)cnt);
        int selected = NodeEdges[off + pick];
        if (selected == excludeEdge)
            return firstCandidate;
        return selected;
    }

    private static uint XorShift32(uint state)
    {
        state ^= state << 13;
        state ^= state >> 17;
        state ^= state << 5;
        return state;
    }
}
