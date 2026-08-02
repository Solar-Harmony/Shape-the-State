using SolarHarmony.Crowd2D;
using UnityEngine;
using Zenject;

namespace ShapeTheState.Gameplay.World;

public class DepthScaleService : IDepthScaleService
{
    public static DepthScaleService Instance { get; private set; }

    private Rect _bounds;

    public float ScaleAtBottom { get; set; } = 0.75f;
    public float ScaleAtTop { get; set; } = 0.02f;
    public int SortingOrderAtBottom { get; set; } = 100;
    public int SortingOrderAtTop { get; set; } = -100;

    public Rect Bounds => _bounds;
    public float YMin => _bounds.yMin;
    public float YSpan => Mathf.Max(0.0001f, _bounds.height);

    [Inject]
    public DepthScaleService()
    {
        Instance = this;
    }

    public void UpdateBounds(Rect bounds)
    {
        _bounds = bounds;
    }

    public float GetScale(float yPosition)
    {
        float yNorm = Mathf.Clamp01((yPosition - YMin) / YSpan);
        return Mathf.Lerp(ScaleAtBottom, ScaleAtTop, yNorm);
    }

    public int GetSortingOrder(float yPosition)
    {
        float yNorm = Mathf.Clamp01((yPosition - YMin) / YSpan);
        return Mathf.RoundToInt(Mathf.Lerp(SortingOrderAtBottom, SortingOrderAtTop, yNorm));
    }
}
