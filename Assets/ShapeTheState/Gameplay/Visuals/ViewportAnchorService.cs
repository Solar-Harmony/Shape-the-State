using UnityEngine;

namespace ShapeTheState.Gameplay.Visuals;

public enum AnchorSide { Left, Right }
public enum AnchorPlacement { Inside, Outside }

public class ViewportAnchorService
{
    public Vector2 ComputeAnchorPosition(Camera camera, Vector2 extents, Vector2 offset, AnchorSide side, AnchorPlacement placement)
    {
        float xCameraExtent = camera.orthographicSize * camera.aspect;
        float xCameraCenter = camera.transform.position.x;
        float sign = placement == AnchorPlacement.Inside ? 1f : -1f;
        
        float xPosition = xCameraCenter + xCameraExtent + offset.x - sign * extents.x;
        float yPosition = offset.y + extents.y;

        return new Vector2(xPosition, yPosition);
    }
}