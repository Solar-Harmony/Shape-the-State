using SolarHarmony.ArtificeToolkitExtensions;
using UnityEngine;
using Zenject;

namespace ShapeTheState.Gameplay.Visuals;

/// <summary>
/// Horizontally anchors an object to a side of the camera viewport.
/// </summary>
public class ViewportAnchor : MonoBehaviour
{
    [SerializeField] private Transform _target;
    [SerializeField] private Vector2 _offset;
    [SerializeField] private AnchorSide _side = AnchorSide.Right;
    [SerializeField] private AnchorPlacement _placement = AnchorPlacement.Inside;
    [SerializeReference] [TypePicker] private IBoundsProvider _boundsProvider;
    [SerializeField] private bool _showGizmos;
    
    [Inject] private ViewportAnchorService _viewportService;
    [Inject] private Camera _camera;

    private void LateUpdate()
    {
        if (!_viewportService.IsAnchoringEnabled)
            return;

        Vector2 extents = _boundsProvider.ComputeBounds(_target).extents;
        Vector2 position = _viewportService.ComputeAnchorPosition(_camera, extents, _offset, _side, _placement);
        _target.position = new Vector3(position.x, position.y, _target.position.z);
    }

#if UNITY_EDITOR
    private void OnDrawGizmos()
    {
        if (_showGizmos)
        {
            Gizmos.color = Color.blueViolet;
            Gizmos.DrawWireCube(_target.position, _boundsProvider.ComputeBounds(_target).size);
        }
    }
#endif
}