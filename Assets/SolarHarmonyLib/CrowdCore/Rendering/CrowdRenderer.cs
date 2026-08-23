using System;
using System.Collections.Generic;
using System.Linq;
using SolarHarmony.Crowd2D;
using Unity.Jobs;
using UnityEngine;
using UnityEngine.Splines;
using Zenject;

namespace SolarHarmony.Crowd2D;

[RequireComponent(typeof(MeshFilter), typeof(MeshRenderer))]
public class ModularCrowdRenderer : MonoBehaviour
{
    [SerializeField] private SplineContainer _boundsSpline;
    [SerializeField, Min(8)] private int _splineSampleCount = 64;
    
    [SerializeField] private Sprite[] _sprites;
    [SerializeField] private bool _spritesFaceRight = true;
    [SerializeField] private Material _material;
    [SerializeField, SortingLayerID] private int _sortingLayerID;
    [SerializeField] private int _orderInLayer;

    [SerializeField, Min(1)] private int _maxInstances = 10000;

    [Header("Modules")]
    [SerializeReference]
    private List<CrowdModule> _modules = [];

    [Inject] private IEnumerable<ICrowdModuleService> _services;
    [Inject] private Camera _camera;
    [Inject] private IDepthScaleService _depthScaleService;

    private CrowdSplineArea _area;
    private QuadBuilder _quadBuilder;
    private Mesh _mesh;
    private MeshFilter _meshFilter;
    private MeshRenderer _meshRenderer;
    private readonly Plane[] _frustumPlanes = new Plane[6];
    private Dictionary<CrowdModule, ICrowdModuleService> _serviceMap;
    private List<CrowdModule> _sortedModules;
    private readonly HashSet<CrowdModule> _initializedModules = new();
    private readonly Dictionary<CrowdModule, bool> _activeModules = new();
    private int _lastModuleHash;
    private Bounds _crowdBounds;

    public CrowdContext Context { get; private set; }

    public IReadOnlyList<CrowdModule> Modules => _modules;

    public bool HasModule(CrowdModule m) => _modules.Contains(m);

    private void Awake()
    {
        _area = new CrowdSplineArea(_boundsSpline, _splineSampleCount);
        _meshFilter = GetComponent<MeshFilter>();
        _meshRenderer = GetComponent<MeshRenderer>();
        RebuildContextAndMesh();
        InitializeAndStartModules();
        _depthScaleService?.UpdateBounds(Context.AreaBounds);
    }

    private void RebuildContextAndMesh()
    {
        Context = new CrowdContext
        {
            BoundsArea     = _area,
            AreaBounds     = _area.Bounds,
            Camera         = _camera,
            MaxInstances   = _maxInstances,
            SortingLayerID = _sortingLayerID,
            OrderInLayer   = _orderInLayer,
        };

        Context.Allocate(_maxInstances, _area.PointCount);
        Context.CopyPolygon();

        _mesh = CrowdMeshUtility.CreateMesh("ModularCrowd");
        _mesh.bounds = CrowdMeshUtility.AreaBounds(_area.Bounds);
        _crowdBounds = _mesh.bounds;

        Context.Mesh = _mesh;
        Context.MeshFilter = _meshFilter;
        Context.MeshRenderer = _meshRenderer;

        Context.RuntimeMaterial = CrowdMeshUtility.CreateRuntimeMaterial(_material);
        if (Context.RuntimeMaterial != null && _sprites != null && _sprites.Length > 0)
        {
            CrowdMeshUtility.ApplySpriteTextures(
                Context.RuntimeMaterial, _sprites,
                out var uvMin, out var uvMax, out var aspects, out var spriteCount);

            Context.SpriteUvMin   = uvMin;
            Context.SpriteUvMax   = uvMax;
            Context.SpriteAspects = aspects;
            Context.SpriteCount   = spriteCount;
        }
        else
        {
            Context.SpriteUvMin   = [Vector2.zero];
            Context.SpriteUvMax   = [Vector2.one];
            Context.SpriteAspects = [1f];
            Context.SpriteCount   = 1;
        }

        CrowdMeshUtility.SetupRenderer(
            _meshFilter, _meshRenderer, _mesh, Context.RuntimeMaterial,
            _sortingLayerID, _orderInLayer);

        _quadBuilder = new QuadBuilder(_maxInstances * 3);
    }

    private void InitializeAndStartModules()
    {
        BuildServiceMap();
        ResolveInterchangeables();
        SortModulesTopologically();
        ComputeActiveModules();
        InitializeModules();
        _lastModuleHash = ComputeModuleHash();
    }

    private void ResolveInterchangeables()
    {
        var visited = new HashSet<CrowdModule>();

        for (int i = 0; i < _modules.Count; i++)
        {
            var ma = _modules[i];
            if (!ma.Enabled || visited.Contains(ma))
                continue;

            var group = new List<CrowdModule> { ma };
            visited.Add(ma);

            for (int j = 0; j < _modules.Count; j++)
            {
                var mb = _modules[j];
                if (i == j || !mb.Enabled || visited.Contains(mb))
                    continue;

                if (ma.InterchangeableWith.Contains(mb.GetType()) ||
                    mb.InterchangeableWith.Contains(ma.GetType()))
                {
                    group.Add(mb);
                    visited.Add(mb);
                }
            }

            if (group.Count <= 1)
                continue;

            group.Sort((a, b) => b.DependsOn.Length.CompareTo(a.DependsOn.Length));
            var keeper = group[0];

            for (int k = 1; k < group.Count; k++)
            {
                group[k].Enabled = false;
                Debug.LogWarning(
                    $"[ModularCrowdRenderer] Auto-disabled '{group[k].DisplayName}' module " +
                    $"because '{keeper.DisplayName}' is interchangeable with it " +
                    $"and only one interchangeable module can be active.");
            }
        }
    }

    private void BuildServiceMap()
    {
        _serviceMap = new Dictionary<CrowdModule, ICrowdModuleService>();
        var servicesByType = _services.ToDictionary(s => s.ModuleType);

        foreach (var m in _modules)
        {
            if (servicesByType.TryGetValue(m.GetType(), out var svc))
                _serviceMap[m] = svc;
        }
    }

    private void SortModulesTopologically()
    {
        var seen = new HashSet<Type>();
        foreach (var m in _modules)
        {
            if (!seen.Add(m.GetType()))
                throw new InvalidOperationException(
                    $"Duplicate module type '{m.GetType().Name}' in ModularCrowdRenderer. " +
                    "Each module type can only be added once.");
        }

        var inDegree = new Dictionary<CrowdModule, int>();
        var dependents = new Dictionary<CrowdModule, List<CrowdModule>>();

        foreach (var m in _modules)
        {
            inDegree[m] = 0;
            dependents[m] = new List<CrowdModule>();
        }

        foreach (var m in _modules)
        {
            foreach (var depType in m.DependsOn)
            {
                var dep = _modules.FirstOrDefault(d => d.GetType() == depType && d.Enabled);

                if (dep == null)
                {
                    dep = _modules.FirstOrDefault(d =>
                        d.Enabled && d.InterchangeableWith.Contains(depType));
                }

                if (dep != null)
                {
                    inDegree[m]++;
                    dependents[dep].Add(m);
                }
            }
        }

        _sortedModules = new List<CrowdModule>();
        var remaining = new HashSet<CrowdModule>(_modules);

        while (remaining.Count > 0)
        {
            CrowdModule next = null;
            foreach (var m in _modules)
            {
                if (remaining.Contains(m) && inDegree[m] == 0)
                {
                    next = m;
                    break;
                }
            }

            if (next == null)
                throw new InvalidOperationException(
                    "Circular dependency detected in ModularCrowdRenderer modules.");

            _sortedModules.Add(next);
            remaining.Remove(next);

            foreach (var dependent in dependents[next])
                inDegree[dependent]--;
        }
    }

    private void ComputeActiveModules()
    {
        var dead = new HashSet<CrowdModule>();
        foreach (var m in _modules)
        {
            if (!m.Enabled)
                dead.Add(m);
        }

        bool changed = true;
        while (changed)
        {
            changed = false;

            foreach (var m in _modules)
            {
                if (dead.Contains(m))
                    continue;

                foreach (var depType in m.DependsOn)
                {
                    if (FindLiveProvider(depType, dead) == null)
                    {
                        dead.Add(m);
                        changed = true;
                        break;
                    }
                }
            }
        }

        _activeModules.Clear();
        foreach (var m in _modules)
            _activeModules[m] = !dead.Contains(m);
    }

    private CrowdModule FindLiveProvider(Type depType, HashSet<CrowdModule> dead)
    {
        foreach (var p in _modules)
        {
            if (!p.Enabled || dead.Contains(p))
                continue;

            if (p.GetType() == depType || p.InterchangeableWith.Contains(depType))
                return p;
        }

        return null;
    }

    private void InitializeModules()
    {
        _initializedModules.Clear();

        foreach (var m in _sortedModules)
        {
            if (!_activeModules[m])
                continue;

            if (_serviceMap.TryGetValue(m, out var svc))
                svc.OnInitialize(Context, m);

            _initializedModules.Add(m);
        }

        foreach (var m in _sortedModules)
        {
            if (!_activeModules[m])
                continue;

            if (_serviceMap.TryGetValue(m, out var svc))
                svc.OnValidate(Context, m);
        }
    }

    private void DisposeModules()
    {
        if (_sortedModules == null)
            return;

        foreach (var m in _initializedModules)
        {
            if (_serviceMap.TryGetValue(m, out var svc))
                svc.OnDispose(Context, m);
        }

        _initializedModules.Clear();
    }

    private int ComputeModuleHash()
    {
        int hash = 17;
        foreach (var m in _modules)
        {
            hash = hash * 31 + m.GetType().GetHashCode();
            hash = hash * 31 + (m.Enabled ? 1 : 0);
        }
        return hash;
    }

    private void OnDestroy()
    {
        DisposeModules();

        Context?.Dispose();

        if (Context?.RuntimeMaterial != null)
            Destroy(Context.RuntimeMaterial);
        if (_mesh != null)
            Destroy(_mesh);
    }

    private void OnValidate()
    {
        if (_meshRenderer == null)
            return;

        _meshRenderer.sortingLayerID = _sortingLayerID;
        _meshRenderer.sortingOrder = _orderInLayer;

        if (Context != null)
        {
            foreach (var m in _sortedModules ?? _modules)
            {
                if (!_activeModules.TryGetValue(m, out bool active) || !active)
                    continue;

                if (_serviceMap != null && _serviceMap.TryGetValue(m, out var svc))
                    svc.OnValidate(Context, m);
            }
        }
    }

    private void Update()
    {
        if (Context.RuntimeMaterial == null)
        {
            Debug.LogWarning("[ModularCrowdRenderer] Skipping Update — no runtime material.");
            return;
        }

        bool hasSplineNetwork = Context.TryGet<TopologicalRoadGraphData>(out var netData);

        if (!hasSplineNetwork && !_area.IsValid)
        {
            Debug.LogWarning("[ModularCrowdRenderer] Skipping Update — bounds area is invalid. Check _boundsSpline assignment.");
            return;
        }

        if (!IsCrowdVisible())
        {
            return;
        }

        if (hasSplineNetwork)
        {
            var roadBounds = ComputeBoundsFromNodes(netData);
            Context.AreaBounds = Rect.MinMaxRect(
                Mathf.Min(Context.AreaBounds.xMin, roadBounds.xMin),
                Mathf.Min(Context.AreaBounds.yMin, roadBounds.yMin),
                Mathf.Max(Context.AreaBounds.xMax, roadBounds.xMax),
                Mathf.Max(Context.AreaBounds.yMax, roadBounds.yMax));
            _crowdBounds = CrowdMeshUtility.AreaBounds(Context.AreaBounds);
        }

        _depthScaleService?.UpdateBounds(Context.AreaBounds);

        if (TryDetectModuleChange())
            return;

        var dt = Time.deltaTime;

        foreach (var m in _sortedModules)
        {
            if (!_activeModules[m])
                continue;

            if (_serviceMap.TryGetValue(m, out var svc))
                svc.OnUpdate(Context, dt, m);
        }

        RunCorePortalVisibility();
        RunCoreSort();

        _quadBuilder.Clear();

        foreach (var m in _sortedModules)
        {
            if (!_activeModules[m])
                continue;

            if (_serviceMap.TryGetValue(m, out var svc))
                svc.OnBuildQuads(Context, _quadBuilder, m);
        }

        RunCoreSpriteRender();

        var meshBounds = CrowdMeshUtility.AreaBounds(Context.AreaBounds);
        _quadBuilder.ApplyToMesh(_mesh, meshBounds);

        if (_depthScaleService != null)
        {
            float areaCenterY = Context.AreaBounds.center.y;
            _meshRenderer.sortingOrder = _depthScaleService.GetSortingOrder(areaCenterY);
        }
    }

    private static Rect ComputeBoundsFromNodes(TopologicalRoadGraphData graph)
    {
        float minX = float.MaxValue, maxX = float.MinValue;
        float minY = float.MaxValue, maxY = float.MinValue;

        for (int i = 0; i < graph.NodeCount; i++)
        {
            var p = graph.NodePositions[i];
            minX = Mathf.Min(minX, p.x);
            maxX = Mathf.Max(maxX, p.x);
            minY = Mathf.Min(minY, p.y);
            maxY = Mathf.Max(maxY, p.y);
        }

        if (minX > maxX)
            return new Rect(0, 0, 10, 10);

        return Rect.MinMaxRect(minX, minY, maxX, maxY);
    }

    private bool TryDetectModuleChange()
    {
        int currentHash = ComputeModuleHash();
        if (currentHash == _lastModuleHash)
            return false;

        DisposeModules();

        Context?.Dispose();

        if (Context?.RuntimeMaterial != null)
            Destroy(Context.RuntimeMaterial);
        if (_mesh != null)
            Destroy(_mesh);

        RebuildContextAndMesh();
        InitializeAndStartModules();
        return true;
    }

    private void RunCorePortalVisibility()
    {
        new PortalVisibilityJob
        {
            Positions        = Context.Positions,
            IsFrozen         = Context.IsFrozen,
            VisibleOrder     = Context.VisibleOrder,
            VisibleCount     = Context.VisibleCount,
            PortalPolygon    = Context.PortalPolygon,
            PortalPointCount = Context.PortalPointCount,
            ActiveCount      = Context.ActiveCount,
        }.Schedule().Complete();
    }

    private void RunCoreSort()
    {
        int visible = Context.VisibleCount[0];

        new BucketSortJob
        {
            Positions     = Context.Positions,
            SourceIndices = Context.VisibleOrder,
            SourceCount   = visible,
            Order         = Context.Order,
            YMin          = Context.AreaBounds.yMin,
            YSpan         = Context.AreaBounds.height,
            NumBuckets    = CrowdContext.NumBuckets,
            BucketCounts  = Context.BucketCounts,
            BucketOffsets = Context.BucketOffsets,
        }.Schedule().Complete();
    }

    private void RunCoreSpriteRender()
    {
        int visible = Context.VisibleCount[0];
        var order = Context.Order;
        var positions = Context.Positions;
        var facingLeft = Context.FacingLeft;
        var spriteIndex = Context.SpriteIndex;
        var scales = Context.PerInstanceScale;
        var aspects = Context.SpriteAspects;
        var uvMin = Context.SpriteUvMin;
        var uvMax = Context.SpriteUvMax;

        Context.TryGet<TopologicalRoadGraphData>(out var graphData);

        for (int slot = 0; slot < visible; slot++)
        {
            int i = order[slot];
            int si = spriteIndex[i];

            float scale = scales[i];
            float aspect = aspects != null && si < aspects.Length ? aspects[si] : 1f;
            float halfW = 0.5f * scale * aspect;
            float halfH = 0.5f * scale;

            bool mirror = facingLeft[i] != _spritesFaceRight;

            Vector2 uv0 = uvMin != null && si < uvMin.Length ? uvMin[si] : Vector2.zero;
            Vector2 uv1 = uvMax != null && si < uvMax.Length ? uvMax[si] : Vector2.one;

            float opacity = graphData != null ? graphData.EntityOpacity[i] : 1f;

            _quadBuilder.AddQuad(
                new Vector3(positions[i].x, positions[i].y, 0),
                halfW, halfH,
                uv0, uv1,
                Vector2.zero,
                mirror,
                opacity);
        }
    }

    private bool IsCrowdVisible()
    {
        if (_camera == null)
            return true;

        GeometryUtility.CalculateFrustumPlanes(_camera, _frustumPlanes);
        return GeometryUtility.TestPlanesAABB(_frustumPlanes, _crowdBounds);
    }

    private void OnDrawGizmos()
    {
        if (!Application.isPlaying)
            return;

        if (!Context.TryGet<TopologicalRoadGraphData>(out var graph))
            return;

        var container = graph.SplineContainer;
        if (container == null)
            return;

        for (int si = 0; si < container.Splines.Count; si++)
        {
            var spline = container[si];
            if (spline.Count < 2)
                continue;

            var keys = spline.GetIntDataKeys();
            bool isPlaza = false;
            foreach (var key in keys)
            {
                if (key == "SplineRole")
                {
                    isPlaza = true;
                    break;
                }
            }

            Gizmos.color = isPlaza
                ? new Color(0.8f, 0.3f, 0.8f, 0.5f)
                : new Color(0.3f, 0.3f, 0.3f, 0.5f);

            int steps = 128;
            Vector3 prev = container.transform.TransformPoint(spline.EvaluatePosition(0f));
            for (int s = 1; s <= steps; s++)
            {
                float t = s / (float)steps;
                Vector3 curr = container.transform.TransformPoint(spline.EvaluatePosition(t));
                Gizmos.DrawLine(prev, curr);
                prev = curr;
            }
        }

        Gizmos.color = new Color(0f, 0.8f, 0f, 0.6f);
        for (int n = 0; n < graph.NodeCount; n++)
        {
            Gizmos.DrawSphere(graph.NodePositions[n], 0.06f);
        }
    }

    private void OnDrawGizmosSelected()
    {
        if (_boundsSpline != null)
        {
            Gizmos.color = Color.cyan;
            var area = Application.isPlaying && _area != null
                ? _area
                : new CrowdSplineArea(_boundsSpline, _splineSampleCount);
            area.DrawGizmos();
        }
    }
}
