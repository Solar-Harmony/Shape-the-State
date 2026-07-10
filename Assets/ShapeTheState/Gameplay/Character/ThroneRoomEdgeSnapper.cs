using UnityEngine;

namespace ShapeTheState.Gameplay.Character;

public class ThroneRoomEdgeSnapper : MonoBehaviour
{
    public enum Edge { Left, Right }

    [SerializeField] private Edge _edge;
    [SerializeField] private float _edgeOffset;
    [SerializeField] private float _offScreenMargin = 2f;
    [SerializeField] private SpriteRenderer _spriteRenderer;

    public bool SnapEnabled { get; set; } = true;
    public Vector3 AdditionalOffset { get; set; }
    public float PositionScale { get; set; } = 1f;

    public Vector3 ThroneRoomPosition => CalculatePosition(true) + AdditionalOffset;
    public Vector3 HiddenPosition => CalculatePosition(false);

    private Vector3 CalculatePosition(bool onScreen)
    {
        Camera cam = Camera.main;
        if (cam == null || _spriteRenderer == null)
            return transform.position;

        float scale = Mathf.Max(PositionScale, 0.001f);
        Bounds bounds = _spriteRenderer.bounds;
        float halfWidth = bounds.extents.x;
        float localOffsetX = bounds.center.x - transform.position.x;

        float halfFrustum = cam.orthographicSize * cam.aspect * scale;
        float edgeX = _edge == Edge.Left
            ? cam.transform.position.x - halfFrustum
            : cam.transform.position.x + halfFrustum;

        float offset = onScreen ? _edgeOffset : _offScreenMargin;

        float x;
        if (_edge == Edge.Left)
        {
            x = onScreen
                ? edgeX + offset + halfWidth - localOffsetX
                : edgeX - offset - halfWidth - localOffsetX;
        }
        else
        {
            x = onScreen
                ? edgeX - offset - halfWidth - localOffsetX
                : edgeX + offset + halfWidth - localOffsetX;
        }

        return new Vector3(x, transform.position.y, transform.position.z);
    }

    private void LateUpdate()
    {
        if (!SnapEnabled)
            return;

        Vector3 target = ThroneRoomPosition;
        transform.position = new Vector3(target.x, transform.position.y, transform.position.z);
    }
}
