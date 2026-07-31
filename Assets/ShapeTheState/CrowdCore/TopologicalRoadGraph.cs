using System;
using System.Collections.Generic;
using Unity.Collections;
using Unity.Mathematics;
using UnityEngine;
using UnityEngine.Splines;

namespace ShapeTheState.Crowd;

public class TopologicalRoadGraph
{
    private const string SplineRoleKey = "SplineRole";
    private const float NodeMergeDistance = 0.01f;
    private const int ArcSampleResolution = 256;

    public int NodeCount { get; private set; }
    public int EdgeCount { get; private set; }
    public SplineContainer SplineContainer { get; private set; }
    public readonly List<Vector2> NodePositions = new();
    public readonly List<(int nodeA, int nodeB, int splineIndex, float tStart, float tEnd, bool isPlaza)> Edges = new();

    public TopologicalRoadGraph(SplineContainer container)
    {
        SplineContainer = container;
        if (container == null || container.Splines.Count == 0)
            return;

        Debug.Log($"[TopologicalRoadGraph] Building from '{container.name}' ({container.Splines.Count} splines, {container.KnotLinkCollection.Count} knot links)");

        var rawNodes = CollectNodes(container);
        MergeNodes(rawNodes, container.transform);
        BuildEdges(container);

        Debug.Log($"[TopologicalRoadGraph] Built {NodeCount} nodes, {EdgeCount} edges");

        if (NodeCount > 0)
        {
            var first = NodePositions[0];
            var last = NodePositions[NodeCount - 1];
            Debug.Log($"[TopologicalRoadGraph] Node[0]=({first.x:F2},{first.y:F2}), Node[{NodeCount - 1}]=({last.x:F2},{last.y:F2}), " +
                $"Splines={container.Splines.Count}, KnotLinks={container.KnotLinkCollection.Count}");
        }
    }

    public void WriteToData(TopologicalRoadGraphData data)
    {
        data.SplineContainer = SplineContainer;
        data.NodeCount = NodeCount;
        data.EdgeCount = EdgeCount;

        for (int i = 0; i < NodeCount; i++)
            data.NodePositions[i] = NodePositions[i];

        for (int i = 0; i < EdgeCount; i++)
        {
            var (nodeA, nodeB, splineIndex, tStart, tEnd, isPlaza) = Edges[i];
            data.EdgeNodeA[i] = nodeA;
            data.EdgeNodeB[i] = nodeB;
            data.EdgeType[i] = isPlaza ? BehaviorType.Plaza : BehaviorType.Wander;
            data.EdgeSampleOffset[i] = i * ArcSampleResolution;
            data.EdgeSampleCount[i] = ArcSampleResolution;
        }

        for (int i = 0; i < EdgeCount; i++)
        {
            var (_, _, splineIndex, tStart, tEnd, _) = Edges[i];
            ArcLengthTable.Build(SplineContainer, splineIndex, tStart, tEnd, out var samples, out _, ArcSampleResolution);

            int offset = data.EdgeSampleOffset[i];
            for (int j = 0; j < samples.Length; j++)
                data.AllSamples[offset + j] = samples[j];

            float arcLen = 0f;
            for (int j = 1; j < samples.Length; j++)
                arcLen += math.distance(samples[j - 1].xy, samples[j].xy);
            data.EdgeLength[i] = arcLen > 1e-6f ? arcLen : 1f;

            samples.Dispose();
        }

        var degreeAccum = new List<int>(NodeCount + 1);
        degreeAccum.Add(0);
        for (int i = 0; i < NodeCount; i++)
        {
            int deg = 0;
            for (int e = 0; e < EdgeCount; e++)
            {
                if (Edges[e].nodeA == i || Edges[e].nodeB == i)
                    deg++;
            }
            degreeAccum.Add(degreeAccum[i] + deg);
        }

        int totalIncident = degreeAccum[NodeCount];
        for (int i = 0; i < NodeCount; i++)
        {
            data.NodeEdgeOffset[i] = degreeAccum[i];
            data.NodeEdgeCount[i] = degreeAccum[i + 1] - degreeAccum[i];
        }

        var fillCounts = new int[NodeCount];
        for (int e = 0; e < EdgeCount; e++)
        {
            int na = Edges[e].nodeA;
            int nb = Edges[e].nodeB;
            data.NodeEdges[degreeAccum[na] + fillCounts[na]++] = e;
            data.NodeEdges[degreeAccum[nb] + fillCounts[nb]++] = e;
        }
    }

    private List<RawNode> CollectNodes(SplineContainer container)
    {
        var nodes = new List<RawNode>();

        for (int si = 0; si < container.Splines.Count; si++)
        {
            var spline = container[si];

            var p0 = container.transform.TransformPoint(spline[0].Position);
            var pLast = container.transform.TransformPoint(spline[^1].Position);

            float t0 = ResolveTForPoint(spline, spline[0].Position, 500);
            float t1 = ResolveTForPoint(spline, spline[^1].Position, 500);

            if (spline.Closed && Vector3.Distance(p0, pLast) < 0.001f)
            {
                nodes.Add(new RawNode(new Vector2(p0.x, p0.y), si, t0, false));
            }
            else
            {
                nodes.Add(new RawNode(new Vector2(p0.x, p0.y), si, t0, false));
                nodes.Add(new RawNode(new Vector2(pLast.x, pLast.y), si, t1, false));
            }
        }

        for (int si = 0; si < container.Splines.Count; si++)
        {
            var spline = container[si];
            for (int ki = 0; ki < spline.Count; ki++)
            {
                var knotIndex = new SplineKnotIndex(si, ki);
                if (!container.KnotLinkCollection.TryGetKnotLinks(knotIndex, out var linkedKnots))
                    continue;

                var pos = container.transform.TransformPoint(spline[ki].Position);
                float t = ResolveTForPoint(spline, spline[ki].Position, 500);
                nodes.Add(new RawNode(new Vector2(pos.x, pos.y), si, t, true));

                foreach (var linked in linkedKnots)
                {
                    var linkedSpline = container[linked.Spline];
                    var linkedPos = container.transform.TransformPoint(linkedSpline[linked.Knot].Position);
                    float linkedT = ResolveTForPoint(linkedSpline, linkedSpline[linked.Knot].Position, 500);
                    nodes.Add(new RawNode(new Vector2(linkedPos.x, linkedPos.y), linked.Spline, linkedT, true));
                }
            }
        }

        return nodes;
    }

    private void MergeNodes(List<RawNode> rawNodes, Transform transform)
    {
        NodePositions.Clear();

        float mergeThreshold = NodeMergeDistance * Mathf.Max(transform.lossyScale.x, transform.lossyScale.y);

        var merged = new bool[rawNodes.Count];
        var perSplineNodes = new Dictionary<int, List<(Vector2 pos, float t)>>();

        for (int i = 0; i < rawNodes.Count; i++)
        {
            if (merged[i]) continue;

            var group = new List<int> { i };
            merged[i] = true;

            for (int j = i + 1; j < rawNodes.Count; j++)
            {
                if (merged[j]) continue;
                if (Vector2.Distance(rawNodes[i].pos, rawNodes[j].pos) <= mergeThreshold)
                {
                    group.Add(j);
                    merged[j] = true;
                }
            }

            Vector2 avgPos = Vector2.zero;
            foreach (int g in group)
                avgPos += rawNodes[g].pos;
            avgPos /= group.Count;

            int nodeIdx = NodePositions.Count;
            NodePositions.Add(avgPos);

            foreach (int g in group)
            {
                var rn = rawNodes[g];
                if (!perSplineNodes.ContainsKey(rn.splineIndex))
                    perSplineNodes[rn.splineIndex] = new List<(Vector2, float)>();

                perSplineNodes[rn.splineIndex].Add((avgPos, rn.t));
            }
        }

        NodeCount = NodePositions.Count;
        _perSplineNodes = perSplineNodes;
    }

    private Dictionary<int, List<(Vector2 pos, float t)>> _perSplineNodes;

    private void BuildEdges(SplineContainer container)
    {
        Edges.Clear();

        for (int si = 0; si < container.Splines.Count; si++)
        {
            if (!_perSplineNodes.TryGetValue(si, out var splineNodes))
                continue;

            splineNodes.Sort((a, b) => a.t.CompareTo(b.t));

            var spline = container[si];
            bool isPlaza = IsPlazaSpline(spline);

            if (splineNodes.Count == 1 && spline.Closed)
            {
                int node = NodePositions.IndexOf(splineNodes[0].pos);
                Edges.Add((node, node, si, 0f, 1f, isPlaza));
                continue;
            }

            if (splineNodes.Count < 2)
                continue;

            for (int n = 0; n < splineNodes.Count - 1; n++)
            {
                int nodeA = NodePositions.IndexOf(splineNodes[n].pos);
                int nodeB = NodePositions.IndexOf(splineNodes[n + 1].pos);
                if (nodeA == nodeB) continue;

                float tA = splineNodes[n].t;
                float tB = splineNodes[n + 1].t;

                Edges.Add((nodeA, nodeB, si, tA, tB, isPlaza));
            }

            if (spline.Closed && splineNodes.Count >= 2)
            {
                int nodeA = NodePositions.IndexOf(splineNodes[^1].pos);
                int nodeB = NodePositions.IndexOf(splineNodes[0].pos);
                if (nodeA != nodeB)
                {
                    float tA = splineNodes[^1].t;
                    float tB = 1f;
                    Edges.Add((nodeA, nodeB, si, tA, tB, isPlaza));
                }
            }
        }

        EdgeCount = Edges.Count;
    }

    private static bool IsPlazaSpline(Spline spline)
    {
        var keys = spline.GetIntDataKeys();
        foreach (var key in keys)
        {
            if (key == SplineRoleKey)
                return true;
        }
        return false;
    }

    private static float ResolveTForPoint(Spline spline, Vector3 localPoint, int sampleCount)
    {
        float bestT = 0f;
        float bestDist = float.MaxValue;

        for (int i = 0; i <= sampleCount; i++)
        {
            float t = Mathf.Clamp01(i / (float)sampleCount);
            float3 p = spline.EvaluatePosition(t);
            float dist = math.distancesq(p, (float3)localPoint);
            if (dist < bestDist)
            {
                bestDist = dist;
                bestT = t;
            }
        }

        return bestT;
    }

    private struct RawNode
    {
        public Vector2 pos;
        public int splineIndex;
        public float t;
        public bool isKnotLink;

        public RawNode(Vector2 pos, int splineIndex, float t, bool isKnotLink)
        {
            this.pos = pos;
            this.splineIndex = splineIndex;
            this.t = t;
            this.isKnotLink = isKnotLink;
        }
    }
}
