using Unity.Burst;
using Unity.Collections;
using Unity.Jobs;
using Unity.Mathematics;
using UnityEngine;

namespace SolarHarmony.Crowd2D;

[BurstCompile]
public struct BucketSortJob : IJob
{
    [ReadOnly] public NativeArray<Vector2> Positions;
    [ReadOnly] public NativeArray<int> SourceIndices;
    public int SourceCount;
    public NativeArray<int> Order;
    public float YMin;
    public float YSpan;
    public int NumBuckets;
    public NativeArray<int> BucketCounts;
    public NativeArray<int> BucketOffsets;

    public void Execute()
    {
        for (int b = 0; b < NumBuckets; b++)
            BucketCounts[b] = 0;

        float invSpan = 1f / math.max(YSpan, 0.0001f);

        for (int j = 0; j < SourceCount; j++)
        {
            int i = SourceIndices[j];
            float yNorm = (Positions[i].y - YMin) * invSpan;
            int bucket = (int)(yNorm * NumBuckets);
            bucket = math.clamp(bucket, 0, NumBuckets - 1);
            BucketCounts[bucket]++;
        }

        int cumulative = 0;
        for (int b = NumBuckets - 1; b >= 0; b--)
        {
            BucketOffsets[b] = cumulative;
            cumulative += BucketCounts[b];
        }

        for (int j = 0; j < SourceCount; j++)
        {
            int i = SourceIndices[j];
            float yNorm = (Positions[i].y - YMin) * invSpan;
            int bucket = (int)(yNorm * NumBuckets);
            bucket = math.clamp(bucket, 0, NumBuckets - 1);
            int offset = BucketOffsets[bucket];
            Order[offset] = i;
            BucketOffsets[bucket] = offset + 1;
        }
    }
}

[BurstCompile]
public struct PortalVisibilityJob : IJob
{
    [ReadOnly] public NativeArray<Vector2> Positions;
    public NativeArray<bool> IsFrozen;
    public NativeArray<int> VisibleOrder;
    public NativeArray<int> VisibleCount;
    [ReadOnly] public NativeArray<Vector2> PortalPolygon;
    public int PortalPointCount;
    public int ActiveCount;

    public void Execute()
    {
        if (PortalPointCount < 3)
        {
            for (int i = 0; i < ActiveCount; i++)
            {
                IsFrozen[i] = false;
                VisibleOrder[i] = i;
            }
            VisibleCount[0] = ActiveCount;
            return;
        }

        int count = 0;
        for (int i = 0; i < ActiveCount; i++)
        {
            bool inside = IsInsidePortal(Positions[i], PortalPolygon, PortalPointCount);
            IsFrozen[i] = !inside;
            if (inside)
            {
                VisibleOrder[count] = i;
                count++;
            }
        }
        VisibleCount[0] = count;
    }

    static bool IsInsidePortal(Vector2 point, NativeArray<Vector2> polygon, int count)
    {
        bool inside = false;
        for (int i = 0, j = count - 1; i < count; j = i++)
        {
            Vector2 a = polygon[i];
            Vector2 b = polygon[j];

            bool crosses = (a.y > point.y) != (b.y > point.y);
            if (crosses)
            {
                float xCross = (b.x - a.x) * (point.y - a.y) / (b.y - a.y) + a.x;
                if (point.x < xCross)
                    inside = !inside;
            }
        }
        return inside;
    }
}