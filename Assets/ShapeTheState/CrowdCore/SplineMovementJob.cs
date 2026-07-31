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

    [ReadOnly] public NativeArray<BehaviorType> EdgeType;
    [ReadOnly] public NativeArray<Vector2> NodePositions;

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

    public NativeArray<PlazaCrossingState> PlazaCrossing;
    [ReadOnly] public NativeArray<float> EntityRoadOffset;

    public int ActiveCount;
    public float DeltaTime;
    public float CooldownDuration;
    public float MinSpeed;
    public float MaxSpeed;

    private const float PlazaCrossingChance = 0.7f;
    private const float PlazaCooldownDuration = 0.5f;

    public void Execute()
    {
        if (EdgeLength.Length == 0 || NodeEdges.Length == 0)
            return;

        bool hasBudget = EntityTravelBudget.IsCreated;
        bool hasPlazaData = PlazaCrossing.IsCreated && EdgeType.IsCreated && NodePositions.IsCreated;

        for (int i = 0; i < ActiveCount; i++)
        {
            var lifecycle = EntityLifecycleState[i];
            if (lifecycle != EntityLifecycle.Active)
                continue;

            if (hasPlazaData && PlazaCrossing[i].IsActive)
            {
                UpdatePlazaCrossing(i, hasBudget);
                continue;
            }

            int edgeIdx = EntityEdgeIndex[i];
            if (edgeIdx < 0 || edgeIdx >= EdgeLength.Length)
            {
                EntityEdgeIndex[i] = 0;
                EntityArcDist[i] = 0f;
                EntityForward[i] = true;
                edgeIdx = 0;
            }

            float speed = GetOrInitSpeed(i);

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
                if (hasPlazaData && EdgeType[edgeIdx] == BehaviorType.Plaza &&
                    TryStartPlazaCrossing(arrivalNode, edgeIdx, i))
                {
                    continue;
                }

                int nextEdge = PickIncidentEdge(arrivalNode, edgeIdx, i);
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

            Vector2 pos = SampleArcPosition(edgeIdx, arcDist, EntityRoadOffset.IsCreated ? EntityRoadOffset[i] : 0f);
            Vector2 prevPos = Positions[i];

            float dx = pos.x - prevPos.x;
            if (dx > 0.0001f)
                FacingLeft[i] = false;
            else if (dx < -0.0001f)
                FacingLeft[i] = true;

            Positions[i] = pos;

            if (hasBudget)
                UpdateTravelBudget(i);
        }
    }

    private void UpdatePlazaCrossing(int i, bool hasBudget)
    {
        var crossing = PlazaCrossing[i];
        if (crossing.TargetNode < 0 || crossing.TargetNode >= NodePositions.Length)
        {
            crossing.IsActive = false;
            PlazaCrossing[i] = crossing;
            return;
        }

        Vector2 targetPos = NodePositions[crossing.TargetNode];
        Vector2 prevPos = Positions[i];

        float totalDist = math.distance(crossing.Start, targetPos);
        float speed = GetOrInitSpeed(i);

        float stepProgress = totalDist > 1e-6f ? (speed * DeltaTime) / totalDist : 1f;
        crossing.Progress += stepProgress;

        if (crossing.Progress >= 1f)
        {
            crossing.IsActive = false;
            crossing.Progress = 0f;
            Positions[i] = targetPos;

            int nextEdge = PickIncidentEdge(crossing.TargetNode, -1, i);
            EntityEdgeIndex[i] = nextEdge >= 0 && nextEdge < EdgeLength.Length ? nextEdge : 0;
            EntityForward[i] = EdgeNodeA[EntityEdgeIndex[i]] == crossing.TargetNode;
            EntityArcDist[i] = EntityForward[i] ? 0f : EdgeLength[EntityEdgeIndex[i]];
            EntityCooldown[i] = PlazaCooldownDuration;
        }
        else
        {
            Positions[i] = EvaluatePlazaPosition(crossing.Start, targetPos, crossing.TargetNode, crossing.Progress);
        }

        float dx = Positions[i].x - prevPos.x;
        if (dx > 0.0001f)
            FacingLeft[i] = false;
        else if (dx < -0.0001f)
            FacingLeft[i] = true;

        PlazaCrossing[i] = crossing;

        if (hasBudget)
            UpdateTravelBudget(i);
    }

    private float GetOrInitSpeed(int i)
    {
        float speed = EntitySpeed[i];
        if (speed <= 0f)
        {
            EntityRngState[i] = XorShift32(EntityRngState[i]);
            speed = MinSpeed + (EntityRngState[i] / (float)uint.MaxValue) * (MaxSpeed - MinSpeed);
            EntitySpeed[i] = speed;
        }
        return speed;
    }

    private bool TryStartPlazaCrossing(int arrivalNode, int excludeEdge, int entityIndex)
    {
        if (arrivalNode < 0 || arrivalNode >= NodeEdgeOffset.Length)
            return false;

        int off = NodeEdgeOffset[arrivalNode];
        int cnt = NodeEdgeCount[arrivalNode];
        if (cnt <= 1)
            return false;

        EntityRngState[entityIndex] = XorShift32(EntityRngState[entityIndex]);
        if ((EntityRngState[entityIndex] / (float)uint.MaxValue) > PlazaCrossingChance)
            return false;

        int candidateCount = 0;
        for (int j = 0; j < cnt; j++)
        {
            int e = NodeEdges[off + j];
            if (e == excludeEdge || EdgeType[e] != BehaviorType.Plaza)
                continue;

            int otherNode = EdgeNodeA[e] == arrivalNode ? EdgeNodeB[e] : EdgeNodeA[e];
            if (otherNode == arrivalNode)
                continue;

            candidateCount++;
        }

        if (candidateCount == 0)
            return false;

        EntityRngState[entityIndex] = XorShift32(EntityRngState[entityIndex]);
        int pick = (int)(EntityRngState[entityIndex] % (uint)candidateCount);
        int seen = 0;
        int targetNode = -1;

        for (int j = 0; j < cnt; j++)
        {
            int e = NodeEdges[off + j];
            if (e < 0 || e >= EdgeType.Length || e == excludeEdge || EdgeType[e] != BehaviorType.Plaza)
                continue;

            int otherNode = EdgeNodeA[e] == arrivalNode ? EdgeNodeB[e] : EdgeNodeA[e];
            if (otherNode == arrivalNode)
                continue;

            if (seen == pick)
            {
                targetNode = otherNode;
                break;
            }
            seen++;
        }

        if (targetNode < 0)
            return false;

        PlazaCrossing[entityIndex] = new PlazaCrossingState
        {
            IsActive = true,
            Start = Positions[entityIndex],
            TargetNode = targetNode,
            Progress = 0f,
        };

        return true;
    }

    private Vector2 EvaluatePlazaPosition(Vector2 start, Vector2 end, int targetNode, float t)
    {
        Vector2 ctrl = ComputePlazaControl(start, end, targetNode);
        float u = 1f - t;
        return u * u * start + 2f * u * t * ctrl + t * t * end;
    }

    private static Vector2 ComputePlazaControl(Vector2 start, Vector2 end, int targetNode)
    {
        uint seed = XorShift32(
            math.asuint(start.x) ^ math.asuint(start.y) ^ (uint)(targetNode * 0x85EBCA6Bu) | 1u);
        float dist = math.distance(start, end);
        Vector2 mid = (start + end) * 0.5f;
        Vector2 dir = end - start;
        if (math.lengthsq(dir) < 1e-6f)
            return mid;

        dir = math.normalize(dir);
        Vector2 perp = new Vector2(-dir.y, dir.x);
        float offset = (seed / (float)uint.MaxValue - 0.5f) * dist * 0.6f;
        return mid + perp * offset;
    }

    private void UpdateTravelBudget(int i)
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

    private Vector2 SampleArcPosition(int edgeIdx, float arcDist, float roadOffset)
    {
        float len = EdgeLength[edgeIdx];
        int cnt = EdgeSampleCount[edgeIdx];
        int offset = EdgeSampleOffset[edgeIdx];

        if (len < 1e-6f)
            return AllSamples[offset].xy;

        float normArc = math.clamp(arcDist / len, 0f, 1f);
        float sampleIdx = normArc * (cnt - 1);
        int lo = (int)sampleIdx;
        lo = math.clamp(lo, 0, cnt - 1);
        int hi = math.min(lo + 1, cnt - 1);
        float frac = sampleIdx - lo;

        float3 sLo = AllSamples[offset + lo];
        float3 sHi = AllSamples[offset + hi];

        Vector2 pos = new Vector2(
            sLo.x + (sHi.x - sLo.x) * frac,
            sLo.y + (sHi.y - sLo.y) * frac);

        if (roadOffset == 0f)
            return pos;

        Vector2 tangent;
        if (lo != hi)
        {
            tangent = new Vector2(sHi.x - sLo.x, sHi.y - sLo.y);
        }
        else if (lo < cnt - 1)
        {
            float3 next = AllSamples[offset + lo + 1];
            tangent = new Vector2(next.x - sLo.x, next.y - sLo.y);
        }
        else if (lo > 0)
        {
            float3 prev = AllSamples[offset + lo - 1];
            tangent = new Vector2(sLo.x - prev.x, sLo.y - prev.y);
        }
        else
        {
            return pos;
        }

        float tLen = math.length(tangent);
        if (tLen < 1e-6f)
            return pos;

        Vector2 perp = new Vector2(-tangent.y, tangent.x) / tLen;
        return pos + perp * roadOffset;
    }

    private int PickIncidentEdge(int nodeIdx, int excludeEdge, int entityIndex)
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

        uint state = EntityRngState[entityIndex];
        state = XorShift32(state);
        EntityRngState[entityIndex] = state;

        int pick = (int)(state % (uint)candidateCount);
        int seen = 0;
        for (int j = 0; j < cnt; j++)
        {
            int e = NodeEdges[off + j];
            if (e < 0 || e >= EdgeType.Length || e == excludeEdge || EdgeType[e] != BehaviorType.Plaza)
                continue;

            if (seen == pick)
                return e;
            seen++;
        }

        return firstCandidate;
    }

    private static uint XorShift32(uint state)
    {
        state ^= state << 13;
        state ^= state >> 17;
        state ^= state << 5;
        return state;
    }
}
