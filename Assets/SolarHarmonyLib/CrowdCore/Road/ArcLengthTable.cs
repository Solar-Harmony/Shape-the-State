using System.Collections.Generic;
using Unity.Collections;
using Unity.Mathematics;
using UnityEngine;
using UnityEngine.Splines;

namespace SolarHarmony.Crowd2D;

public static class ArcLengthTable
{
    public const int DefaultResolution = 256;

    public static void Build(
        SplineContainer container, int splineIndex, float tStart, float tEnd,
        out NativeArray<float3> samples,
        out int sampleCount,
        int resolution = DefaultResolution)
    {
        var spline = container[splineIndex];
        var transform = container.transform;

        var tempSamples = new List<(float t, Vector3 pos)>(resolution * 2);
        int oversampleCount = resolution * 2;
        float totalLen = 0f;

        for (int i = 0; i < oversampleCount; i++)
        {
            float t = Mathf.Lerp(tStart, tEnd, i / (float)(oversampleCount - 1));
            float3 local = spline.EvaluatePosition(t);
            float3 world = transform.TransformPoint(local);
            var pos = new Vector3(world.x, world.y, world.z);

            if (i > 0)
                totalLen += Vector3.Distance(tempSamples[^1].pos, pos);

            tempSamples.Add((t, pos));
        }

        if (totalLen < 1e-6f)
            totalLen = 1f;

        sampleCount = resolution;
        samples = new NativeArray<float3>(resolution, Allocator.Persistent);

        int srcIdx = 0;
        float srcArc = 0f;

        for (int i = 0; i < resolution; i++)
        {
            float targetArc = totalLen * i / (resolution - 1);

            while (srcIdx < tempSamples.Count - 2)
            {
                float segLen = Vector3.Distance(
                    tempSamples[srcIdx].pos,
                    tempSamples[srcIdx + 1].pos);

                if (srcArc + segLen >= targetArc)
                    break;

                srcArc += segLen;
                srcIdx++;
            }

            float frac = 0f;
            if (srcIdx < tempSamples.Count - 1)
            {
                float segLen = Vector3.Distance(tempSamples[srcIdx].pos, tempSamples[srcIdx + 1].pos);
                float remaining = targetArc - srcArc;
                if (segLen > 1e-6f)
                    frac = Mathf.Clamp01(remaining / segLen);
            }

            float tInterp = Mathf.Lerp(tempSamples[srcIdx].t, tempSamples[Mathf.Min(srcIdx + 1, tempSamples.Count - 1)].t, frac);
            float3 worldInterp = transform.TransformPoint(spline.EvaluatePosition(tInterp));

            samples[i] = new float3(worldInterp.x, worldInterp.y, tInterp);
        }
    }
}
