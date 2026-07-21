using System;
using UnityEngine;
using Zenject;

namespace ShapeTheState.Gameplay.Character;

public class ThroneRoomEdgeSnapper : MonoBehaviour
{
    public enum Edge { Left, Right }

    [SerializeField] private Edge _edge;
    [SerializeField] private float _edgeOffset;
    [SerializeField] private float _offScreenMargin = 2f;
    [SerializeField] private SpriteRenderer _spriteRenderer;
    [Inject] private Camera _camera;

    public bool SnapEnabled { get; set; } = true;
    public Vector3 AdditionalOffset { get; set; }
    public float PositionScale { get; set; } = 1f;

    public Vector3 ThroneRoomPosition => CalculatePosition(true) + AdditionalOffset;
    public Vector3 HiddenPosition => CalculatePosition(false);

    private Vector3 CalculatePosition(bool onScreen)
    {
        if (_spriteRenderer == null)
            throw new ArgumentNullException(nameof(_spriteRenderer));

        float scale = Mathf.Max(PositionScale, 0.001f);
        Bounds bounds = _spriteRenderer.bounds;
        float halfWidth = bounds.extents.x;
        float localOffsetX = bounds.center.x - transform.position.x;

        float halfFrustum = _camera.orthographicSize * _camera.aspect * scale;
        float edgeX = _edge == Edge.Left
            ? _camera.transform.position.x - halfFrustum
            : _camera.transform.position.x + halfFrustum;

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
