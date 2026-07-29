using Unity.Collections;
using UnityEngine;

namespace ShapeTheState.Crowd;

public class CrowdContext
{
    public NativeArray<Vector2> Positions;
    public NativeArray<Vector2> Targets;
    public NativeArray<float> Speeds;
    public NativeArray<bool> FacingLeft;
    public NativeArray<int> SpriteIndex;
    public NativeArray<bool> HasNightLight;
    public NativeArray<int> PoolIndices;
    public NativeArray<float> PerInstanceScale;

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

    public CrowdSplineArea BoundsArea;
    public Rect AreaBounds;
    public Camera Camera;
    public Material RuntimeMaterial;
    public Mesh Mesh;
    public MeshFilter MeshFilter;
    public MeshRenderer MeshRenderer;
    public int SortingLayerID;
    public int OrderInLayer;
    public int MaxInstances;

    public Vector2[] SpriteUvMin;
    public Vector2[] SpriteUvMax;
    public float[] SpriteAspects;
    public int SpriteCount;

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
        PerInstanceScale = new NativeArray<float>(maxInstances, Allocator.Persistent);

        IsFrozen     = new NativeArray<bool>(maxInstances, Allocator.Persistent);
        VisibleOrder = new NativeArray<int>(maxInstances, Allocator.Persistent);

        Order = new NativeArray<int>(maxInstances, Allocator.Persistent);

        VisibleCount = new NativeArray<int>(1, Allocator.Persistent);
        TargetPool   = new NativeArray<Vector2>(PoolSize, Allocator.Persistent);
        Polygon      = new NativeArray<Vector2>(polygonPointCount, Allocator.Persistent);

        PortalPolygon = new NativeArray<Vector2>(MaxPortalPoints, Allocator.Persistent);

        BucketCounts  = new NativeArray<int>(NumBuckets, Allocator.Persistent);
        BucketOffsets = new NativeArray<int>(NumBuckets, Allocator.Persistent);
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
        if (PerInstanceScale.IsCreated) PerInstanceScale.Dispose();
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

    public void GenerateTargetPool(float topBias)
    {
        if (BoundsArea == null)
            return;

        for (int i = 0; i < PoolSize; i++)
            TargetPool[i] = BoundsArea.RandomPointInside(topBias);
    }

    public void CopyPolygon()
    {
        if (BoundsArea == null)
            return;

        for (int i = 0; i < BoundsArea.PointCount; i++)
            Polygon[i] = BoundsArea.GetPoint(i);
    }
}
