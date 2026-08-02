using UnityEngine;

namespace SolarHarmony.Crowd2D;

public interface IDepthScaleService
{
    void UpdateBounds(Rect bounds);

    float GetScale(float yPosition);
    int GetSortingOrder(float yPosition);

    float ScaleAtBottom { get; set; }
    float ScaleAtTop { get; set; }
    int SortingOrderAtBottom { get; set; }
    int SortingOrderAtTop { get; set; }

    Rect Bounds { get; }
    float YMin { get; }
    float YSpan { get; }
}
