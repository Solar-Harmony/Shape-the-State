using System;
using UnityEngine;
using UnityEngine.InputSystem;
using ShapeTheState.Gameplay.Character;
using Zenject;

namespace ShapeTheState.Gameplay.Input;

public class KingdomViewModeController : MonoBehaviour
{
    [SerializeField] private GameObject _throneRoom;
    [SerializeField] private GameObject _kingdomVisuals;
    [SerializeField] private GameObject _throne;
    [SerializeField] private float _throneRoomScaleFactor = 10f;
    [SerializeField] private float _kingdomScaleFactor = 1.1f;
    [SerializeField] private float _transitionDuration = 0.5f;
    [Inject] private InputRouter _input;

    private KingdomGuard[] _guards;
    private SpeakerMovement[] _speakers;
    private SpriteRenderer[] _throneRenderers;
    private float _maxGuardDelay;
    private bool _isInThroneRoom;
    private bool _isTransitioning;
    private float _transitionStartTime;
    private Vector3 _throneRoomStartScale;
    private Vector3 _throneRoomTargetScale;
    private Vector3 _kingdomStartScale;
    private Vector3 _kingdomTargetScale;
    private float _fadeStartAlpha;
    private float _fadeTargetAlpha;

    private void Start()
    {
        _guards = FindObjectsByType<KingdomGuard>(FindObjectsSortMode.None);
        _speakers = FindObjectsByType<SpeakerMovement>(FindObjectsSortMode.None);
        _throneRenderers = _throne != null ? _throne.GetComponentsInChildren<SpriteRenderer>() : Array.Empty<SpriteRenderer>();
        _fadeStartAlpha = 1f;
        _fadeTargetAlpha = 1f;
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

        _throneRoom.transform.localScale = Vector3.Lerp(_throneRoomStartScale, _throneRoomTargetScale, t);
        _kingdomVisuals.transform.localScale = Vector3.Lerp(_kingdomStartScale, _kingdomTargetScale, t);

        SetPositionScale(_throneRoom.transform.localScale.x);

        float fadeAlpha = Mathf.Lerp(_fadeStartAlpha, _fadeTargetAlpha, t);
        ApplyFade(fadeAlpha);

        foreach (var guard in _guards)
        {
            Vector2 from = _isInThroneRoom ? guard.OutsidePosition : guard.ThronePosition;
            Vector2 to = _isInThroneRoom ? guard.ThronePosition : guard.OutsidePosition;
            float guardT = EaseInOutCubic(Mathf.Clamp01((elapsed - guard.Delay) / _transitionDuration));
            guard.SetPosition(Vector2.Lerp(from, to, guardT));
        }

        if (elapsed >= _transitionDuration + _maxGuardDelay)
        {
            _throneRoom.transform.localScale = _throneRoomTargetScale;
            _kingdomVisuals.transform.localScale = _kingdomTargetScale;
            foreach (var guard in _guards)
                guard.SetPosition(_isInThroneRoom ? guard.ThronePosition : guard.OutsidePosition);

            SetPositionScale(1f);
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
            StartTransition(Vector3.one * _throneRoomScaleFactor, Vector3.one * _kingdomScaleFactor);
            StartFadeOut();
            _isInThroneRoom = true;
        }
        else if (scroll.y < 0f && _isInThroneRoom)
        {
            StartTransition(Vector3.one, Vector3.one);
            StartFadeIn();
            _isInThroneRoom = false;
        }
    }

    private void StartTransition(Vector3 throneRoomTargetScale, Vector3 kingdomTargetScale)
    {
        _isTransitioning = true;
        _transitionStartTime = Time.time;
        _throneRoomStartScale = _throneRoom.transform.localScale;
        _throneRoomTargetScale = throneRoomTargetScale;
        _kingdomStartScale = _kingdomVisuals.transform.localScale;
        _kingdomTargetScale = kingdomTargetScale;
    }

    private void SetPositionScale(float scale)
    {
        foreach (var speaker in _speakers)
        {
            var snapper = speaker.GetComponent<ThroneRoomEdgeSnapper>();
            if (snapper != null)
                snapper.PositionScale = scale;
        }

        if (_throne != null)
        {
            var throneSnapper = _throne.GetComponent<ThroneRoomEdgeSnapper>();
            if (throneSnapper != null)
                throneSnapper.PositionScale = scale;
        }
    }

    private void StartFadeOut()
    {
        _fadeStartAlpha = _fadeTargetAlpha;
        _fadeTargetAlpha = 0f;
    }

    private void StartFadeIn()
    {
        _fadeStartAlpha = _fadeTargetAlpha;
        _fadeTargetAlpha = 1f;
    }

    private void ApplyFade(float alpha)
    {
        foreach (var speaker in _speakers)
            speaker.SetOpacity(alpha);

        foreach (var renderer in _throneRenderers)
        {
            Color c = renderer.color;
            c.a = alpha;
            renderer.color = c;
        }
    }
}
