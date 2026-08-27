using UnityEngine;
using Zenject;

namespace ShapeTheState.Gameplay.Visuals;

/// <summary>
/// Keeps two anchor transforms snapped to an edge of the camera viewport,
/// providing the desired on- and off-stage positions for an object.
/// </summary>
public class ViewportEdgeAnchor : MonoBehaviour
{
    [SerializeField] private Transform _onStageTarget;
    [SerializeField] private Transform _offStageTarget;
    [SerializeField] private Renderer _boundsSource;
    [SerializeField] private ViewportEdge _edge;
    [SerializeField] private float _edgeOffset;
    [SerializeField] private float _offScreenMargin = 2f;

    [Inject] private Camera _camera;
    [Inject] private ResponsiveViewportService _viewport;

    public float PositionScale { get; set; } = 1f;
    public Vector3 AdditionalOffset { get; set; }

    public Vector3 PositionOnStage => _onStageTarget != null ? _onStageTarget.position : transform.position;
    public Vector3 PositionOffStage => _offStageTarget != null ? _offStageTarget.position : transform.position;

    private void LateUpdate() => Recalculate();

    public void Recalculate()
    {
        var renderer = _boundsSource != null ? _boundsSource : GetComponentInChildren<Renderer>();
        if (renderer == null)
            return;

        Bounds bounds = renderer.bounds;
        if (renderer is SpriteRenderer spriteRenderer && spriteRenderer.sprite != null)
        {
            Vector3 size = bounds.size;
            size.x = spriteRenderer.sprite.bounds.size.x * Mathf.Abs(spriteRenderer.transform.lossyScale.x);
            bounds.size = size;
        }

        Vector3 anchor = transform.position;

        if (_onStageTarget != null)
            _onStageTarget.position = _viewport.ComputeEdgePosition(
                _camera, _edge, bounds, anchor, _edgeOffset, _offScreenMargin, onStage: true, PositionScale)
                + AdditionalOffset;

        if (_offStageTarget != null)
            _offStageTarget.position = _viewport.ComputeEdgePosition(
                _camera, _edge, bounds, anchor, _edgeOffset, _offScreenMargin, onStage: false, PositionScale);
    }
}
