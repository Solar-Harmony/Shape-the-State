using System;
using SolarHarmony.Crowd2D;
using UnityEngine;
using UnityEngine.Scripting.APIUpdating;
using Zenject;

namespace ShapeTheState.Gameplay;

[Serializable]
[MovedFrom(false, "ShapeTheState.Gameplay.World.Crowd")]
public class RoadRenderingModuleConfig : CrowdModule
{
    public Material RoadMaterial;
    [Min(0f)] public float RoadWidth = 0.4f;
    public Color RoadColor = new(0.25f, 0.22f, 0.18f);
    [SortingLayerID] public int SortingLayerID;
    public int OrderInLayer;

    public override string DisplayName => "Road Rendering";

    public override Type[] DependsOn => new[] { typeof(CrowdSplinePathModuleConfig), typeof(DepthScaleModuleConfig) };
}

public class RoadRenderingModule : CrowdModuleService<RoadRenderingModuleConfig>
{
    [Inject] private IDepthScaleService _depthScaleService;

    private GameObject _roadObject;
    private MeshFilter _meshFilter;
    private MeshRenderer _meshRenderer;
    private Mesh _mesh;

    protected override void OnInitialize(CrowdContext ctx, RoadRenderingModuleConfig config)
    {
        if (!ctx.TryGet<TopologicalRoadGraphData>(out var graph) || graph.EdgeCount == 0)
            return;

        var parent = ctx.MeshRenderer != null ? ctx.MeshRenderer.gameObject : null;
        _roadObject = new GameObject("RoadMesh");
        if (parent != null)
            _roadObject.transform.SetParent(parent.transform, false);

        _meshFilter = _roadObject.AddComponent<MeshFilter>();
        _meshRenderer = _roadObject.AddComponent<MeshRenderer>();

        _mesh = new Mesh { name = "RoadMesh" };
        _mesh.MarkDynamic();

        BuildRoadMesh(graph, config);

        _meshFilter.sharedMesh = _mesh;

        _meshRenderer.sharedMaterial = config.RoadMaterial;
        _meshRenderer.sortingLayerID = config.SortingLayerID;
        _meshRenderer.sortingOrder = config.OrderInLayer;
    }

    private void BuildRoadMesh(TopologicalRoadGraphData graph, RoadRenderingModuleConfig config)
    {
        float baseHalfWidth = config.RoadWidth * 0.5f;
        int edgeCount = graph.EdgeCount;
        int samplesPerEdge = graph.EdgeSampleCount.Length > 0 ? graph.EdgeSampleCount[0] : 256;
        int vertsPerEdge = samplesPerEdge * 2;
        int totalVerts = edgeCount * vertsPerEdge;
        int totalTris = edgeCount * (samplesPerEdge - 1) * 6;

        float roadYMin = float.MaxValue;
        float roadYMax = float.MinValue;
        for (int e = 0; e < edgeCount; e++)
        {
            int off = graph.EdgeSampleOffset[e];
            int cnt = graph.EdgeSampleCount[e];
            for (int s = 0; s < cnt; s++)
            {
                float y = graph.AllSamples[off + s].y;
                roadYMin = Mathf.Min(roadYMin, y);
                roadYMax = Mathf.Max(roadYMax, y);
            }
        }
        float roadYSpan = Mathf.Max(0.0001f, roadYMax - roadYMin);

        var vertices = new Vector3[totalVerts];
        var colors = new Color[totalVerts];
        var triangles = new int[totalTris];
        var uvs = new Vector2[totalVerts];

        for (int e = 0; e < edgeCount; e++)
        {
            int offset = graph.EdgeSampleOffset[e];
            int cnt = graph.EdgeSampleCount[e];
            int baseVert = e * vertsPerEdge;

            for (int s = 0; s < cnt; s++)
            {
                var sample = (Vector2)graph.AllSamples[offset + s].xy;
                float yNorm = Mathf.Clamp01((sample.y - roadYMin) / roadYSpan);
                float depthScale = Mathf.Lerp(_depthScaleService.ScaleAtBottom, _depthScaleService.ScaleAtTop, yNorm);
                float halfWidth = baseHalfWidth * depthScale;

                Vector2 forward;
                if (s < cnt - 1)
                {
                    var next = (Vector2)graph.AllSamples[offset + s + 1].xy;
                    forward = next - sample;
                }
                else if (s > 0)
                {
                    var prev = (Vector2)graph.AllSamples[offset + s - 1].xy;
                    forward = sample - prev;
                }
                else
                {
                    forward = Vector2.right;
                }

                float fLen = forward.magnitude;
                Vector2 perp = fLen > 1e-6f
                    ? new Vector2(-forward.y, forward.x) / fLen
                    : Vector2.up;

                Vector2 left = sample - perp * halfWidth;
                Vector2 right = sample + perp * halfWidth;

                int vi = baseVert + s * 2;
                vertices[vi] = left;
                vertices[vi + 1] = right;
                colors[vi] = config.RoadColor;
                colors[vi + 1] = config.RoadColor;
                uvs[vi] = new Vector2(s / (float)(cnt - 1), 0f);
                uvs[vi + 1] = new Vector2(s / (float)(cnt - 1), 1f);
            }

            int triBase = e * (cnt - 1) * 6;
            for (int s = 0; s < cnt - 1; s++)
            {
                int v0 = baseVert + s * 2;
                int v1 = v0 + 1;
                int v2 = v0 + 2;
                int v3 = v0 + 3;

                int t = triBase + s * 6;
                triangles[t] = v0;
                triangles[t + 1] = v2;
                triangles[t + 2] = v1;
                triangles[t + 3] = v1;
                triangles[t + 4] = v2;
                triangles[t + 5] = v3;
            }
        }

        _mesh.vertices = vertices;
        _mesh.colors = colors;
        _mesh.triangles = triangles;
        _mesh.uv = uvs;
        _mesh.RecalculateNormals();
    }

    protected override void OnDispose(CrowdContext ctx, RoadRenderingModuleConfig config)
    {
        if (_mesh != null)
            UnityEngine.Object.Destroy(_mesh);
        if (_roadObject != null)
            UnityEngine.Object.Destroy(_roadObject);

        _mesh = null;
        _roadObject = null;
        _meshFilter = null;
        _meshRenderer = null;
    }
}
