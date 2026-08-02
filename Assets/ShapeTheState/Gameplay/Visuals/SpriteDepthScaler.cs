using SolarHarmony.Crowd2D;
using UnityEngine;
using UnityEngine.Rendering;
using Zenject;

namespace ShapeTheState.Gameplay.World;

[RequireComponent(typeof(SpriteRenderer))]
public class SpriteDepthScaler : MonoBehaviour
{
    [SerializeField] private float _baseScale = 1f;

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
        var service = _depthScaleService ?? DepthScaleService.Instance as IDepthScaleService;
        if (service == null || service.Bounds.height <= 0f)
            return;

        float y = _transform.position.y;

        float depthScale = service.GetScale(y);
        float finalScale = _baseScale * depthScale;
        _transform.localScale = new Vector3(finalScale, finalScale, 1f);

        int order = service.GetSortingOrder(y);
        if (_sortingGroup != null)
            _sortingGroup.sortingOrder = order;
        else
            _spriteRenderer.sortingOrder = order;
    }
}
