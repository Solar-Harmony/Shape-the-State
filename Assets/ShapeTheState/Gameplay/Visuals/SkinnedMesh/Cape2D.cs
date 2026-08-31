using System.Collections.Generic;
using UnityEngine;

namespace ShapeTheState.Gameplay.Visuals.SkinnedMesh;

[DisallowMultipleComponent]
[RequireComponent(typeof(MeshFilter))]
[RequireComponent(typeof(MeshRenderer))]
public class Cape2D : MonoBehaviour
{
    private const string CapeShaderName = "ShapeTheState/ProceduralCape";
    private const string FallbackBoneName = "neck";
    private static readonly int ColorId = Shader.PropertyToID("_Color");

    [Tooltip("Bone the cape is pinned to. When empty, a bone named 'neck' is auto-found under the character root.")]
    [SerializeField] private Transform _bone;

    [Tooltip("World-space offset added to the attachment point (centered on the bone).")]
    [SerializeField] private Vector2 _attachOffset = new Vector2(0.5f, -0.2f);

    [Tooltip("Cape length in world units.")]
    [SerializeField, Min(0.1f)] private float _length = 7f;

    [Tooltip("Cape width at the hem (bottom) in world units.")]
    [SerializeField, Min(0.05f)] private float _width = 2.4f;

    [Tooltip("Cape width at the neck as a fraction of the hem width (small = wraps the neck tightly).")]
    [SerializeField, Range(0.05f, 1f)] private float _neckScale = 0.35f;

    [Tooltip("Radius of the neck the cape wraps around (how far the top edge sits off the bone).")]
    [SerializeField, Min(0.05f)] private float _neckRadius = 0.5f;

    [Tooltip("How much the top edge dips down in the middle to wrap around the neck silhouette.")]
    [SerializeField, Range(0f, 2f)] private float _neckDip = 0.6f;

    [Tooltip("Half-angle of the top-edge arc that wraps around the neck (radians).")]
    [SerializeField, Range(0.2f, 1.6f)] private float _wrapArc = 1.1f;

    [Tooltip("How far the cape leans backward (away from the face) as it hangs, so it peeks out behind the body.")]
    [SerializeField, Range(0f, 1f)] private float _backLean = 0.45f;

    [Tooltip("Hem curve: how much the bottom edge dips toward the center (0 = straight hem, higher = scalloped cape hem).")]
    [SerializeField, Range(0f, 2f)] private float _hemDip = 0.5f;

    [Tooltip("Grid rows along the cape length. Higher = smoother flow.")]
    [SerializeField, Range(4, 40)] private int _lengthSegments = 14;

    [Tooltip("Grid columns across the cape width. Higher = smoother folds.")]
    [SerializeField, Range(2, 16)] private int _widthSegments = 6;

    [Tooltip("Cape tint. Drives the shader _Color; customizable per cape.")]
    [SerializeField] private Color _color = new Color(0.72f, 0.12f, 0.16f, 1f);

    [Header("Physics")]
    [Tooltip("Downward pull applied to the cloth.")]
    [SerializeField] private float _gravity = 9.5f;

    [Tooltip("Per-step velocity retention (1 = undamped, lower = more damping).")]
    [SerializeField, Range(0.9f, 0.9999f)] private float _damping = 0.99f;

    [Tooltip("How strongly edges hold their rest length each solve pass.")]
    [SerializeField, Range(0.1f, 1f)] private float _stiffness = 0.95f;

    [Tooltip("Shear (diagonal) constraint stiffness; stops the grid collapsing.")]
    [SerializeField, Range(0f, 1f)] private float _shearStiffness = 0.6f;

    [Tooltip("Bending resistance along the cape length; smooths the silhouette.")]
    [SerializeField, Range(0f, 1f)] private float _bendStiffness = 0.15f;

    [Tooltip("Bending resistance across the cape width; stops the sheet folding onto itself (twisting).")]
    [SerializeField, Range(0f, 1f)] private float _crossBendStiffness = 0.35f;

    [Tooltip("Constraint solver passes per substep.")]
    [SerializeField, Range(1, 12)] private int _constraintIterations = 8;

    [Tooltip("Maximum stretch factor an edge may reach (1 = rigid, higher = more elastic). Edges are hard-clamped to this.")]
    [SerializeField, Range(1f, 2f)] private float _maxStretch = 1.18f;

    [Tooltip("Cloth thickness used for self-collision (world units).")]
    [SerializeField, Min(0.01f)] private float _thickness = 0.09f;

    [Tooltip("Max velocity the pinned bone may transmit to the cloth per second (prevents yanking/stretching on fast motion).")]
    [SerializeField] private float _maxAnchorSpeed = 16f;

    [Tooltip("Radius of the collision capsule running down the character's back (prevents the cape clipping through the body).")]
    [SerializeField, Min(0.01f)] private float _bodyRadius = 0.55f;

    [Tooltip("Length of the back collision capsule in world units.")]
    [SerializeField, Min(0.1f)] private float _bodyLength = 4.5f;

    [Tooltip("Horizontal wind gust amplitude.")]
    [SerializeField] private float _windStrength = 0.4f;

    [Tooltip("Wind gust speed in Hz.")]
    [SerializeField, Range(0.05f, 3f)] private float _windSpeed = 0.55f;

    [Tooltip("Fixed physics timestep. 1/120 is very stable.")]
    [SerializeField, Min(0.001f)] private float _fixedStep = 1f / 120f;

    [Tooltip("Max physics substeps per rendered frame (guards against frame spikes).")]
    [SerializeField, Range(1, 20)] private int _maxSubsteps = 8;

    [Tooltip("Cloth points faster than this are clamped (explosion guard).")]
    [SerializeField] private float _maxSpeed = 30f;

    [Tooltip("Scales the fold (wrinkle) intensity sent to the shader.")]
    [SerializeField, Range(0f, 2f)] private float _foldGain = 1f;

    [Header("Rendering")]
    [Tooltip("Material used to draw the cape. Leave empty to auto-create from the cape shader.")]
    [SerializeField] private Material _material;

    [Tooltip("Sorting layer name (must exist in the project).")]
    [SerializeField] private string _sortingLayerName = "Default";

    [Tooltip("Sorting order. Negative draws the cape behind the body.")]
    [SerializeField] private int _sortingOrder = -10;

    private struct Edge
    {
        public int A;
        public int B;
        public float Rest;
        public float Stiffness;
        public byte Type;
    }

    private Transform _resolvedBone;
    private int _cols;
    private int _rows;
    private int _count;
    private bool[] _pinned;
    private Vector2[] _pos;
    private Vector2[] _prev;
    private Vector2[] _restLocal;
    private float[] _rowWidth;
    private float[] _restH;
    private Edge[] _edges;
    private Vector2[] _anchor;
    private Vector2[] _anchorPrev;
    private float _simTime;
    private float _accumulator;
    private int[] _cellX;
    private int[] _cellY;
    private float _cellSize = 1f;
    private int[] _cellIdx;
    private int[] _cellStart;
    private int[] _cellNext;

    private Mesh _mesh;
    private MeshFilter _meshFilter;
    private MeshRenderer _meshRenderer;
    private Material _runtimeMaterial;
    private bool _initialized;

    private readonly List<Vector3> _vertices = new();
    private readonly List<Vector2> _uvs = new();
    private readonly List<Vector2> _foldData = new();
    private readonly List<int> _triangles = new();

    private void Awake()
    {
        _resolvedBone = ResolveBone();
        InitializeRendering();
        if (_resolvedBone == null)
            throw new System.InvalidOperationException(
                $"{name}: Cape2D requires a bone. Assign one to _bone or add a '{FallbackBoneName}' bone to the rig.");
        BuildGrid();
        ResetSimulation();
        BuildMeshTopology();
        WriteMesh();
        _initialized = true;
    }

    private void OnDisable()
    {
        _initialized = false;
        if (_runtimeMaterial != null)
        {
            if (Application.isPlaying)
                Destroy(_runtimeMaterial);
            else
                DestroyImmediate(_runtimeMaterial);
            _runtimeMaterial = null;
        }
    }

    private void OnDestroy()
    {
        if (_mesh != null && Application.isPlaying)
            Destroy(_mesh);
    }

    private Transform ResolveBone()
    {
        if (_bone != null)
            return _bone;
        Transform root = transform.root;
        if (root == null)
            return null;
        var all = root.GetComponentsInChildren<Transform>(true);
        for (int i = 0; i < all.Length; i++)
            if (all[i].name == FallbackBoneName)
                return all[i];
        return null;
    }

    private void InitializeRendering()
    {
        _meshFilter = GetComponent<MeshFilter>();
        _meshRenderer = GetComponent<MeshRenderer>();

        _mesh = new Mesh();
        _mesh.name = "Cape2D Mesh";
        _mesh.MarkDynamic();
        _meshFilter.sharedMesh = _mesh;

        if (_material != null)
            _runtimeMaterial = new Material(_material);
        else
        {
            Shader shader = Shader.Find(CapeShaderName);
            if (shader == null)
                throw new System.InvalidOperationException(
                    $"{name}: cape shader '{CapeShaderName}' not found. Import ProceduralCape.shader or assign a material.");
            _runtimeMaterial = new Material(shader);
        }

        _runtimeMaterial.SetColor(ColorId, _color);
        _meshRenderer.sharedMaterial = _runtimeMaterial;
        _meshRenderer.sortingLayerName = _sortingLayerName;
        _meshRenderer.sortingOrder = _sortingOrder;
    }

    private void BuildGrid()
    {
        _cols = Mathf.Max(2, _widthSegments + 1);
        _rows = Mathf.Max(2, _lengthSegments + 1);
        _count = _cols * _rows;

        _pinned = new bool[_count];
        _pos = new Vector2[_count];
        _prev = new Vector2[_count];
        _restLocal = new Vector2[_count];
        _rowWidth = new float[_rows];
        _restH = new float[_rows];
        _anchor = new Vector2[_cols];
        _anchorPrev = new Vector2[_cols];

        for (int r = 0; r < _rows; r++)
        {
            float v = _rows > 1 ? r / (float)(_rows - 1) : 0f;
            _rowWidth[r] = _width * Mathf.Lerp(_neckScale, 1f, Mathf.SmoothStep(0f, 1f, v));
            _restH[r] = _rowWidth[r] / (float)_widthSegments;
        }

        for (int r = 0; r < _rows; r++)
        {
            for (int c = 0; c < _cols; c++)
            {
                int idx = r * _cols + c;
                float u = _cols > 1 ? c / (float)(_cols - 1) : 0.5f;
                float v = _rows > 1 ? r / (float)(_rows - 1) : 0f;

                float theta = Mathf.Lerp(-_wrapArc, _wrapArc, u);
                float arcX = Mathf.Sin(theta) * _neckRadius;
                float arcY = -(1f - Mathf.Cos(theta)) * _neckRadius - _neckDip * Mathf.Sin(Mathf.PI * u);

                float hemX = (u - 0.5f) * _rowWidth[_rows - 1];
                float hemY = _length + _hemDip * Mathf.Sin(Mathf.PI * u);

                float x = Mathf.Lerp(arcX, hemX, v);
                float y = Mathf.Lerp(arcY, hemY, v);
                _restLocal[idx] = new Vector2(x, y);
                _pinned[idx] = r == 0;
            }
        }

        var edgeList = new List<Edge>(_cols * _rows * 4);
        for (int r = 0; r < _rows; r++)
        {
            for (int c = 0; c < _cols; c++)
            {
                int idx = r * _cols + c;
                if (c < _cols - 1)
                    edgeList.Add(new Edge { A = idx, B = idx + 1, Rest = Vector2.Distance(_restLocal[idx], _restLocal[idx + 1]), Stiffness = _stiffness, Type = 0 });
                if (r < _rows - 1)
                    edgeList.Add(new Edge { A = idx, B = idx + _cols, Rest = Vector2.Distance(_restLocal[idx], _restLocal[idx + _cols]), Stiffness = _stiffness, Type = 0 });
                if (r < _rows - 1 && c < _cols - 1)
                {
                    edgeList.Add(new Edge { A = idx, B = idx + _cols + 1, Rest = Vector2.Distance(_restLocal[idx], _restLocal[idx + _cols + 1]), Stiffness = _shearStiffness, Type = 1 });
                    edgeList.Add(new Edge { A = idx + 1, B = idx + _cols, Rest = Vector2.Distance(_restLocal[idx + 1], _restLocal[idx + _cols]), Stiffness = _shearStiffness, Type = 1 });
                }
                if (r < _rows - 2)
                    edgeList.Add(new Edge { A = idx, B = idx + 2 * _cols, Rest = Vector2.Distance(_restLocal[idx], _restLocal[idx + 2 * _cols]), Stiffness = _bendStiffness, Type = 2 });
                if (c < _cols - 2)
                    edgeList.Add(new Edge { A = idx, B = idx + 2, Rest = Vector2.Distance(_restLocal[idx], _restLocal[idx + 2]), Stiffness = _crossBendStiffness, Type = 3 });
            }
        }
        _edges = edgeList.ToArray();
    }

    private void ResetSimulation()
    {
        GetFrame(out Vector2 center, out Vector2 spread, out Vector2 hang);
        for (int i = 0; i < _count; i++)
        {
            _pos[i] = RestWorld(center, spread, hang, _restLocal[i]);
            _prev[i] = _pos[i];
        }
        UpdateAnchors();
        for (int c = 0; c < _cols; c++)
            _anchorPrev[c] = _anchor[c];
        _simTime = 0f;
        _accumulator = 0f;
    }

    private void GetFrame(out Vector2 center, out Vector2 spread, out Vector2 hang)
    {
        Vector3 bonePos = _resolvedBone != null ? _resolvedBone.position : transform.position;
        center = new Vector2(bonePos.x, bonePos.y) + _attachOffset;

        Vector2 boneDir = _resolvedBone != null
            ? (Vector2)_resolvedBone.TransformDirection(Vector3.right)
            : Vector2.up;
        if (boneDir.sqrMagnitude < 1e-6f)
            boneDir = Vector2.up;
        boneDir.Normalize();

        spread = new Vector2(boneDir.y, -boneDir.x);
        if (spread.sqrMagnitude < 1e-6f)
            spread = Vector2.right;
        spread.Normalize();

        hang = new Vector2(spread.x * _backLean, -1f);
        hang.Normalize();
    }

    private static Vector2 RestWorld(Vector2 center, Vector2 spread, Vector2 hang, Vector2 restLocal)
    {
        return center + spread * restLocal.x + hang * restLocal.y;
    }

    private void UpdateAnchors()
    {
        GetFrame(out Vector2 center, out Vector2 spread, out Vector2 hang);
        for (int c = 0; c < _cols; c++)
            _anchor[c] = RestWorld(center, spread, hang, _restLocal[c]);
    }

    private void LateUpdate()
    {
        if (!_initialized || _resolvedBone == null)
            return;

        UpdateAnchors();
        float dt = Mathf.Min(Time.deltaTime, _maxSubsteps * _fixedStep);
        _accumulator += dt;
        int steps = 0;
        while (_accumulator >= _fixedStep && steps < _maxSubsteps)
        {
            Step(_fixedStep);
            _accumulator -= _fixedStep;
            steps++;
        }
        if (steps >= _maxSubsteps)
            _accumulator = 0f;

        SelfCollide();

        WriteMesh();
    }

    private void Step(float dt)
    {
        float dt2 = dt * dt;
        float damp = _damping;
        Vector2 gravity = new Vector2(0f, -_gravity);
        float maxAnchorDisp = _maxAnchorSpeed * dt;

        for (int c = 0; c < _cols; c++)
        {
            int idx = c;
            Vector2 target = _anchor[c];
            Vector2 prevAnchor = _anchorPrev[c];
            Vector2 disp = target - prevAnchor;
            if (disp.sqrMagnitude > maxAnchorDisp * maxAnchorDisp)
                disp = disp.normalized * maxAnchorDisp;
            _prev[idx] = target - disp;
            _pos[idx] = target;
            _anchorPrev[c] = target;
        }

        for (int r = 1; r < _rows; r++)
        {
            for (int c = 0; c < _cols; c++)
            {
                int idx = r * _cols + c;
                Vector2 velocity = (_pos[idx] - _prev[idx]) * damp;
                Vector2 wind = ComputeWind(r, c);
                _prev[idx] = _pos[idx];
                Vector2 next = _pos[idx] + velocity + (gravity + wind) * dt2;
                Vector2 displacement = next - _pos[idx];
                float maxDisp = _maxSpeed * dt;
                if (displacement.sqrMagnitude > maxDisp * maxDisp)
                    displacement = displacement.normalized * maxDisp;
                _pos[idx] = _pos[idx] + displacement;
            }
        }

        for (int it = 0; it < _constraintIterations; it++)
            SolveConstraints();

        ClampStretch();

        CollideBody();

        _simTime += dt;
    }

    private void ClampStretch()
    {
        Edge[] edges = _edges;
        Vector2[] pos = _pos;
        bool[] pinned = _pinned;
        float maxRatio = _maxStretch;
        for (int e = 0; e < edges.Length; e++)
        {
            int a = edges[e].A;
            int b = edges[e].B;
            Vector2 delta = pos[b] - pos[a];
            float dist = delta.magnitude;
            float maxLen = edges[e].Rest * maxRatio;
            if (dist > maxLen && dist > 1e-6f)
            {
                Vector2 clamped = delta * (maxLen / dist);
                if (!pinned[a] && !pinned[b])
                {
                    Vector2 mid = (pos[a] + pos[b]) * 0.5f;
                    pos[a] = mid - clamped * 0.5f;
                    pos[b] = mid + clamped * 0.5f;
                }
                else if (pinned[a] && !pinned[b])
                {
                    pos[b] = pos[a] + clamped;
                }
                else if (!pinned[a])
                {
                    pos[a] = pos[b] - clamped;
                }
            }
        }
    }

    private void CollideBody()
    {
        if (_resolvedBone == null || _rows < 2)
            return;
        GetFrame(out Vector2 center, out Vector2 spread, out Vector2 hang);
        Vector2 backNormal = spread.normalized;
        float radius = _bodyRadius;
        Vector2 bodyTop = center - backNormal * radius;
        Vector2 bodyEnd = bodyTop + hang * _bodyLength;
        Vector2 bodyDir = bodyEnd - bodyTop;
        float bodyLenSq = bodyDir.sqrMagnitude;
        Vector2[] pos = _pos;
        bool[] pinned = _pinned;
        for (int i = 0; i < _count; i++)
        {
            if (pinned[i])
                continue;
            Vector2 p = pos[i];
            Vector2 toP = p - bodyTop;
            float t = bodyLenSq > 1e-8f ? Mathf.Clamp01(Vector2.Dot(toP, bodyDir) / bodyLenSq) : 0f;
            Vector2 closest = bodyTop + bodyDir * t;
            Vector2 normal = p - closest;
            float dist = normal.magnitude;
            if (dist < radius)
            {
                pos[i] = closest + backNormal * radius;
            }
        }
    }

    private void SelfCollide()
    {
        int edgeCount = _edges.Length;
        if (_cellX == null || _cellX.Length != edgeCount)
        {
            _cellX = new int[edgeCount];
            _cellY = new int[edgeCount];
            _cellIdx = new int[edgeCount];
            _cellNext = new int[edgeCount];
        }

        Vector2[] pos = _pos;
        bool[] pinned = _pinned;
        float thick = _thickness;

        float minX = float.MaxValue, maxX = float.MinValue;
        float minY = float.MaxValue, maxY = float.MinValue;
        for (int i = 0; i < _count; i++)
        {
            if (pos[i].x < minX) minX = pos[i].x;
            if (pos[i].x > maxX) maxX = pos[i].x;
            if (pos[i].y < minY) minY = pos[i].y;
            if (pos[i].y > maxY) maxY = pos[i].y;
        }
        float spanX = Mathf.Max(1e-4f, maxX - minX);
        float spanY = Mathf.Max(1e-4f, maxY - minY);
        _cellSize = Mathf.Max(thick * 3f, Mathf.Max(spanX, spanY) / 48f);

        int widthCells = Mathf.CeilToInt(spanX / _cellSize) + 1;
        int heightCells = Mathf.CeilToInt(spanY / _cellSize) + 1;
        int cellCount = widthCells * heightCells;
        if (_cellStart == null || _cellStart.Length < cellCount)
            _cellStart = new int[cellCount];

        for (int i = 0; i < cellCount; i++)
            _cellStart[i] = -1;

        int width = widthCells;
        int structural = 0;
        for (int e = 0; e < edgeCount; e++)
        {
            if (_edges[e].Type != 0)
                continue;
            int a = _edges[e].A;
            int b = _edges[e].B;
            float cx = (pos[a].x + pos[b].x) * 0.5f;
            float cy = (pos[a].y + pos[b].y) * 0.5f;
            int cellX = Mathf.Clamp(Mathf.FloorToInt((cx - minX) / _cellSize), 0, widthCells - 1);
            int cellY = Mathf.Clamp(Mathf.FloorToInt((cy - minY) / _cellSize), 0, heightCells - 1);
            int key = cellY * width + cellX;
            _cellX[structural] = cellX;
            _cellY[structural] = cellY;
            _cellIdx[structural] = e;
            _cellNext[structural] = _cellStart[key];
            _cellStart[key] = structural;
            structural++;
        }

        float thickSq = thick * thick;
        for (int i = 0; i < _count; i++)
        {
            if (pinned[i])
                continue;
            int ri = i / _cols;
            int ci = i % _cols;
            int cellX = Mathf.Clamp(Mathf.FloorToInt((pos[i].x - minX) / _cellSize), 0, widthCells - 1);
            int cellY = Mathf.Clamp(Mathf.FloorToInt((pos[i].y - minY) / _cellSize), 0, heightCells - 1);
            for (int dy = -1; dy <= 1; dy++)
            {
                int ny = cellY + dy;
                if (ny < 0 || ny >= heightCells)
                    continue;
                for (int dx = -1; dx <= 1; dx++)
                {
                    int nx = cellX + dx;
                    if (nx < 0 || nx >= widthCells)
                        continue;
                    int key = ny * width + nx;
                    for (int s = _cellStart[key]; s != -1; s = _cellNext[s])
                    {
                        int e = _cellIdx[s];
                        int a = _edges[e].A;
                        int b = _edges[e].B;
                        if (a == i || b == i)
                            continue;
                        int ra = a / _cols;
                        int ca = a % _cols;
                        int rb = b / _cols;
                        int cb = b % _cols;
                        if ((Mathf.Abs(ra - ri) <= 1 && Mathf.Abs(ca - ci) <= 1) ||
                            (Mathf.Abs(rb - ri) <= 1 && Mathf.Abs(cb - ci) <= 1))
                            continue;

                        Vector2 p = pos[i];
                        Vector2 pa = pos[a];
                        Vector2 pb = pos[b];
                        Vector2 ab = pb - pa;
                        float t = Mathf.Clamp01(Vector2.Dot(p - pa, ab) / Mathf.Max(1e-6f, ab.sqrMagnitude));
                        Vector2 closest = pa + ab * t;
                        Vector2 delta = p - closest;
                        float dSq = delta.sqrMagnitude;
                        if (dSq >= thickSq || dSq < 1e-8f)
                            continue;
                        float d = Mathf.Sqrt(dSq);
                        Vector2 normal = delta / d;
                        float push = (thick - d) * 0.5f;
                        pos[i] = p + normal * push;
                        float w1 = 1f - t;
                        float w2 = t;
                        if (!pinned[a])
                            pos[a] = pos[a] - normal * (push * w1 * 0.5f);
                        if (!pinned[b])
                            pos[b] = pos[b] - normal * (push * w2 * 0.5f);
                    }
                }
            }
        }
    }

    private Vector2 ComputeWind(int r, int c)
    {
        float phase = _simTime * _windSpeed * Mathf.PI * 2f;
        float u = _cols > 1 ? c / (float)(_cols - 1) : 0.5f;
        float v = _rows > 1 ? r / (float)(_rows - 1) : 0f;
        float gust = 0.5f + 0.5f * Mathf.Sin(phase + c * 0.9f + r * 0.35f);
        float gust2 = 0.5f + 0.5f * Mathf.Sin(phase * 1.37f + c * 2.3f + r * 0.6f);
        float flowFactor = 0.3f + 0.7f * v;
        return new Vector2(_windStrength * (gust * 0.7f + gust2 * 0.3f) * flowFactor,
                           _windStrength * 0.2f * (gust2 - 0.5f) * flowFactor);
    }

    private void SolveConstraints()
    {
        Edge[] edges = _edges;
        Vector2[] pos = _pos;
        bool[] pinned = _pinned;
        for (int e = 0; e < edges.Length; e++)
        {
            int a = edges[e].A;
            int b = edges[e].B;
            Vector2 delta = pos[b] - pos[a];
            float dist = delta.magnitude;
            if (dist < 1e-6f)
                continue;
            float diff = (dist - edges[e].Rest) / dist;
            Vector2 correction = delta * (diff * 0.5f * edges[e].Stiffness);
            if (!pinned[a])
                pos[a] += correction;
            if (!pinned[b])
                pos[b] -= correction;
        }
    }

    private void BuildMeshTopology()
    {
        _vertices.Clear();
        _uvs.Clear();
        _foldData.Clear();
        _triangles.Clear();
        _vertices.Capacity = _count;
        _uvs.Capacity = _count;
        _foldData.Capacity = _count;

        for (int r = 0; r < _rows; r++)
        {
            for (int c = 0; c < _cols; c++)
            {
                float u = _cols > 1 ? c / (float)(_cols - 1) : 0.5f;
                float v = _rows > 1 ? r / (float)(_rows - 1) : 0f;
                _uvs.Add(new Vector2(u, v));
                _foldData.Add(Vector2.zero);
            }
        }

        for (int r = 0; r < _rows - 1; r++)
        {
            for (int c = 0; c < _cols - 1; c++)
            {
                int i0 = r * _cols + c;
                int i1 = i0 + 1;
                int i2 = i0 + _cols;
                int i3 = i2 + 1;
                _triangles.Add(i0);
                _triangles.Add(i2);
                _triangles.Add(i1);
                _triangles.Add(i1);
                _triangles.Add(i2);
                _triangles.Add(i3);
            }
        }

        _mesh.SetVertices(new Vector3[_count]);
        _mesh.SetUVs(0, _uvs);
        _mesh.SetUVs(1, _foldData);
        _mesh.SetTriangles(_triangles, 0);
    }

    private void WriteMesh()
    {
        if (_vertices.Count != _count)
        {
            _vertices.Clear();
            _vertices.Capacity = _count;
            for (int i = 0; i < _count; i++)
                _vertices.Add(Vector3.zero);
        }

        for (int i = 0; i < _count; i++)
        {
            Vector2 world = _pos[i];
            Vector3 local = transform.InverseTransformPoint(new Vector3(world.x, world.y, 0f));
            _vertices[i] = local;
        }

        for (int i = 0; i < _count; i++)
        {
            int r = i / _cols;
            int c = i % _cols;
            float compression = 0f;
            if (c > 0)
            {
                float d = Vector2.Distance(_pos[i], _pos[i - 1]);
                compression = Mathf.Clamp01((1f - d / _restH[r]) * 2f);
            }
            else if (c < _cols - 1)
            {
                float d = Vector2.Distance(_pos[i], _pos[i + 1]);
                compression = Mathf.Clamp01((1f - d / _restH[r]) * 2f);
            }
            compression *= _foldGain;

            float speed = (_pos[i] - _prev[i]).magnitude / _fixedStep;
            float flow = Mathf.Clamp01(speed / 6f);
            _foldData[i] = new Vector2(compression, flow);
        }

        _mesh.SetVertices(_vertices);
        _mesh.SetUVs(1, _foldData);
        _mesh.RecalculateBounds();
    }

#if UNITY_EDITOR
    private void OnValidate()
    {
        if (Application.isPlaying)
            return;
        if (GetComponent<MeshFilter>() == null)
            return;
        _resolvedBone = ResolveBone();
        if (_resolvedBone == null)
            return;
        if (_mesh == null || _meshFilter == null || _meshRenderer == null)
            InitializeRendering();
        BuildGrid();
        ResetSimulation();
        if (_mesh != null && _meshFilter != null && _meshRenderer != null)
        {
            BuildMeshTopology();
            WriteMesh();
            _meshRenderer.sharedMaterial = _runtimeMaterial != null ? _runtimeMaterial : _material;
            _meshRenderer.sortingLayerName = _sortingLayerName;
            _meshRenderer.sortingOrder = _sortingOrder;
        }
    }

    private void OnDrawGizmosSelected()
    {
        if (!Application.isPlaying || _pos == null)
            return;
        Gizmos.color = new Color(0.6f, 1f, 0.7f, 0.5f);
        for (int e = 0; e < _edges.Length; e++)
        {
            Gizmos.DrawLine(_pos[_edges[e].A], _pos[_edges[e].B]);
        }
    }
#endif
}
