using System.Linq;
using UnityEngine;

namespace ShapeTheState.Gameplay.Visuals;

public enum AnchorSide { Left = -1, Right = 1 }
public enum AnchorPlacement { Inside = 1, Outside = -1 }

public class ViewportAnchorService
{
    public bool IsAnchoringEnabled { get; private set; } = true;

    public void SetAnchoringEnabled(bool enabled)
    {
        IsAnchoringEnabled = enabled;
    }

    public Vector2 ComputeAnchorPosition(Camera camera, Vector2 extents, Vector2 offset, AnchorSide side, AnchorPlacement placement)
    {
        float xCameraExtent = camera.orthographicSize * camera.aspect;
        float xCameraCenter = camera.transform.position.x;
        float sign = (int)placement * (int)side;
        
        float xPosition = xCameraCenter + (float)side * xCameraExtent + sign * offset.x - sign * extents.x;
        float yPosition = offset.y + extents.y;

        return new Vector2(xPosition, yPosition);
    }
}