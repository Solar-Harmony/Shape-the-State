using System;
using System.Collections.Generic;
using System.Linq;
using ShapeTheState.Crowd;
using Unity.Jobs;
using UnityEngine;
using UnityEngine.Splines;
using Zenject;

namespace ShapeTheState.Crowd;

[RequireComponent(typeof(MeshFilter), typeof(MeshRenderer))]
public class ModularCrowdRenderer : MonoBehaviour
{
    [SerializeField] private SplineContainer _boundsSpline;
    [SerializeField, Min(8)] private int _splineSampleCount = 64;
    
    [SerializeField] private Sprite[] _sprites;
    [SerializeField] private bool _spritesFaceRight = true;
    [SerializeField] private Material _material;
    [SerializeField, SortingLayerID] private int _sortingLayerID;
    [SerializeField] private int _orderInLayer = 2;
    [SerializeField, Min(1)] private int _maxInstances = 10000;

    [Header("Modules")]
    [SerializeReference]
    private List<CrowdModule> _modules = new();

    [Inject] private IEnumerable<ICrowdModuleService> _services;
    [Inject] private Camera _camera;

    private CrowdContext _ctx;
    private CrowdSplineArea _area;
    private QuadBuilder _quadBuilder;
    private Mesh _mesh;
    private MeshFilter _meshFilter;
    private MeshRenderer _meshRenderer;
    private readonly Plane[] _frustumPlanes = new Plane[6];
    private Dictionary<CrowdModule, ICrowdModuleService> _serviceMap;
    private List<CrowdModule> _sortedModules;
    private int _lastModuleHash;

    public CrowdContext Context => _ctx;
    public IReadOnlyList<CrowdModule> Modules => _modules;

    public bool HasModule(CrowdModule m) => _modules.Contains(m);

    private bool HasEnabledDependent(CrowdModule target)
    {
        foreach (var m in _modules)
        {
            if (m == target || !m.Enabled)
                continue;

            foreach (var depType in m.DependsOn)
            {
                if (depType == target.GetType())
                    return true;
            }
        }

        return false;
    }

    private void Awake()
    {
        _area = new CrowdSplineArea(_boundsSpline, _splineSampleCount);
        _meshFilter = GetComponent<MeshFilter>();
        _meshRenderer = GetComponent<MeshRenderer>();
        RebuildContextAndMesh();
        InitializeAndStartModules();
    }

    private void RebuildContextAndMesh()
    {
        _ctx = new CrowdContext
        {
            BoundsArea     = _area,
            AreaBounds     = _area.Bounds,
            Camera         = _camera,
            MaxInstances   = _maxInstances,
            SortingLayerID = _sortingLayerID,
            OrderInLayer   = _orderInLayer,
        };

        _ctx.Allocate(_maxInstances, _area.PointCount);
        _ctx.CopyPolygon();

        _mesh = CrowdMeshUtility.CreateMesh("ModularCrowd");
        _mesh.bounds = CrowdMeshUtility.AreaBounds(_area.Bounds);

        _ctx.Mesh = _mesh;
        _ctx.MeshFilter = _meshFilter;
        _ctx.MeshRenderer = _meshRenderer;

        _ctx.RuntimeMaterial = CrowdMeshUtility.CreateRuntimeMaterial(_material);
        if (_ctx.RuntimeMaterial != null && _sprites != null && _sprites.Length > 0)
        {
            CrowdMeshUtility.ApplySpriteTextures(
                _ctx.RuntimeMaterial, _sprites,
                out var uvMin, out var uvMax, out var aspects, out var spriteCount);

            _ctx.SpriteUvMin   = uvMin;
            _ctx.SpriteUvMax   = uvMax;
            _ctx.SpriteAspects = aspects;
            _ctx.SpriteCount   = spriteCount;
        }
        else
        {
            _ctx.SpriteUvMin   = new[] { Vector2.zero };
            _ctx.SpriteUvMax   = new[] { Vector2.one };
            _ctx.SpriteAspects = new[] { 1f };
            _ctx.SpriteCount   = 1;
        }

        CrowdMeshUtility.SetupRenderer(
            _meshFilter, _meshRenderer, _mesh, _ctx.RuntimeMaterial,
            _sortingLayerID, _orderInLayer);

        _quadBuilder = new QuadBuilder(_maxInstances * 3);
    }

    private void InitializeAndStartModules()
    {
        BuildServiceMap();
        SortModulesTopologically();
        InitializeModules();
        _lastModuleHash = ComputeModuleHash();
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

        var moduleSet = new HashSet<CrowdModule>(_modules);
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
                var dep = _modules.FirstOrDefault(d => d.GetType() == depType);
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

    private void InitializeModules()
    {
        foreach (var m in _sortedModules)
        {
            if (_serviceMap.TryGetValue(m, out var svc))
                svc.OnInitialize(_ctx, m);
        }

        foreach (var m in _sortedModules)
        {
            if (_serviceMap.TryGetValue(m, out var svc))
                svc.OnValidate(_ctx, m);
        }
    }

    private void DisposeModules()
    {
        if (_sortedModules == null)
            return;

        foreach (var m in _sortedModules)
        {
            if (_serviceMap.TryGetValue(m, out var svc))
                svc.OnDispose(_ctx, m);
        }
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

        _ctx?.Dispose();

        if (_ctx?.RuntimeMaterial != null)
            Destroy(_ctx.RuntimeMaterial);
        if (_mesh != null)
            Destroy(_mesh);
    }

    private void OnValidate()
    {
        if (_meshRenderer == null)
            return;

        _meshRenderer.sortingLayerID = _sortingLayerID;
        _meshRenderer.sortingOrder = _orderInLayer;

        if (_ctx != null)
        {
            foreach (var m in _sortedModules ?? _modules)
            {
                if (_serviceMap != null && _serviceMap.TryGetValue(m, out var svc))
                    svc.OnValidate(_ctx, m);
            }
        }
    }

    private void Update()
    {
        if (_ctx.RuntimeMaterial == null || !_area.IsValid)
            return;

        if (!IsCrowdVisible())
            return;

        if (TryDetectModuleChange())
            return;

        var dt = Time.deltaTime;

        foreach (var m in _sortedModules)
        {
            if (!m.Enabled && !HasEnabledDependent(m))
                continue;

            if (_serviceMap.TryGetValue(m, out var svc))
                svc.OnUpdate(_ctx, dt, m);
        }

        RunCorePortalVisibility();
        RunCoreSort();

        _quadBuilder.Clear();

        foreach (var m in _sortedModules)
        {
            if (!m.Enabled && !HasEnabledDependent(m))
                continue;

            if (_serviceMap.TryGetValue(m, out var svc))
                svc.OnBuildQuads(_ctx, _quadBuilder, m);
        }

        RunCoreSpriteRender();

        _quadBuilder.ApplyToMesh(_mesh, CrowdMeshUtility.AreaBounds(_area.Bounds));
    }

    private bool TryDetectModuleChange()
    {
        int currentHash = ComputeModuleHash();
        if (currentHash == _lastModuleHash)
            return false;

        DisposeModules();

        _ctx?.Dispose();

        if (_ctx?.RuntimeMaterial != null)
            Destroy(_ctx.RuntimeMaterial);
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
            Positions        = _ctx.Positions,
            IsFrozen         = _ctx.IsFrozen,
            VisibleOrder     = _ctx.VisibleOrder,
            VisibleCount     = _ctx.VisibleCount,
            PortalPolygon    = _ctx.PortalPolygon,
            PortalPointCount = _ctx.PortalPointCount,
            ActiveCount      = _ctx.ActiveCount,
        }.Schedule().Complete();
    }

    private void RunCoreSort()
    {
        int visible = _ctx.VisibleCount[0];

        new BucketSortJob
        {
            Positions     = _ctx.Positions,
            SourceIndices = _ctx.VisibleOrder,
            SourceCount   = visible,
            Order         = _ctx.Order,
            YMin          = _ctx.AreaBounds.yMin,
            YSpan         = _ctx.AreaBounds.height,
            NumBuckets    = CrowdContext.NumBuckets,
            BucketCounts  = _ctx.BucketCounts,
            BucketOffsets = _ctx.BucketOffsets,
        }.Schedule().Complete();
    }

    private void RunCoreSpriteRender()
    {
        int visible = _ctx.VisibleCount[0];
        var order = _ctx.Order;
        var positions = _ctx.Positions;
        var facingLeft = _ctx.FacingLeft;
        var spriteIndex = _ctx.SpriteIndex;
        var scales = _ctx.PerInstanceScale;
        var aspects = _ctx.SpriteAspects;
        var uvMin = _ctx.SpriteUvMin;
        var uvMax = _ctx.SpriteUvMax;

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

            _quadBuilder.AddQuad(
                new Vector3(positions[i].x, positions[i].y, 0),
                halfW, halfH,
                uv0, uv1,
                Vector2.zero,
                mirror);
        }
    }

    private bool IsCrowdVisible()
    {
        if (_camera == null)
            return true;

        GeometryUtility.CalculateFrustumPlanes(_camera, _frustumPlanes);
        return GeometryUtility.TestPlanesAABB(_frustumPlanes, _meshRenderer.bounds);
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