using System.Collections.Generic;
using ShapeTheState.Crowd;
using UnityEditor;
using UnityEngine;
using UnityEngine.Splines;

namespace ShapeTheState.CrowdCore.Editor;

[InitializeOnLoad]
public static class SplineRoleSceneTool
{
    private const float HoverThreshold = 1.5f;
    private const int PlazaSampleCount = 48;

    private static (SplineContainer container, int splineIndex)? _hoveredSpline;

    static SplineRoleSceneTool()
    {
        SceneView.duringSceneGui += OnSceneGUI;
    }

    private static void OnSceneGUI(SceneView sceneView)
    {
        var e = Event.current;
        if (e == null)
            return;

        var containers = new List<SplineContainer>();
        var networks = new List<RoadNetwork>();
        foreach (var c in Object.FindObjectsByType<SplineContainer>(FindObjectsSortMode.None))
        {
            var rn = c.GetComponent<RoadNetwork>();
            if (rn != null)
            {
                containers.Add(c);
                networks.Add(rn);
            }
        }
        if (containers.Count == 0)
            return;

        if (e.type == EventType.Repaint || e.type == EventType.MouseMove)
        {
            var mouseWorld = GetMouseWorldPosition(e);
            _hoveredSpline = null;

            for (int ci = 0; ci < containers.Count; ci++)
                DrawContainer(containers[ci], networks[ci], mouseWorld, e);
        }

        if (e.type == EventType.MouseMove)
            SceneView.RepaintAll();
    }

    private static void DrawContainer(SplineContainer container, RoadNetwork network, Vector2 mouseWorld, Event e)
    {
        var t = container.transform;

        for (int si = 0; si < container.Splines.Count; si++)
        {
            var points = SampleSpline(container, si, t);
            bool isPlaza = network.IsPlaza(si);
            bool hover = _hoveredSpline == null && e.type == EventType.MouseMove
                && IsMouseNearSpline(mouseWorld, points, HoverThreshold);

            DrawSplineOutline(points, isPlaza, hover);

            if (network.ShowIndices)
            {
                var labelPos = container[si].Closed
                    ? ComputeCenter(points)
                    : points[0];
                DrawSplineIndex(labelPos, si);
            }

            if (hover)
                _hoveredSpline = (container, si);
        }
    }

    private static Vector3 ComputeCenter(List<Vector3> points)
    {
        var c = Vector3.zero;
        for (int i = 0; i < points.Count; i++)
            c += points[i];
        return c / points.Count;
    }

    private static List<Vector3> SampleSpline(SplineContainer container, int si, Transform t)
    {
        var spline = container[si];
        int samples = Mathf.Max(PlazaSampleCount, Mathf.RoundToInt(spline.GetLength() * 2f));
        var points = new List<Vector3>(samples);
        for (int i = 0; i < samples; i++)
        {
            float tt = i / (float)(samples - 1);
            points.Add(t.TransformPoint(container[si].EvaluatePosition(tt)));
        }
        return points;
    }

    private static void DrawSplineIndex(Vector3 at, int index)
    {
        var style = new GUIStyle(EditorStyles.label)
        {
            normal = { textColor = Color.green },
            fontSize = 13,
            fontStyle = FontStyle.Bold,
        };
        Handles.Label(at, $"[{index}]", style);
    }

    private static void DrawSplineOutline(List<Vector3> points, bool isPlaza, bool isHovered)
    {
        if (!isPlaza || points.Count < 3)
            return;

        Handles.color = new Color(0.35f, 0.35f, 0.35f, isHovered ? 0.22f : 0.10f);
        try { Handles.DrawAAConvexPolygon(points.ToArray()); } catch { }
    }

    private static bool IsMouseNearSpline(Vector2 m, List<Vector3> pts, float thresh)
    {
        for (int i = 0; i < pts.Count - 1; i++)
        {
            var a = new Vector2(pts[i].x, pts[i].y);
            var b = new Vector2(pts[i + 1].x, pts[i + 1].y);
            if (HandleUtility.DistancePointLine(m, a, b) < thresh)
                return true;
        }
        return false;
    }

    private static Vector2 GetMouseWorldPosition(Event e)
    {
        var ray = HandleUtility.GUIPointToWorldRay(e.mousePosition);
        float t = -ray.origin.z / ray.direction.z;
        var w = ray.origin + ray.direction * t;
        return new Vector2(w.x, w.y);
    }
}
