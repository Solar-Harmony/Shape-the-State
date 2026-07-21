using System.Collections.Generic;
using Unity.Mathematics;
using UnityEngine;
using UnityEngine.Splines;
using Random = UnityEngine.Random;

namespace ShapeTheState.Gameplay.World.Crowd;

// Samples a spline into a world-space 2D polygon and answers containment / random-point
// queries. Used to constrain where crowd sprites are allowed to wander.
public class CrowdSplineArea
{
    private readonly SplineContainer _container;
    private readonly int _sampleCount;
    private readonly List<Vector2> _polygon = new();

    private Rect _bounds;

    public Rect Bounds => _bounds;
    public bool IsValid => _polygon.Count >= 3;
    public int PointCount => _polygon.Count;

    public Vector2 GetPoint(int index) => _polygon[index];

    public CrowdSplineArea(SplineContainer container, int sampleCount)
    {
        _container = container;
        _sampleCount = Mathf.Max(8, sampleCount);
        Rebuild();
    }

    // Re-samples the spline. Call again if the spline is edited at runtime.
    public void Rebuild()
    {
        _polygon.Clear();

        if (_container == null || _container.Spline == null || _container.Spline.Count < 2)
            return;

        float minX = float.MaxValue, maxX = float.MinValue;
        float minY = float.MaxValue, maxY = float.MinValue;

        for (int i = 0; i < _sampleCount; i++)
        {
            float t = i / (float)_sampleCount;
            float3 world = _container.EvaluatePosition(t);
            var p = new Vector2(world.x, world.y);
            _polygon.Add(p);

            minX = Mathf.Min(minX, p.x);
            maxX = Mathf.Max(maxX, p.x);
            minY = Mathf.Min(minY, p.y);
            maxY = Mathf.Max(maxY, p.y);
        }

        _bounds = Rect.MinMaxRect(minX, minY, maxX, maxY);
    }

    // Ray-casting point-in-polygon test on the XY plane.
    public bool Contains(Vector2 point)
    {
        if (!IsValid || !_bounds.Contains(point))
            return false;

        bool inside = false;
        int count = _polygon.Count;
        for (int i = 0, j = count - 1; i < count; j = i++)
        {
            Vector2 a = _polygon[i];
            Vector2 b = _polygon[j];

            bool crosses = (a.y > point.y) != (b.y > point.y);
            if (crosses)
            {
                float xCross = (b.x - a.x) * (point.y - a.y) / (b.y - a.y) + a.x;
                if (point.x < xCross)
                    inside = !inside;
            }
        }

        return inside;
    }

    // Rejection-samples a random point inside the polygon. Falls back to the bounds
    // centre if the polygon is too thin to hit within the attempt budget.
    // topBias > 0 skews the vertical distribution toward the top of the area
    // (0 = uniform); rejection sampling preserves that bias within the polygon.
    public Vector2 RandomPointInside(float topBias = 0f, int maxAttempts = 24)
    {
        if (!IsValid)
            return _bounds.center;

        float exponent = 1f / (1f + Mathf.Max(0f, topBias));

        for (int i = 0; i < maxAttempts; i++)
        {
            float ty = Mathf.Pow(Random.value, exponent);
            var candidate = new Vector2(
                Random.Range(_bounds.xMin, _bounds.xMax),
                Mathf.Lerp(_bounds.yMin, _bounds.yMax, ty));

            if (Contains(candidate))
                return candidate;
        }

        return _bounds.center;
    }

    // Draws the sampled polygon for debugging in the editor.
    public void DrawGizmos()
    {
        if (!IsValid)
            return;

        for (int i = 0; i < _polygon.Count; i++)
        {
            Vector2 a = _polygon[i];
            Vector2 b = _polygon[(i + 1) % _polygon.Count];
            Gizmos.DrawLine(a, b);
        }
    }
}
