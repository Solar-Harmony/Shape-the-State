using System;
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

    private Renderer _renderer;

    public float PositionScale { get; set; } = 1f;
    public Vector3 AdditionalOffset { get; set; }

    public Vector3 PositionOnStage => _onStageTarget.position;
    public Vector3 PositionOffStage => _offStageTarget != null ? _offStageTarget.position : transform.position;

    private void Awake()
    {
        _renderer = _boundsSource != null ? _boundsSource : FindBoundsSource();
        if (_renderer == null)
            throw new InvalidOperationException(
                $"{name}: ViewportEdgeAnchor needs a non-UI Renderer for its bounds (assign _boundsSource, or add a Renderer to this object or a child).");

        if (_onStageTarget == null)
            throw new InvalidOperationException($"{name}: ViewportEdgeAnchor._onStageTarget is not assigned.");
    }

    private Renderer FindBoundsSource()
    {
        foreach (Renderer candidate in GetComponentsInChildren<Renderer>())
        {
            if (candidate is UnityEngine.UIElements.UIRenderer)
                continue;

            return candidate;
        }

        return null;
    }

    private void LateUpdate() => Recalculate();

    public void Recalculate()
    {
        Bounds bounds = _renderer.bounds;
        if (_renderer is SpriteRenderer { sprite: not null } spriteRenderer)
            bounds.size = new Vector3(
                spriteRenderer.sprite.bounds.size.x * Mathf.Abs(spriteRenderer.transform.lossyScale.x),
                bounds.size.y,
                bounds.size.z);

        Vector3 anchor = transform.position;

        _onStageTarget.position = _viewport.ComputeEdgePosition(
            _camera, _edge, bounds, anchor, _edgeOffset, _offScreenMargin, onStage: true, PositionScale)
            + AdditionalOffset;

        if (_offStageTarget != null)
            _offStageTarget.position = _viewport.ComputeEdgePosition(
                _camera, _edge, bounds, anchor, _edgeOffset, _offScreenMargin, onStage: false, PositionScale);
    }
}
