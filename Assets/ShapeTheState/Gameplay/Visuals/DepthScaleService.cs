using ShapeTheState.Crowd;
using UnityEngine;

namespace ShapeTheState.Gameplay.World;

public class DepthScaleService : IDepthScaleService
{
    private Rect _bounds;

    public float ScaleAtBottom { get; set; } = 0.75f;
    public float ScaleAtTop { get; set; } = 0.02f;
    public int SortingOrderAtBottom { get; set; } = 100;
    public int SortingOrderAtTop { get; set; } = -100;

    public Rect Bounds => _bounds;

    public void UpdateBounds(Rect bounds)
    {
        _bounds = bounds;
    }

    public float GetScale(float yPosition)
    {
        float ySpan = Mathf.Max(0.0001f, _bounds.height);
        float yMin = _bounds.yMin;
        float yNorm = Mathf.Clamp01((yPosition - yMin) / ySpan);
        return Mathf.Lerp(ScaleAtBottom, ScaleAtTop, yNorm);
    }

    public int GetSortingOrder(float yPosition)
    {
        float ySpan = Mathf.Max(0.0001f, _bounds.height);
        float yMin = _bounds.yMin;
        float yNorm = Mathf.Clamp01((yPosition - yMin) / ySpan);
        return Mathf.RoundToInt(Mathf.Lerp(SortingOrderAtBottom, SortingOrderAtTop, yNorm));
    }
}
