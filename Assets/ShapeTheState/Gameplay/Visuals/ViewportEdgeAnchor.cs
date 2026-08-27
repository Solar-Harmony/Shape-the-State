using System;
using UnityEngine;
using Zenject;

namespace ShapeTheState.Gameplay.Visuals;

/// <summary>
/// Keeps an object anchored to an edge of the camera viewport even if it changes size. 
/// </summary>
public class ViewportEdgeAnchor : MonoBehaviour
{
    public enum Edge { Left, Right }

    [SerializeField] private GameObject _obj;
    [SerializeField] private Edge _edge;
    [SerializeField] private float _edgeOffset;
    [SerializeField] private float _offScreenMargin = 2f;
    [Inject] private Camera _camera;

    public bool SnapEnabled { get; set; } = true;
    public Vector3 AdditionalOffset { get; set; }
    public float PositionScale { get; set; } = 1f;

    public Vector3 PositionOnStage => CalculatePosition(true) + AdditionalOffset;
    public Vector3 PositionOffStage => CalculatePosition(false);

    private Vector3 CalculatePosition(bool onScreen)
    {
        if (_obj == null)
            throw new ArgumentNullException(nameof(_obj));

        float scale = Mathf.Max(PositionScale, 0.001f);
        Bounds bounds = _obj.;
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

        Vector3 target = PositionOnStage;
        transform.position = new Vector3(target.x, transform.position.y, transform.position.z);
    }
}
