using System;
using System.Threading;
using Cysharp.Threading.Tasks;
using ShapeTheState.Gameplay.GameplayLoop;
using ShapeTheState.Gameplay.World.Attributes;
using ShapeTheState.Utils;
using UnityEngine;
using UnityEngine.Splines;
using Zenject;
using Random = UnityEngine.Random;

namespace ShapeTheState.Gameplay.World.Crowd;

// Draws one small sprite per unit of a population attribute as a single dynamically-built
// mesh, so thousands of "citizens" can be shown with one draw call and no GameObject/
// Transform each. Rendering through a MeshRenderer keeps it fully compatible with 2D
// sorting layers. The sprites wander randomly on X/Y inside a spline-defined area and
// shrink with height to fake depth.
[RequireComponent(typeof(MeshFilter), typeof(MeshRenderer))]
public class PopulationCrowdRenderer : MonoBehaviour
{
    [Header("Population Source")]
    [SerializeField] private WorldAttributeSO _populationAttribute;

    // How many population points a single sprite represents (e.g. 5 => 1000 pop = 200 sprites).
    [SerializeField, Min(1)] private float _populationPerSprite = 5f;
    [SerializeField, Min(1)] private int _maxInstances = 1024;

    [Header("Bounds")]
    [SerializeField] private SplineContainer _boundsSpline;
    [SerializeField, Min(8)] private int _splineSampleCount = 64;

    [Header("Rendering")]
    [SerializeField] private Material _material;
    [Tooltip("Each citizen picks a random sprite from this list. All sprites must share " +
             "the same texture/atlas so the crowd stays a single draw call.")]
    [SerializeField] private Sprite[] _sprites;
    [SerializeField, SortingLayerID] private int _sortingLayerID;
    [SerializeField] private int _orderInLayer;
    [Tooltip("Enable if the source artwork faces right. Sprites are mirrored to face their movement direction.")]
    [SerializeField] private bool _spriteFacesRight = true;

    [Header("Movement")]
    [SerializeField, Min(0f)] private float _minSpeed = 0.4f;
    [SerializeField, Min(0f)] private float _maxSpeed = 1.2f;
    [Tooltip("How close a sprite must get before it picks a new destination.")]
    [SerializeField, Min(0.01f)] private float _arriveDistance = 0.15f;

    [Header("Depth Scale")]
    [Tooltip("Sprite scale at the bottom of the area (closest / largest).")]
    [SerializeField] private float _scaleAtBottom = 0.35f;
    [Tooltip("Sprite scale at the top of the area (farthest / smallest).")]
    [SerializeField] private float _scaleAtTop = 0.15f;
    [Tooltip("Biases citizens toward the top of the area, where sprites are smaller and " +
             "there is more visual space. 0 = uniform.")]
    [SerializeField, Min(0f)] private float _topBias = 1.5f;

    [Header("Shadow Impostors")]
    [Tooltip("Emits a procedural blob shadow quad per citizen into the same mesh (one draw call). Disable for the original zero-shadow cost.")]
    [SerializeField] private bool _castShadows = true;
    [SerializeField] private Color _shadowColor = new(0f, 0f, 0f, 0.35f);
    [Tooltip("Ellipse size relative to the sprite width (x) and a flattened height (y).")]
    [SerializeField] private Vector2 _shadowSize = new(1.1f, 0.4f);
    [Tooltip("Shadow offset from the unit's feet in sprite-scale units. The direction implies the light angle.")]
    [SerializeField] private Vector2 _shadowOffset = new(0.15f, -0.05f);

    [Header("Night Glow")]
    [Tooltip("When enabled, ~50% of citizens emit a torch glow at night.")]
    [SerializeField] private bool _enableNightGlow = true;
    [SerializeField] private Color _nightGlowColor = new(1f, 0.85f, 0.5f, 0.6f);
    [Tooltip("How many times larger the glow quad is than the sprite.")]
    [SerializeField, Range(0.5f, 5f)] private float _nightGlowScale = 3.5f;
    [Tooltip("Controls the spread of the exponential glow (higher = softer, farther).")]
    [SerializeField, Range(0.1f, 4f)] private float _nightGlowRadius = 0.8f;
    [Tooltip("Glow quad offset from the unit's center in sprite-scale units.")]
    [SerializeField] private Vector2 _nightGlowOffset = new(0f, -0.15f);

    [Header("Debug")]
    [SerializeField] private bool _drawBoundsGizmo = true;
    [Tooltip("Used when no attribute/service is available (editor preview).")]
    [SerializeField] private int _previewCount = 200;

    [Inject] private WorldAttributesService _attributes;
    [Inject] private TimeOfDayService _timeOfDay;
    [Inject] private TimeOfDayTweenService _tweenService;

    private static readonly int ShadowColorId = Shader.PropertyToID("_ShadowColor");
    private static readonly int NightGlowColorId = Shader.PropertyToID("_NightGlowColor");
    private static readonly int NightGlowAmountId = Shader.PropertyToID("_NightGlowAmount");
    private static readonly int NightGlowRadiusId = Shader.PropertyToID("_NightGlowRadius");

    private CrowdSplineArea _area;
    private Material _runtimeMaterial;
    private Mesh _mesh;
    private MeshFilter _meshFilter;
    private MeshRenderer _meshRenderer;
    private Camera _camera;
    private CancellationTokenSource _cts;
    private readonly Plane[] _frustumPlanes = new Plane[6];

    private Vector2[] _positions;
    private Vector2[] _targets;
    private float[] _speeds;
    private int[] _spriteIndex;
    private bool[] _facingLeft;
    private bool[] _hasNightLight;
    private int[] _order;
    private DepthComparer _depthComparer;

    private Vector3[] _vertices;
    private Vector2[] _uvs;
    private Vector2[] _flags;
    private Vector2[] _localUvs;
    private int[] _indices;

    private Vector2[] _spriteUvMin;
    private Vector2[] _spriteUvMax;
    private float[] _spriteAspects;
    private int _spriteCount;

    private int _spawnedCount;
    private int _activeCount;

    private void Awake()
    {
        _positions = new Vector2[_maxInstances];
        _targets = new Vector2[_maxInstances];
        _speeds = new float[_maxInstances];
        _spriteIndex = new int[_maxInstances];
        _facingLeft = new bool[_maxInstances];
        _hasNightLight = new bool[_maxInstances];
        _order = new int[_maxInstances];
        _depthComparer = new DepthComparer(this);

        // Up to three quads per instance: sprite, shadow, and torch glow.
        _vertices = new Vector3[_maxInstances * 12];
        _uvs = new Vector2[_maxInstances * 12];
        _flags = new Vector2[_maxInstances * 12];
        _localUvs = new Vector2[_maxInstances * 12];
        _indices = new int[_maxInstances * 18];

        _area = new CrowdSplineArea(_boundsSpline, _splineSampleCount);

        SetupRendering();

        _timeOfDay.OnPhaseChanged += OnPhaseChanged;
    }

    private void OnDestroy()
    {
        _timeOfDay.OnPhaseChanged -= OnPhaseChanged;
        _cts?.Cancel();
        _cts?.Dispose();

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

        // When the crowd area is outside the camera frustum, skip simulation and mesh
        // rebuilding entirely. Unity already culls the draw call via the renderer bounds;
        // this ensures the per-frame CPU cost is culled too. The test uses the renderer's
        // own world bounds, so it matches exactly what Unity uses to cull the draw.
        if (!IsCrowdVisible())
            return;

        int desired = ResolveDesiredCount();
        UpdateActiveCount(desired);
        Simulate(Time.deltaTime);
        RebuildMesh();
    }

    private bool IsCrowdVisible()
    {
        if (_camera == null)
            _camera = Camera.main;

        // With no camera we cannot cull reliably, so keep updating.
        if (_camera == null)
            return true;

        GeometryUtility.CalculateFrustumPlanes(_camera, _frustumPlanes);
        return GeometryUtility.TestPlanesAABB(_frustumPlanes, _meshRenderer.bounds);
    }

    private void Simulate(float dt)
    {
        for (int i = 0; i < _activeCount; i++)
        {
            Vector2 pos = _positions[i];
            Vector2 toTarget = _targets[i] - pos;

            if (toTarget.sqrMagnitude <= _arriveDistance * _arriveDistance)
            {
                _targets[i] = _area.RandomPointInside(_topBias);
                toTarget = _targets[i] - pos;
            }

            Vector2 step = toTarget.normalized * (_speeds[i] * dt);
            if (step.sqrMagnitude >= toTarget.sqrMagnitude)
                pos = _targets[i];
            else
                pos += step;

            // Face the horizontal movement direction, keeping the last facing when barely moving.
            float dx = pos.x - _positions[i].x;
            if (dx > 0.0001f)
                _facingLeft[i] = false;
            else if (dx < -0.0001f)
                _facingLeft[i] = true;

            _positions[i] = pos;
        }
    }

    // Builds the combined quad mesh. Quads are emitted back-to-front (highest Y first) so
    // that, within the single sorting-layer draw, closer sprites correctly overlap farther
    // ones via painter's ordering. Shadow quads are in back, glow quads in the middle,
    // sprites in front so the glow bleeds outward from behind the sprite.
    private void RebuildMesh()
    {
        if (_activeCount == 0)
        {
            _mesh.Clear();
            _mesh.bounds = AreaBounds();
            return;
        }

        for (int i = 0; i < _activeCount; i++)
            _order[i] = i;

        Array.Sort(_order, 0, _activeCount, _depthComparer);

        Rect bounds = _area.Bounds;
        float ySpan = Mathf.Max(0.0001f, bounds.height);

        int shadowCount = _castShadows ? _activeCount : 0;

        int litCount = 0;
        if (_enableNightGlow)
        {
            for (int i = 0; i < _activeCount; i++)
                if (_hasNightLight[i])
                    litCount++;
        }

        // Shadow quads (back layer).
        for (int slot = 0; slot < shadowCount; slot++)
        {
            int i = _order[slot];
            Vector2 pos = _positions[i];
            int si = _spriteIndex[i];

            float yNorm = Mathf.Clamp01((pos.y - bounds.yMin) / ySpan);
            float scale = Mathf.Lerp(_scaleAtBottom, _scaleAtTop, yNorm);
            float halfH = 0.5f * scale;

            float cx = pos.x + _shadowOffset.x * scale;
            float cy = (pos.y - halfH) + _shadowOffset.y * scale;
            float halfSW = 0.5f * scale * _spriteAspects[si] * _shadowSize.x;
            float halfSH = 0.5f * scale * _shadowSize.y;

            int v = slot * 4;
            _vertices[v + 0] = new Vector3(cx - halfSW, cy - halfSH, 0f);
            _vertices[v + 1] = new Vector3(cx + halfSW, cy - halfSH, 0f);
            _vertices[v + 2] = new Vector3(cx + halfSW, cy + halfSH, 0f);
            _vertices[v + 3] = new Vector3(cx - halfSW, cy + halfSH, 0f);

            _uvs[v + 0] = new Vector2(0f, 0f);
            _uvs[v + 1] = new Vector2(1f, 0f);
            _uvs[v + 2] = new Vector2(1f, 1f);
            _uvs[v + 3] = new Vector2(0f, 1f);

            _flags[v + 0] = _flags[v + 1] = _flags[v + 2] = _flags[v + 3] = new Vector2(1f, 0f);

            _localUvs[v + 0] = new Vector2(0f, 0f);
            _localUvs[v + 1] = new Vector2(1f, 0f);
            _localUvs[v + 2] = new Vector2(1f, 1f);
            _localUvs[v + 3] = new Vector2(0f, 1f);

            int t = slot * 6;
            _indices[t + 0] = v + 0;
            _indices[t + 1] = v + 2;
            _indices[t + 2] = v + 1;
            _indices[t + 3] = v + 0;
            _indices[t + 4] = v + 3;
            _indices[t + 5] = v + 2;
        }

        // Torch glow quads (middle layer, behind sprites).
        int litIndex = 0;
        for (int slot = 0; slot < _activeCount; slot++)
        {
            int i = _order[slot];
            if (!_hasNightLight[i])
                continue;

            Vector2 pos = _positions[i];
            int si = _spriteIndex[i];

            float yNorm = Mathf.Clamp01((pos.y - bounds.yMin) / ySpan);
            float scale = Mathf.Lerp(_scaleAtBottom, _scaleAtTop, yNorm);
            float halfGW = 0.5f * scale * _spriteAspects[si] * _nightGlowScale;
            float halfGH = 0.5f * scale * _nightGlowScale;

            float cx = pos.x + _nightGlowOffset.x * scale;
            float cy = pos.y + _nightGlowOffset.y * scale;

            int v = (shadowCount + litIndex) * 4;
            _vertices[v + 0] = new Vector3(cx - halfGW, cy - halfGH, 0f);
            _vertices[v + 1] = new Vector3(cx + halfGW, cy - halfGH, 0f);
            _vertices[v + 2] = new Vector3(cx + halfGW, cy + halfGH, 0f);
            _vertices[v + 3] = new Vector3(cx - halfGW, cy + halfGH, 0f);

            _uvs[v + 0] = new Vector2(0f, 0f);
            _uvs[v + 1] = new Vector2(1f, 0f);
            _uvs[v + 2] = new Vector2(1f, 1f);
            _uvs[v + 3] = new Vector2(0f, 1f);

            _flags[v + 0] = _flags[v + 1] = _flags[v + 2] = _flags[v + 3] = new Vector2(2f, 0f);

            _localUvs[v + 0] = new Vector2(0f, 0f);
            _localUvs[v + 1] = new Vector2(1f, 0f);
            _localUvs[v + 2] = new Vector2(1f, 1f);
            _localUvs[v + 3] = new Vector2(0f, 1f);

            int t = (shadowCount + litIndex) * 6;
            _indices[t + 0] = v + 0;
            _indices[t + 1] = v + 2;
            _indices[t + 2] = v + 1;
            _indices[t + 3] = v + 0;
            _indices[t + 4] = v + 3;
            _indices[t + 5] = v + 2;

            litIndex++;
        }

        // Sprite quads (front layer).
        int glowCount = litIndex;
        for (int slot = 0; slot < _activeCount; slot++)
        {
            int i = _order[slot];
            Vector2 pos = _positions[i];
            int si = _spriteIndex[i];
            Vector2 uvMin = _spriteUvMin[si];
            Vector2 uvMax = _spriteUvMax[si];

            bool mirror = _facingLeft[i] != _spriteFacesRight;
            float uLeft = mirror ? uvMax.x : uvMin.x;
            float uRight = mirror ? uvMin.x : uvMax.x;

            float yNorm = Mathf.Clamp01((pos.y - bounds.yMin) / ySpan);
            float scale = Mathf.Lerp(_scaleAtBottom, _scaleAtTop, yNorm);
            float halfW = 0.5f * scale * _spriteAspects[si];
            float halfH = 0.5f * scale;

            int v = (shadowCount + glowCount + slot) * 4;
            _vertices[v + 0] = new Vector3(pos.x - halfW, pos.y - halfH, 0f);
            _vertices[v + 1] = new Vector3(pos.x + halfW, pos.y - halfH, 0f);
            _vertices[v + 2] = new Vector3(pos.x + halfW, pos.y + halfH, 0f);
            _vertices[v + 3] = new Vector3(pos.x - halfW, pos.y + halfH, 0f);

            _uvs[v + 0] = new Vector2(uLeft, uvMin.y);
            _uvs[v + 1] = new Vector2(uRight, uvMin.y);
            _uvs[v + 2] = new Vector2(uRight, uvMax.y);
            _uvs[v + 3] = new Vector2(uLeft, uvMax.y);

            _flags[v + 0] = _flags[v + 1] = _flags[v + 2] = _flags[v + 3] = Vector2.zero;

            _localUvs[v + 0] = new Vector2(0f, 0f);
            _localUvs[v + 1] = new Vector2(1f, 0f);
            _localUvs[v + 2] = new Vector2(1f, 1f);
            _localUvs[v + 3] = new Vector2(0f, 1f);

            int t = (shadowCount + glowCount + slot) * 6;
            _indices[t + 0] = v + 0;
            _indices[t + 1] = v + 2;
            _indices[t + 2] = v + 1;
            _indices[t + 3] = v + 0;
            _indices[t + 4] = v + 3;
            _indices[t + 5] = v + 2;
        }

        int totalQuads = _activeCount + shadowCount + glowCount;
        int vertexCount = totalQuads * 4;
        int indexCount = totalQuads * 6;

        _mesh.Clear();
        _mesh.SetVertices(_vertices, 0, vertexCount);
        _mesh.SetUVs(0, _uvs, 0, vertexCount);
        _mesh.SetUVs(1, _flags, 0, vertexCount);
        _mesh.SetUVs(2, _localUvs, 0, vertexCount);
        _mesh.SetIndices(_indices, 0, indexCount, MeshTopology.Triangles, 0);
        _mesh.bounds = AreaBounds();
    }

    // Stable local-space bounds covering the whole spline area, so the renderer culls
    // correctly regardless of how many citizens are currently active.
    private Bounds AreaBounds()
    {
        Rect r = _area.Bounds;
        return new Bounds(r.center, new Vector3(r.width, r.height, 1f));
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

    private void UpdateActiveCount(int desired)
    {
        // Spawn any instances we have never placed yet at random positions in the area.
        while (_spawnedCount < desired)
        {
            _positions[_spawnedCount] = _area.RandomPointInside(_topBias);
            _targets[_spawnedCount] = _area.RandomPointInside(_topBias);
            _speeds[_spawnedCount] = Random.Range(_minSpeed, _maxSpeed);
            _spriteIndex[_spawnedCount] = Random.Range(0, _spriteCount);
            _hasNightLight[_spawnedCount] = Random.value < 0.5f;
            _spawnedCount++;
        }

        _activeCount = desired;
    }

    private void SetupRendering()
    {
        _meshFilter = GetComponent<MeshFilter>();
        _meshRenderer = GetComponent<MeshRenderer>();

        _mesh = new Mesh { name = "PopulationCrowd", indexFormat = UnityEngine.Rendering.IndexFormat.UInt32 };
        _mesh.MarkDynamic();
        _mesh.bounds = AreaBounds();
        _meshFilter.sharedMesh = _mesh;

        _camera = Camera.main;

        if (_material != null)
        {
            _runtimeMaterial = new Material(_material);
            _runtimeMaterial.SetColor(ShadowColorId, _shadowColor);
            _runtimeMaterial.SetColor(NightGlowColorId, _nightGlowColor);
            _runtimeMaterial.SetFloat(NightGlowAmountId, 0f);
            _runtimeMaterial.SetFloat(NightGlowRadiusId, _nightGlowRadius);
            BuildSpriteTable();
            _meshRenderer.sharedMaterial = _runtimeMaterial;
        }

        _meshRenderer.sortingLayerID = _sortingLayerID;
        _meshRenderer.sortingOrder = _orderInLayer;
        _meshRenderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        _meshRenderer.receiveShadows = false;
    }

    // Builds the per-sprite UV/aspect lookup used to pick a random sprite per citizen. All
    // sprites must share one texture so the whole crowd renders in a single draw call;
    // sprites on a different texture are skipped with a warning.
    private void BuildSpriteTable()
    {
        var uvMin = new System.Collections.Generic.List<Vector2>();
        var uvMax = new System.Collections.Generic.List<Vector2>();
        var aspects = new System.Collections.Generic.List<float>();
        Texture sharedTexture = null;

        if (_sprites != null)
        {
            foreach (Sprite sprite in _sprites)
            {
                if (sprite == null)
                    continue;

                Texture texture = sprite.texture;
                if (sharedTexture == null)
                    sharedTexture = texture;
                else if (texture != sharedTexture)
                {
                    Debug.LogWarning(
                        $"[PopulationCrowdRenderer] Sprite '{sprite.name}' uses a different texture " +
                        "than the first sprite and was skipped. Put all crowd sprites on one atlas.",
                        this);
                    continue;
                }

                Rect rect = sprite.textureRect;
                uvMin.Add(new Vector2(rect.x / texture.width, rect.y / texture.height));
                uvMax.Add(new Vector2((rect.x + rect.width) / texture.width, (rect.y + rect.height) / texture.height));
                aspects.Add(rect.width / rect.height);
            }
        }

        if (uvMin.Count == 0)
        {
            // Fallback: draw the material's full texture as a single sprite.
            uvMin.Add(Vector2.zero);
            uvMax.Add(Vector2.one);
            aspects.Add(1f);
        }
        else
        {
            _runtimeMaterial.mainTexture = sharedTexture;
        }

        _spriteUvMin = uvMin.ToArray();
        _spriteUvMax = uvMax.ToArray();
        _spriteAspects = aspects.ToArray();
        _spriteCount = _spriteUvMin.Length;
    }

    private void OnDrawGizmosSelected()
    {
        if (!_drawBoundsGizmo)
            return;

        var area = Application.isPlaying && _area != null
            ? _area
            : new CrowdSplineArea(_boundsSpline, _splineSampleCount);

        Gizmos.color = Color.cyan;
        area.DrawGizmos();
    }

    // Sorts sprite indices by descending Y so far (high) sprites are drawn before near ones.
    private sealed class DepthComparer : System.Collections.Generic.IComparer<int>
    {
        private readonly PopulationCrowdRenderer _owner;

        public DepthComparer(PopulationCrowdRenderer owner) => _owner = owner;

        public int Compare(int a, int b)
        {
            float ya = _owner._positions[a].y;
            float yb = _owner._positions[b].y;
            return yb.CompareTo(ya);
        }
    }
}
