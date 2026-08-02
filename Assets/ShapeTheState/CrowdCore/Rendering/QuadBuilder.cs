using UnityEngine;

namespace SolarHarmony.Crowd2D;

public class QuadBuilder(int maxQuads)
{
    private readonly Vector3[] _vertices = new Vector3[maxQuads * 4];
    private readonly Vector2[] _uvs = new Vector2[maxQuads * 4];
    private readonly Vector2[] _flags = new Vector2[maxQuads * 4];
    private readonly Vector2[] _localUvs = new Vector2[maxQuads * 4];
    private readonly Color[] _colors = new Color[maxQuads * 4];
    private readonly int[] _indices = new int[maxQuads * 6];

    private int _vertexCount;
    private int _indexCount;

    public int TotalQuads => _vertexCount / 4;

    public int AddQuad(
        Vector3 center,
        float halfWidth,
        float halfHeight,
        Vector2 uvMin,
        Vector2 uvMax,
        Vector2 flags,
        bool mirrorX = false,
        float alpha = 1f)
    {
        if (_vertexCount + 4 > _vertices.Length)
            return -1;

        float uLeft  = mirrorX ? uvMax.x : uvMin.x;
        float uRight = mirrorX ? uvMin.x : uvMax.x;

        int v = _vertexCount;

        float fullHeight = halfHeight * 2f;

        _vertices[v + 0] = new Vector3(center.x - halfWidth, center.y, 0);
        _vertices[v + 1] = new Vector3(center.x + halfWidth, center.y, 0);
        _vertices[v + 2] = new Vector3(center.x + halfWidth, center.y + fullHeight, 0);
        _vertices[v + 3] = new Vector3(center.x - halfWidth, center.y + fullHeight, 0);

        _uvs[v + 0] = new Vector2(uLeft, uvMin.y);
        _uvs[v + 1] = new Vector2(uRight, uvMin.y);
        _uvs[v + 2] = new Vector2(uRight, uvMax.y);
        _uvs[v + 3] = new Vector2(uLeft, uvMax.y);

        _flags[v + 0] = flags;
        _flags[v + 1] = flags;
        _flags[v + 2] = flags;
        _flags[v + 3] = flags;

        _localUvs[v + 0] = new Vector2(0, 0);
        _localUvs[v + 1] = new Vector2(1, 0);
        _localUvs[v + 2] = new Vector2(1, 1);
        _localUvs[v + 3] = new Vector2(0, 1);

        var color = new Color(1f, 1f, 1f, alpha);
        _colors[v + 0] = color;
        _colors[v + 1] = color;
        _colors[v + 2] = color;
        _colors[v + 3] = color;

        int t = _indexCount;
        _indices[t + 0] = v + 0;
        _indices[t + 1] = v + 2;
        _indices[t + 2] = v + 1;
        _indices[t + 3] = v + 0;
        _indices[t + 4] = v + 3;
        _indices[t + 5] = v + 2;

        _vertexCount += 4;
        _indexCount  += 6;

        return TotalQuads - 1;
    }

    public void Clear()
    {
        _vertexCount = 0;
        _indexCount  = 0;
    }

    public void ApplyToMesh(Mesh mesh, Bounds bounds)
    {
        if (_vertexCount == 0)
        {
            mesh.Clear();
            mesh.bounds = bounds;
            return;
        }

        mesh.Clear();
        mesh.SetVertices(_vertices, 0, _vertexCount);
        mesh.SetUVs(0, _uvs, 0, _vertexCount);
        mesh.SetUVs(1, _flags, 0, _vertexCount);
        mesh.SetUVs(2, _localUvs, 0, _vertexCount);
        mesh.SetColors(_colors, 0, _vertexCount);
        mesh.SetIndices(_indices, 0, _indexCount, MeshTopology.Triangles, 0);
        mesh.bounds = bounds;
    }
}