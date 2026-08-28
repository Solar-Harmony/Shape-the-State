using UnityEngine;

namespace ShapeTheState.Gameplay.Visuals;

public enum ViewportEdge
{
    Left,
    Right
}

/// <summary>
/// Computes where an object should stand so that its bounds sit against a camera viewport edge,
/// either inside (on stage) or fully outside (off stage) of the view.
/// </summary>
public class ResponsiveViewportService
{
    private const float MinPositionScale = 0.001f;

    public Vector3 ComputeEdgePosition(
        Camera camera,
        ViewportEdge edge,
        Bounds bounds,
        Vector3 anchorPosition,
        float edgeOffset,
        float offScreenMargin,
        bool onStage,
        float positionScale = 1f)
    {
        float side = edge == ViewportEdge.Left ? -1f : 1f;
        float edgeX = camera.transform.position.x
            + side * camera.orthographicSize * camera.aspect * Mathf.Max(positionScale, MinPositionScale);

        float clearance = bounds.extents.x + (onStage ? edgeOffset : offScreenMargin);
        float sign = onStage ? -side : side;

        float x = edgeX + sign * clearance - (bounds.center.x - anchorPosition.x);
        
        return new Vector3(x, anchorPosition.y, anchorPosition.z);
    }
}
