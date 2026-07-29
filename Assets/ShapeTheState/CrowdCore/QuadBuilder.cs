using System.Collections.Generic;
using UnityEngine;

namespace ShapeTheState.Crowd;

public class QuadBuilder
{
    private readonly List<Vector3> _vertices = new();
    private readonly List<Vector2> _uvs = new();
    private readonly List<Vector2> _flags = new();
    private readonly List<Vector2> _localUvs = new();
    private readonly List<int> _indices = new();

    public int TotalQuads => _vertices.Count / 4;

    public int AddQuad(
        Vector3 center,
        float halfWidth,
        float halfHeight,
        Vector2 uvMin,
        Vector2 uvMax,
        Vector2 flags,
        bool mirrorX = false)
    {
        float uLeft  = mirrorX ? uvMax.x : uvMin.x;
        float uRight = mirrorX ? uvMin.x : uvMax.x;

        int v = _vertices.Count;

        _vertices.Add(new Vector3(center.x - halfWidth, center.y - halfHeight, 0));
        _vertices.Add(new Vector3(center.x + halfWidth, center.y - halfHeight, 0));
        _vertices.Add(new Vector3(center.x + halfWidth, center.y + halfHeight, 0));
        _vertices.Add(new Vector3(center.x - halfWidth, center.y + halfHeight, 0));

        _uvs.Add(new Vector2(uLeft, uvMin.y));
        _uvs.Add(new Vector2(uRight, uvMin.y));
        _uvs.Add(new Vector2(uRight, uvMax.y));
        _uvs.Add(new Vector2(uLeft, uvMax.y));

        _flags.Add(flags);
        _flags.Add(flags);
        _flags.Add(flags);
        _flags.Add(flags);

        _localUvs.Add(new Vector2(0, 0));
        _localUvs.Add(new Vector2(1, 0));
        _localUvs.Add(new Vector2(1, 1));
        _localUvs.Add(new Vector2(0, 1));

        _indices.Add(v + 0);
        _indices.Add(v + 2);
        _indices.Add(v + 1);
        _indices.Add(v + 0);
        _indices.Add(v + 3);
        _indices.Add(v + 2);

        return TotalQuads - 1;
    }

    public void Clear()
    {
        _vertices.Clear();
        _uvs.Clear();
        _flags.Clear();
        _localUvs.Clear();
        _indices.Clear();
    }

    public void ApplyToMesh(Mesh mesh, Bounds bounds)
    {
        if (_vertices.Count == 0)
        {
            mesh.Clear();
            mesh.bounds = bounds;
            return;
        }

        mesh.Clear();
        mesh.SetVertices(_vertices);
        mesh.SetUVs(0, _uvs);
        mesh.SetUVs(1, _flags);
        mesh.SetUVs(2, _localUvs);
        mesh.SetIndices(_indices, MeshTopology.Triangles, 0);
        mesh.bounds = bounds;
    }
}
