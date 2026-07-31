using ShapeTheState.Crowd;
using UnityEngine;
using UnityEngine.Rendering;
using Zenject;

namespace ShapeTheState.Gameplay.World;

[RequireComponent(typeof(SpriteRenderer))]
public class SpriteDepthScaler : MonoBehaviour
{
    [Inject] private IDepthScaleService _depthScaleService;

    private SpriteRenderer _spriteRenderer;
    private SortingGroup _sortingGroup;
    private Transform _transform;

    private void Awake()
    {
        _transform = transform;
        _spriteRenderer = GetComponent<SpriteRenderer>();
        TryGetComponent(out _sortingGroup);
    }

    private void LateUpdate()
    {
        if (_depthScaleService == null || _depthScaleService.Bounds.height <= 0f)
            return;

        float y = _transform.position.y;

        float scale = _depthScaleService.GetScale(y);
        _transform.localScale = new Vector3(scale, scale, 1f);

        int order = _depthScaleService.GetSortingOrder(y);
        if (_sortingGroup != null)
            _sortingGroup.sortingOrder = order;
        else
            _spriteRenderer.sortingOrder = order;
    }
}
