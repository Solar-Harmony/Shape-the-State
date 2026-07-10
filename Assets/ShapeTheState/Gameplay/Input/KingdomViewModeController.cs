using UnityEngine;
using UnityEngine.InputSystem;
using Zenject;

namespace ShapeTheState.Gameplay.Input;

public class KingdomViewModeController : MonoBehaviour
{
    [SerializeField] private float _throneRoomOrthoSize = 3f;
    [SerializeField] private float _kingdomViewOrthoSize = 8f;
    [SerializeField] private Vector2 _throneRoomPosition;
    [SerializeField] private Vector2 _kingdomViewPosition;
    [SerializeField] private float _transitionDuration = 0.5f;

    [Inject] private InputRouter _input;

    private Camera _cam;
    private bool _isInThroneRoom;
    private bool _isTransitioning;
    private float _transitionStartTime;
    private float _startOrthoSize;
    private float _targetOrthoSize;
    private Vector2 _startPosition;
    private Vector2 _targetPosition;

    private void Start()
    {
        _cam = Camera.main;
        _cam.orthographicSize = _kingdomViewOrthoSize;
        SetCameraPosition(_kingdomViewPosition);
        _input.Actions.Player.ToggleKingdomView.performed += OnToggleKingdomView;
    }

    private void OnDestroy()
    {
        _input.Actions.Player.ToggleKingdomView.performed -= OnToggleKingdomView;
    }

    private void Update()
    {
        if (!_isTransitioning)
            return;

        float rawT = (Time.time - _transitionStartTime) / _transitionDuration;
        float t = EaseInOutCubic(rawT);

        float logStart = Mathf.Log(_startOrthoSize);
        float logTarget = Mathf.Log(_targetOrthoSize);
        float size = Mathf.Exp(Mathf.Lerp(logStart, logTarget, t));
        _cam.orthographicSize = size;

        float sizeWeight = Mathf.Approximately(_startOrthoSize, _targetOrthoSize)
            ? 1f
            : (size - _targetOrthoSize) / (_startOrthoSize - _targetOrthoSize);
        SetCameraPosition(Vector2.Lerp(_targetPosition, _startPosition, sizeWeight));

        if (rawT >= 1f)
        {
            _cam.orthographicSize = _targetOrthoSize;
            SetCameraPosition(_targetPosition);
            _isTransitioning = false;
        }
    }

    private static float EaseInOutCubic(float t)
    {
        return t < 0.5f ? 4f * t * t * t : 1f - Mathf.Pow(-2f * t + 2f, 3f) / 2f;
    }

    private void OnToggleKingdomView(InputAction.CallbackContext ctx)
    {
        if (_isTransitioning)
            return;

        Vector2 scroll = ctx.ReadValue<Vector2>();

        if (scroll.y > 0f && !_isInThroneRoom)
        {
            StartTransition(_throneRoomOrthoSize, _throneRoomPosition);
            _isInThroneRoom = true;
        }
        else if (scroll.y < 0f && _isInThroneRoom)
        {
            StartTransition(_kingdomViewOrthoSize, _kingdomViewPosition);
            _isInThroneRoom = false;
        }
    }

    private void StartTransition(float targetSize, Vector2 targetPosition)
    {
        _isTransitioning = true;
        _transitionStartTime = Time.time;
        _startOrthoSize = _cam.orthographicSize;
        _targetOrthoSize = targetSize;
        _startPosition = _cam.transform.position;
        _targetPosition = targetPosition;
    }

    private void SetCameraPosition(Vector2 position)
    {
        _cam.transform.position = new Vector3(position.x, position.y, _cam.transform.position.z);
    }
}
