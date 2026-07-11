using System;
using System.Threading;
using Cysharp.Threading.Tasks;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UIElements;
using ShapeTheState.Gameplay.Character;
using Zenject;

namespace ShapeTheState.Gameplay.Input;

public class KingdomViewModeController : MonoBehaviour
{
    [SerializeField] private GameObject _throneRoom;
    [SerializeField] private GameObject _kingdomVisuals;
    [SerializeField] private SpriteRenderer[] _sprites;
    [SerializeField] private UIDocument[] _worldUI;
    [SerializeField] private float _throneRoomScaleFactor = 10f;
    [SerializeField] private float _kingdomScaleFactor = 1.1f;
    [SerializeField] private float _transitionDuration = 0.5f;
    [Inject] private InputRouter _input;

    private float[] _spriteOriginalAlphas;
    private ThroneRoomEdgeSnapper[] _edgeSnappers;
    private bool _isInThroneRoom;
    private bool _isTransitioning;

    private void Start()
    {
        _edgeSnappers = FindObjectsByType<ThroneRoomEdgeSnapper>(FindObjectsSortMode.None);
        _spriteOriginalAlphas = new float[_sprites.Length];
        for (int i = 0; i < _sprites.Length; i++)
            _spriteOriginalAlphas[i] = _sprites[i].color.a;
        _input.Actions.Player.ToggleKingdomView.performed += OnToggleKingdomView;
    }

    private void OnDestroy()
    {
        _input.Actions.Player.ToggleKingdomView.performed -= OnToggleKingdomView;
    }

    private void OnToggleKingdomView(InputAction.CallbackContext ctx)
    {
        if (_isTransitioning)
            return;

        Vector2 scroll = ctx.ReadValue<Vector2>();

        if (scroll.y > 0f && !_isInThroneRoom)
        {
            _isInThroneRoom = true;
            TransitionAsync(_throneRoomScaleFactor, _kingdomScaleFactor, 1f, 0f).Forget();
        }
        else if (scroll.y < 0f && _isInThroneRoom)
        {
            _isInThroneRoom = false;
            TransitionAsync(1f, 1f, 0f, 1f).Forget();
        }
    }

    private async UniTaskVoid TransitionAsync(float throneRoomScale, float kingdomScale, float startAlpha, float targetAlpha)
    {
        _isTransitioning = true;

        Vector3 throneRoomStart = _throneRoom.transform.localScale;
        Vector3 throneRoomTarget = Vector3.one * throneRoomScale;
        Vector3 kingdomStart = _kingdomVisuals.transform.localScale;
        Vector3 kingdomTarget = Vector3.one * kingdomScale;

        await TweenAsync(t =>
        {
            _throneRoom.transform.localScale = Vector3.Lerp(throneRoomStart, throneRoomTarget, t);
            _kingdomVisuals.transform.localScale = Vector3.Lerp(kingdomStart, kingdomTarget, t);
            SetPositionScale(Mathf.Lerp(throneRoomStart.x, throneRoomTarget.x, t));
            ApplyFade(Mathf.Lerp(startAlpha, targetAlpha, t));
        });

        _isTransitioning = false;
    }

    private async UniTask TweenAsync(Action<float> onUpdate)
    {
        CancellationToken ct = this.GetCancellationTokenOnDestroy();
        float elapsed = 0f;

        while (elapsed < _transitionDuration)
        {
            elapsed += Time.deltaTime;
            onUpdate(EaseInOutCubic(Mathf.Clamp01(elapsed / _transitionDuration)));
            await UniTask.Yield(PlayerLoopTiming.Update, ct);
        }

        onUpdate(1f);
    }

    private static float EaseInOutCubic(float t)
    {
        return t < 0.5f ? 4f * t * t * t : 1f - Mathf.Pow(-2f * t + 2f, 3f) / 2f;
    }

    private void SetPositionScale(float scale)
    {
        foreach (var snapper in _edgeSnappers)
            snapper.PositionScale = scale;
    }

    private void ApplyFade(float alpha)
    {
        for (int i = 0; i < _sprites.Length; i++)
        {
            Color c = _sprites[i].color;
            c.a = _spriteOriginalAlphas[i] * alpha;
            _sprites[i].color = c;
        }

        foreach (var ui in _worldUI)
        {
            if (ui != null)
                ui.rootVisualElement.style.opacity = alpha;
        }
    }
}
