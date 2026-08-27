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
        float halfFrustum = camera.orthographicSize * camera.aspect * Mathf.Max(positionScale, 0.001f);
        float edgeX = edge == ViewportEdge.Left
            ? camera.transform.position.x - halfFrustum
            : camera.transform.position.x + halfFrustum;

        float halfWidth = bounds.extents.x;
        float localOffsetX = bounds.center.x - anchorPosition.x;
        float offset = onStage ? edgeOffset : offScreenMargin;

        float x;
        if (edge == ViewportEdge.Left)
        {
            x = onStage
                ? edgeX + offset + halfWidth
                : edgeX - offset - halfWidth;
        }
        else
        {
            x = onStage
                ? edgeX - offset - halfWidth
                : edgeX + offset + halfWidth;
        }
        
        x -= localOffsetX;
        
        return new Vector3(x, anchorPosition.y, anchorPosition.z);
    }
}
