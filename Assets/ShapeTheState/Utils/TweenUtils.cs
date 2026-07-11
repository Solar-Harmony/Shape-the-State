using System;
using System.Threading;
using Cysharp.Threading.Tasks;
using UnityEngine;

namespace ShapeTheState.Utils;

public static class TweenUtils
{
    public static async UniTask TweenAsync(float duration, Action<float> onUpdate, CancellationToken ct)
    {
        float elapsed = 0f;

        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;
            onUpdate(EaseInOutCubic(Mathf.Clamp01(elapsed / duration)));
            await UniTask.Yield(PlayerLoopTiming.Update, ct);
        }

        onUpdate(1f);
    }

    private static float EaseInOutCubic(float t)
    {
        return t < 0.5f ? 4f * t * t * t : 1f - Mathf.Pow(-2f * t + 2f, 3f) / 2f;
    }
}
