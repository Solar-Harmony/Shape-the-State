using System.Collections.Generic;
using System.Linq;
using ShapeTheState.Crowd;
using UnityEngine;
using UnityEngine.Splines;
using Zenject;

namespace ShapeTheState.Crowd;

[RequireComponent(typeof(MeshFilter), typeof(MeshRenderer))]
public class ModularCrowdRenderer : MonoBehaviour
{
    [Header("Shared")]
    [SerializeField] private SplineContainer _boundsSpline;
    [SerializeField, Min(8)] private int _splineSampleCount = 64;
    [SerializeField] private Material _material;
    [SerializeField] private Sprite[] _sprites;
    [SerializeField, SortingLayerID] private int _sortingLayerID;
    [SerializeField] private int _orderInLayer;
    [SerializeField, Min(1)] private int _maxInstances = 1024;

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

    public CrowdContext Context => _ctx;
    public IReadOnlyList<CrowdModule> Modules => _modules;

    public bool HasModule(CrowdModule m) => _modules.Contains(m);

    private void Awake()
    {
        BuildServiceMap();

        _area = new CrowdSplineArea(_boundsSpline, _splineSampleCount);

        _ctx = new CrowdContext
        {
            BoundsArea      = _area,
            AreaBounds      = _area.Bounds,
            Camera          = _camera,
            MaxInstances    = _maxInstances,
            SortingLayerID  = _sortingLayerID,
            OrderInLayer    = _orderInLayer,
        };

        _ctx.Allocate(_maxInstances, _area.PointCount);
        _ctx.CopyPolygon();
        _ctx.GenerateTargetPool(1.5f);

        _mesh = CrowdMeshUtility.CreateMesh("ModularCrowd");
        _mesh.bounds = CrowdMeshUtility.AreaBounds(_area.Bounds);

        _meshFilter = GetComponent<MeshFilter>();
        _meshRenderer = GetComponent<MeshRenderer>();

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

        _quadBuilder = new QuadBuilder();

        InitializeModules();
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

    private void InitializeModules()
    {
        foreach (var m in _modules)
        {
            if (_serviceMap.TryGetValue(m, out var svc))
                svc.OnInitialize(_ctx, m);
        }

        foreach (var m in _modules)
        {
            if (_serviceMap.TryGetValue(m, out var svc))
                svc.OnValidate(_ctx, m);
        }
    }

    private void OnDestroy()
    {
        foreach (var m in _modules)
        {
            if (_serviceMap.TryGetValue(m, out var svc))
                svc.OnDispose(_ctx, m);
        }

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
            foreach (var m in _modules)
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

        var dt = Time.deltaTime;

        foreach (var m in _modules)
        {
            if (!m.Enabled)
                continue;

            if (_serviceMap.TryGetValue(m, out var svc))
                svc.OnUpdate(_ctx, dt, m);
        }

        _quadBuilder.Clear();
        foreach (var m in _modules)
        {
            if (!m.Enabled)
                continue;

            if (_serviceMap.TryGetValue(m, out var svc))
                svc.OnBuildQuads(_ctx, _quadBuilder, m);
        }

        _quadBuilder.ApplyToMesh(_mesh, CrowdMeshUtility.AreaBounds(_area.Bounds));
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
