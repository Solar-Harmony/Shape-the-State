using System.Threading;
using Cysharp.Threading.Tasks;
using ShapeTheState.Crowd;
using ShapeTheState.Gameplay.GameplayLoop;
using ShapeTheState.Gameplay.World.Attributes;
using ShapeTheState.Utils;
using Unity.Jobs;
using Unity.Mathematics;
using UnityEngine;
using UnityEngine.Splines;
using Zenject;

namespace ShapeTheState.Gameplay.World.Crowd;

[RequireComponent(typeof(MeshFilter), typeof(MeshRenderer))]
public class PopulationCrowdRenderer : MonoBehaviour
{
    [Header("Population Source")]
    [SerializeField] private WorldAttributeSO _populationAttribute;
    [SerializeField, Min(1)] private float _populationPerSprite = 5f;
    [SerializeField, Min(1)] private int _maxInstances = 1024;

    [Header("Bounds")]
    [SerializeField] private SplineContainer _boundsSpline;
    [SerializeField, Min(8)] private int _splineSampleCount = 64;

    [Header("Portal Culling")]
    [Tooltip("When set, only citizens inside this closed spline area are simulated and rendered. " +
             "Scale the transform to expand/shrink the visible region (e.g. window vs full kingdom view).")]
    [SerializeField] private SplineContainer _portalSpline;
    [SerializeField, Min(8)] private int _portalSampleCount = 32;

    [Header("Rendering")]
    [SerializeField] private Material _material;
    [SerializeField] private Sprite[] _sprites;
    [SerializeField, SortingLayerID] private int _sortingLayerID;
    [SerializeField] private int _orderInLayer;
    [SerializeField] private bool _spriteFacesRight = true;

    [Header("Movement")]
    [SerializeField, Min(0f)] private float _minSpeed = 0.4f;
    [SerializeField, Min(0f)] private float _maxSpeed = 1.2f;
    [SerializeField, Min(0.01f)] private float _arriveDistance = 0.15f;

    [Header("Depth Scale")]
    [SerializeField] private float _scaleAtBottom = 0.35f;
    [SerializeField] private float _scaleAtTop = 0.15f;
    [SerializeField, Min(0f)] private float _topBias = 1.5f;

    [Header("Shadow Impostors")]
    [SerializeField] private bool _castShadows = true;
    [SerializeField] private Color _shadowColor = new(0f, 0f, 0f, 0.35f);
    [SerializeField] private Vector2 _shadowSize = new(1.1f, 0.4f);
    [SerializeField] private Vector2 _shadowOffset = new(0.15f, -0.05f);

    [Header("Night Glow")]
    [SerializeField] private bool _enableNightGlow = true;
    [SerializeField] private Color _nightGlowColor = new(1f, 0.85f, 0.5f, 0.6f);
    [SerializeField, Range(0.5f, 5f)] private float _nightGlowScale = 3.5f;
    [SerializeField, Range(0.1f, 4f)] private float _nightGlowRadius = 0.8f;
    [SerializeField] private Vector2 _nightGlowOffset = new(0f, -0.15f);

    [Header("Debug")]
    [SerializeField] private bool _drawBoundsGizmo = true;
    [SerializeField] private int _previewCount = 200;

    [Inject] private WorldAttributesService _attributes;
    [Inject] private TimeOfDayService _timeOfDay;
    [Inject] private TimeOfDayTweenService _tweenService;
    [Inject] private Camera _camera;

    private static readonly int ShadowColorId     = Shader.PropertyToID("_ShadowColor");
    private static readonly int NightGlowColorId  = Shader.PropertyToID("_NightGlowColor");
    private static readonly int NightGlowAmountId = Shader.PropertyToID("_NightGlowAmount");
    private static readonly int NightGlowRadiusId = Shader.PropertyToID("_NightGlowRadius");

    private PopulationCrowdData _data;
    private CrowdSplineArea _area;

    private Mesh _mesh;
    private Material _runtimeMaterial;
    private MeshFilter _meshFilter;
    private MeshRenderer _meshRenderer;
    private CancellationTokenSource _cts;
    private readonly Plane[] _frustumPlanes = new Plane[6];

    private Vector3[] _vertices;
    private Vector2[] _uvs;
    private Vector2[] _flags;
    private Vector2[] _localUvs;
    private int[] _indices;

    private Vector2[] _spriteUvMin;
    private Vector2[] _spriteUvMax;
    private float[] _spriteAspects;
    private int _spriteCount;

    private void Awake()
    {
        _area = new CrowdSplineArea(_boundsSpline, _splineSampleCount);

        _data = new PopulationCrowdData();
        _data.Allocate(_maxInstances, _area.PointCount);
        _data.CopyPolygon(_area);
        _data.GenerateTargetPool(_area, _topBias);

        var maxQuads = _maxInstances * 3;
        _vertices  = new Vector3[maxQuads * 4];
        _uvs       = new Vector2[maxQuads * 4];
        _flags     = new Vector2[maxQuads * 4];
        _localUvs  = new Vector2[maxQuads * 4];
        _indices   = new int[maxQuads * 6];

        _mesh = PopulationCrowdMeshBuilder.CreateMesh("PopulationCrowd");
        _mesh.bounds = PopulationCrowdMeshBuilder.AreaBounds(_area.Bounds);
        _meshFilter = GetComponent<MeshFilter>();
        _meshRenderer = GetComponent<MeshRenderer>();

        _runtimeMaterial = PopulationCrowdMeshBuilder.CreateRuntimeMaterial(_material);
        if (_runtimeMaterial != null)
        {
            _runtimeMaterial.SetColor(ShadowColorId, _shadowColor);
            _runtimeMaterial.SetColor(NightGlowColorId, _nightGlowColor);
            _runtimeMaterial.SetFloat(NightGlowRadiusId, _nightGlowRadius);

            PopulationCrowdMeshBuilder.ApplySpriteTextures(
                _runtimeMaterial, _sprites,
                out _spriteUvMin, out _spriteUvMax, out _spriteAspects, out _spriteCount);
        }

        PopulationCrowdMeshBuilder.SetupRenderer(
            _meshFilter, _meshRenderer, _mesh, _runtimeMaterial,
            _sortingLayerID, _orderInLayer);
    }

    private void OnEnable()
    {
        _timeOfDay.OnPhaseChanged += OnPhaseChanged;
    }

    private void OnDisable()
    {
        _timeOfDay.OnPhaseChanged -= OnPhaseChanged;
    }

    private void OnDestroy()
    {
        _timeOfDay.OnPhaseChanged -= OnPhaseChanged;
        _cts?.Cancel();
        _cts?.Dispose();

        _data?.Dispose();

        if (_runtimeMaterial != null)
            Destroy(_runtimeMaterial);
        if (_mesh != null)
            Destroy(_mesh);
    }

    private void OnPhaseChanged(TimeOfDayPhase phase)
    {
        TweenToPhase(phase).Forget();
    }

    private async UniTaskVoid TweenToPhase(TimeOfDayPhase phase)
    {
        if (_runtimeMaterial == null)
            return;

        var ct = _tweenService.CancelAndRenew(ref _cts).Token;

        float target = phase == TimeOfDayPhase.Night ? 1f : 0f;
        float start = _runtimeMaterial.GetFloat(NightGlowAmountId);

        await TweenUtils.TweenAsync(_tweenService.Settings.TransitionDuration, t =>
        {
            _runtimeMaterial.SetFloat(NightGlowAmountId, Mathf.Lerp(start, target, t));
        }, ct);

        _runtimeMaterial.SetFloat(NightGlowAmountId, target);
    }

    private void OnValidate()
    {
        if (_meshRenderer == null)
            return;

        _meshRenderer.sortingLayerID = _sortingLayerID;
        _meshRenderer.sortingOrder = _orderInLayer;

        if (_runtimeMaterial != null)
        {
            _runtimeMaterial.SetColor(ShadowColorId, _shadowColor);
            _runtimeMaterial.SetColor(NightGlowColorId, _nightGlowColor);
            _runtimeMaterial.SetFloat(NightGlowRadiusId, _nightGlowRadius);
        }
    }

    private void Update()
    {
        if (_runtimeMaterial == null || !_area.IsValid)
            return;

        if (!IsCrowdVisible())
            return;

        int desired = ResolveDesiredCount();

        _data.SpawnNewInstances(
            _area, _topBias, _minSpeed, _maxSpeed, _spriteCount, desired);

        int portalPointCount;
        if (_portalSpline != null && _portalSpline.Spline != null && _portalSpline.Spline.Count >= 2)
        {
            SamplePortalPolygon();
            portalPointCount = _data.PortalPointCount;
        }
        else
        {
            portalPointCount = 0;
        }

        new PortalVisibilityJob
        {
            Positions        = _data.Positions,
            IsFrozen         = _data.IsFrozen,
            VisibleOrder     = _data.VisibleOrder,
            VisibleCount     = _data.VisibleCount,
            PortalPolygon    = _data.PortalPolygon,
            PortalPointCount = portalPointCount,
            ActiveCount      = _data.ActiveCount,
        }.Schedule().Complete();

        int visible = _data.VisibleCount[0];

        new SimulateJob
        {
            Positions      = _data.Positions,
            Targets        = _data.Targets,
            Speeds         = _data.Speeds,
            FacingLeft     = _data.FacingLeft,
            PoolIndices    = _data.PoolIndices,
            TargetPool     = _data.TargetPool,
            ActiveCount    = _data.ActiveCount,
            DeltaTime      = Time.deltaTime,
            ArriveDistance = _arriveDistance,
            MinSpeed       = _minSpeed,
            MaxSpeed       = _maxSpeed,
        }.Schedule().Complete();

        new BucketSortJob
        {
            Positions     = _data.Positions,
            SourceIndices = _data.VisibleOrder,
            SourceCount   = visible,
            Order         = _data.Order,
            YMin          = _area.Bounds.yMin,
            YSpan         = _area.Bounds.height,
            NumBuckets    = PopulationCrowdData.NumBuckets,
            BucketCounts  = _data.BucketCounts,
            BucketOffsets = _data.BucketOffsets,
        }.Schedule().Complete();

        PopulationCrowdMeshBuilder.RebuildMesh(
            _mesh, _data, _area.Bounds, visible,
            _vertices, _uvs, _flags, _localUvs, _indices,
            _spriteUvMin, _spriteUvMax, _spriteAspects, _spriteCount,
            _spriteFacesRight,
            _castShadows, _shadowSize, _shadowOffset,
            _enableNightGlow, _nightGlowScale, _nightGlowOffset,
            _scaleAtBottom, _scaleAtTop);
    }

    private void SamplePortalPolygon()
    {
        float minX = float.MaxValue, maxX = float.MinValue;
        float minY = float.MaxValue, maxY = float.MinValue;

        int count = Mathf.Min(_portalSampleCount, PopulationCrowdData.MaxPortalPoints);
        for (int i = 0; i < count; i++)
        {
            float t = i / (float)count;
            float3 world = _portalSpline.EvaluatePosition(t);
            var p = new Vector2(world.x, world.y);
            _data.PortalPolygon[i] = p;
            minX = Mathf.Min(minX, p.x);
            maxX = Mathf.Max(maxX, p.x);
            minY = Mathf.Min(minY, p.y);
            maxY = Mathf.Max(maxY, p.y);
        }

        _data.PortalPointCount = count;
    }

    private bool IsCrowdVisible()
    {
        GeometryUtility.CalculateFrustumPlanes(_camera, _frustumPlanes);
        return GeometryUtility.TestPlanesAABB(_frustumPlanes, _meshRenderer.bounds);
    }

    private int ResolveDesiredCount()
    {
        int raw = _previewCount;
        if (_attributes != null && _populationAttribute != null &&
            _attributes.Attributes.ContainsKey(_populationAttribute))
        {
            int population = _attributes.GetAttribute(_populationAttribute);
            raw = Mathf.RoundToInt(population / _populationPerSprite);
        }

        return Mathf.Clamp(raw, 0, _maxInstances);
    }

    private void OnDrawGizmosSelected()
    {
        if (_drawBoundsGizmo)
        {
            var area = Application.isPlaying && _area != null
                ? _area
                : new CrowdSplineArea(_boundsSpline, _splineSampleCount);

            Gizmos.color = Color.cyan;
            area.DrawGizmos();
        }

        if (_portalSpline != null && _portalSpline.Spline != null && _portalSpline.Spline.Count >= 2)
        {
            Gizmos.color = new Color(1f, 0.8f, 0f, 0.6f);
            int count = Mathf.Min(_portalSampleCount, 64);
            var prev = (Vector2)_portalSpline.EvaluatePosition(0f).xy;
            for (int i = 1; i <= count; i++)
            {
                float t = i / (float)count;
                var curr = (Vector2)_portalSpline.EvaluatePosition(t).xy;
                Gizmos.DrawLine(prev, curr);
                prev = curr;
            }
        }
    }
}
