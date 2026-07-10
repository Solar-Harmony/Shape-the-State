using UnityEngine;
using UnityEngine.InputSystem;
using ShapeTheState.Gameplay.Character;
using Zenject;

namespace ShapeTheState.Gameplay.Input;

public class KingdomViewModeController : MonoBehaviour
{
    [SerializeField] private float _throneRoomOrthoSize = 3f;
    [SerializeField] private float _kingdomViewOrthoSize = 8f;
    [SerializeField] private Vector2 _throneRoomPosition;
    [SerializeField] private Vector2 _kingdomViewPosition;
    [SerializeField] private float _transitionDuration = 0.5f;
    [SerializeField] private AudioSource _audioSource;
    [SerializeField] private AudioClip _enterThroneSound;
    [SerializeField] private AudioClip _exitThroneSound;

    [Inject] private InputRouter _input;

    private Camera _cam;
    private KingdomGuard[] _guards;
    private float _maxGuardDelay;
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
        _guards = FindObjectsByType<KingdomGuard>(FindObjectsSortMode.None);
        // foreach (var guard in _guards)
        //     _maxGuardDelay = Mathf.Max(_maxGuardDelay, guard.Delay);
        // _cam.orthographicSize = _kingdomViewOrthoSize;
        // SetCameraPosition(_kingdomViewPosition);
        // foreach (var guard in _guards)
        //     guard.SetPosition(guard.OutsidePosition);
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

        float elapsed = Time.time - _transitionStartTime;
        float rawT = Mathf.Clamp01(elapsed / _transitionDuration);
        float t = EaseInOutCubic(rawT);

        float logStart = Mathf.Log(_startOrthoSize);
        float logTarget = Mathf.Log(_targetOrthoSize);
        float size = Mathf.Exp(Mathf.Lerp(logStart, logTarget, t));
        _cam.orthographicSize = size;

        float sizeWeight = Mathf.Approximately(_startOrthoSize, _targetOrthoSize)
            ? 1f
            : (size - _targetOrthoSize) / (_startOrthoSize - _targetOrthoSize);
        SetCameraPosition(Vector2.Lerp(_targetPosition, _startPosition, sizeWeight));

        foreach (var guard in _guards)
        {
            Vector2 from = _isInThroneRoom ? guard.OutsidePosition : guard.ThronePosition;
            Vector2 to = _isInThroneRoom ? guard.ThronePosition : guard.OutsidePosition;
            float guardT = EaseInOutCubic(Mathf.Clamp01((elapsed - guard.Delay) / _transitionDuration));
            guard.SetPosition(Vector2.Lerp(from, to, guardT));
        }

        if (elapsed >= _transitionDuration + _maxGuardDelay)
        {
            _cam.orthographicSize = _targetOrthoSize;
            SetCameraPosition(_targetPosition);
            foreach (var guard in _guards)
                guard.SetPosition(_isInThroneRoom ? guard.ThronePosition : guard.OutsidePosition);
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
            PlayTransitionSound(_enterThroneSound);
            _isInThroneRoom = true;
        }
        else if (scroll.y < 0f && _isInThroneRoom)
        {
            StartTransition(_kingdomViewOrthoSize, _kingdomViewPosition);
            PlayTransitionSound(_exitThroneSound);
            _isInThroneRoom = false;
        }
    }

    private void PlayTransitionSound(AudioClip clip)
    {
        if (_audioSource == null || clip == null)
            return;

        _audioSource.PlayOneShot(clip);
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
