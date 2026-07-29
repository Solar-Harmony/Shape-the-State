using ShapeTheState.Crowd;
using Unity.Collections;
using UnityEngine;

namespace ShapeTheState.Gameplay.World.Crowd;

public class PopulationCrowdData
{
    public NativeArray<Vector2> Positions;
    public NativeArray<Vector2> Targets;
    public NativeArray<float> Speeds;
    public NativeArray<bool> FacingLeft;
    public NativeArray<int> SpriteIndex;
    public NativeArray<bool> HasNightLight;
    public NativeArray<int> PoolIndices;

    public NativeArray<bool> IsFrozen;
    public NativeArray<int> VisibleOrder;

    public NativeArray<int> Order;

    public NativeArray<int> VisibleCount;
    public NativeArray<Vector2> TargetPool;
    public NativeArray<Vector2> Polygon;

    public NativeArray<Vector2> PortalPolygon;
    public int PortalPointCount;

    public NativeArray<int> BucketCounts;
    public NativeArray<int> BucketOffsets;

    public int ActiveCount;
    public int SpawnedCount;

    public const int PoolSize = 4096;
    public const int NumBuckets = 256;
    public const int MaxPortalPoints = 128;

    public bool HasPortal => PortalPolygon.IsCreated && PortalPointCount >= 3;

    public void Allocate(int maxInstances, int polygonPointCount)
    {
        if (Positions.IsCreated)
            return;

        Positions     = new NativeArray<Vector2>(maxInstances, Allocator.Persistent);
        Targets       = new NativeArray<Vector2>(maxInstances, Allocator.Persistent);
        Speeds        = new NativeArray<float>(maxInstances, Allocator.Persistent);
        FacingLeft    = new NativeArray<bool>(maxInstances, Allocator.Persistent);
        SpriteIndex   = new NativeArray<int>(maxInstances, Allocator.Persistent);
        HasNightLight = new NativeArray<bool>(maxInstances, Allocator.Persistent);
        PoolIndices   = new NativeArray<int>(maxInstances, Allocator.Persistent);

        IsFrozen    = new NativeArray<bool>(maxInstances, Allocator.Persistent);
        VisibleOrder = new NativeArray<int>(maxInstances, Allocator.Persistent);

        Order = new NativeArray<int>(maxInstances, Allocator.Persistent);

        VisibleCount  = new NativeArray<int>(1, Allocator.Persistent);
        TargetPool    = new NativeArray<Vector2>(PoolSize, Allocator.Persistent);
        Polygon       = new NativeArray<Vector2>(polygonPointCount, Allocator.Persistent);

        PortalPolygon = new NativeArray<Vector2>(MaxPortalPoints, Allocator.Persistent);

        BucketCounts  = new NativeArray<int>(NumBuckets, Allocator.Persistent);
        BucketOffsets = new NativeArray<int>(NumBuckets, Allocator.Persistent);
    }

    public void GenerateTargetPool(CrowdSplineArea area, float topBias)
    {
        for (int i = 0; i < PoolSize; i++)
            TargetPool[i] = area.RandomPointInside(topBias);
    }

    public void CopyPolygon(CrowdSplineArea area)
    {
        for (int i = 0; i < area.PointCount; i++)
            Polygon[i] = area.GetPoint(i);
    }

    public void SpawnNewInstances(
        CrowdSplineArea area,
        float topBias,
        float minSpeed,
        float maxSpeed,
        int spriteCount,
        int desired)
    {
        while (SpawnedCount < desired)
        {
            int i = SpawnedCount;
            Positions[i]     = area.RandomPointInside(topBias);
            Targets[i]       = area.RandomPointInside(topBias);
            Speeds[i]        = Random.Range(minSpeed, maxSpeed);
            SpriteIndex[i]   = Random.Range(0, spriteCount);
            HasNightLight[i] = Random.value < 0.5f;
            IsFrozen[i]      = false;
            SpawnedCount++;
        }

        ActiveCount = desired;
    }

    public void Dispose()
    {
        if (Positions.IsCreated)      Positions.Dispose();
        if (Targets.IsCreated)        Targets.Dispose();
        if (Speeds.IsCreated)         Speeds.Dispose();
        if (FacingLeft.IsCreated)     FacingLeft.Dispose();
        if (SpriteIndex.IsCreated)    SpriteIndex.Dispose();
        if (HasNightLight.IsCreated)  HasNightLight.Dispose();
        if (PoolIndices.IsCreated)    PoolIndices.Dispose();
        if (IsFrozen.IsCreated)       IsFrozen.Dispose();
        if (VisibleOrder.IsCreated)   VisibleOrder.Dispose();
        if (Order.IsCreated)          Order.Dispose();
        if (VisibleCount.IsCreated)   VisibleCount.Dispose();
        if (TargetPool.IsCreated)     TargetPool.Dispose();
        if (Polygon.IsCreated)        Polygon.Dispose();
        if (PortalPolygon.IsCreated)  PortalPolygon.Dispose();
        if (BucketCounts.IsCreated)   BucketCounts.Dispose();
        if (BucketOffsets.IsCreated)  BucketOffsets.Dispose();
    }
}
