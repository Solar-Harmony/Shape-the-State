using System;
using System.Threading;
using ArtificeToolkit.Attributes;
using Cysharp.Threading.Tasks;
using ShapeTheState.Gameplay.Dialogue.Sequence;
using UnityEngine;

namespace ShapeTheState.Gameplay.Character;

public class SpeakerMovement : MonoBehaviour
{
    [SerializeField] private SpriteRenderer _spriteRenderer;
    [SerializeField] private SpriteRenderer _reflectionRenderer;
    [SerializeField] private Transform _speechBubble;
    [SerializeField] private ThroneRoomEdgeSnapper _edgeSnapper;

    [SerializeField]
    [MeasureUnit("s")] private float _moveDurationSecs;

    [BoxGroup("Bobbing")]
    [SerializeField]
    private float _walkBobAmplitude;

    [BoxGroup("Bobbing")]
    [SerializeField]
    private float _walkBobFrequency;

    [BoxGroup("Sizing")]
    [SerializeField] [MeasureUnit("u")]
    private float _targetHeightUnits = 8.5f;

    private SpeakerSO _speakerSO;
    private Vector3 _spriteRestPosition;
    private Quaternion _spriteRestRotation;
    private Vector3 _reflectionRestPosition;
    private Quaternion _reflectionRestRotation;
    private CancellationTokenSource _floatCts;
    private Vector3 _bubbleRestPosition;

    [BoxGroup("Floating")]
    [SerializeField, MeasureUnit("s")]
    private float _floatTransitionSecs = 0.25f;

    private float _floatIntensity;
    private bool _floatFadingOut;
    private bool _isOnScreen;
    private float _spriteOriginalAlpha;
    private float _reflectionOriginalAlpha;

    private Vector3 _onScreenPosition;
    private Vector3 _offScreenPosition;

    private void Update()
    {
        if (_isOnScreen)
            _speechBubble.localPosition = _bubbleRestPosition + _speakerSO.SpeechBubblePositionOffset;
    }

    private void Awake()
    {
        if (_edgeSnapper == null)
            _edgeSnapper = GetComponent<ThroneRoomEdgeSnapper>();

        if (_edgeSnapper != null)
            _edgeSnapper.SnapEnabled = false;

        _spriteRestPosition = _spriteRenderer.transform.localPosition;
        _spriteRestRotation = _spriteRenderer.transform.localRotation;
        _reflectionRestPosition = _reflectionRenderer.transform.localPosition;
        _reflectionRestRotation = _reflectionRenderer.transform.localRotation;
        _bubbleRestPosition = _speechBubble.localPosition;
        _spriteOriginalAlpha = _spriteRenderer.color.a;
        _reflectionOriginalAlpha = _reflectionRenderer.color.a;
    }

    private void OnDestroy()
    {
        StopFloating();
    }

    public bool IsOnScreen => _isOnScreen;

    public Vector3 SpeechBubblePositionOffset => _speakerSO?.SpeechBubblePositionOffset ?? Vector3.zero;

    public void UpdateSpeakerVisuals(SpeakerSO speaker)
    {
        _speakerSO = speaker;
        _spriteRenderer.sprite = speaker.Avatar;
        _reflectionRenderer.sprite = speaker.Avatar;
        ApplySpriteScale(speaker.Avatar);
        RecalculatePositions();
    }

    private void RecalculatePositions()
    {
        if (_edgeSnapper != null)
            _edgeSnapper.AdditionalOffset = _speakerSO.PositionOffset;

        Vector3 worldOn = _edgeSnapper != null ? _edgeSnapper.ThroneRoomPosition : transform.position;
        Vector3 worldOff = _edgeSnapper != null ? _edgeSnapper.HiddenPosition : transform.position;

        _onScreenPosition = ToLocal(worldOn);
        _offScreenPosition = ToLocal(worldOff);
    }

    private Vector3 ToLocal(Vector3 worldPosition)
    {
        return transform.parent != null ? transform.parent.InverseTransformPoint(worldPosition) : worldPosition;
    }

    private void ApplySpriteScale(Sprite sprite)
    {
        if (!sprite)
            throw new ArgumentNullException(nameof(sprite));

        if (_targetHeightUnits <= 0f)
            throw new ArgumentOutOfRangeException(nameof(_targetHeightUnits));

        float nativeHeight = sprite.bounds.size.y;
        float scale = _targetHeightUnits / nativeHeight;
        _spriteRenderer.transform.localScale = new Vector3(scale, scale, 1f);

        float reflectionScaleY = Mathf.Sign(_reflectionRenderer.transform.localScale.y) * scale;
        _reflectionRenderer.transform.localScale = new Vector3(scale, reflectionScaleY, 1f);
    }

    public void SetMouthOpen(bool open)
    {
        if (!_speakerSO?.AvatarSpeak)
            return;

        Sprite target = open ? _speakerSO.AvatarSpeak : _speakerSO.Avatar;
        _spriteRenderer.sprite = target;
        _reflectionRenderer.sprite = target;
    }

    public void SetOpacity(float alpha)
    {
        Color c = _spriteRenderer.color;
        c.a = _spriteOriginalAlpha * alpha;
        _spriteRenderer.color = c;

        c = _reflectionRenderer.color;
        c.a = _reflectionOriginalAlpha * alpha;
        _reflectionRenderer.color = c;
    }

    public async UniTask WalkOnScreen(CancellationToken ct = default)
    {
        if (_edgeSnapper != null)
            _edgeSnapper.SnapEnabled = false;

        _spriteRenderer.flipX = false;
        await WalkToPositionAsync(_offScreenPosition, _onScreenPosition, ct);

        _isOnScreen = true;

        if (_edgeSnapper != null)
            _edgeSnapper.SnapEnabled = true;

        if (_speakerSO.FloatingConfig is { Enabled: true })
            StartFloating();
    }

    public async UniTask WalkOffScreen(CancellationToken ct = default)
    {
        await StopFloatingAsync();
        _isOnScreen = false;
        _spriteRenderer.flipX = true;

        if (_edgeSnapper != null)
            _edgeSnapper.SnapEnabled = false;

        await WalkToPositionAsync(transform.localPosition, _offScreenPosition, ct);
    }

    private void StartFloating()
    {
        StopFloating();
        _floatIntensity = 0f;
        _floatFadingOut = false;
        _floatCts = new CancellationTokenSource();
        FloatLoop(_floatCts.Token).Forget();
    }

    private void StopFloating()
    {
        if (_floatCts == null)
            return;

        _floatCts.Cancel();
        _floatCts.Dispose();
        _floatCts = null;

        ResetSpriteTransform();
    }

    private async UniTask StopFloatingAsync()
    {
        if (_floatCts == null)
            return;

        _floatFadingOut = true;

        while (_floatCts != null && _floatIntensity > 0f)
            await UniTask.Yield(PlayerLoopTiming.Update);

        StopFloating();
    }

    private void ResetSpriteTransform()
    {
        _spriteRenderer.transform.localPosition = _spriteRestPosition;
        _spriteRenderer.transform.localRotation = _spriteRestRotation;
        _reflectionRenderer.transform.localPosition = _reflectionRestPosition;
        _reflectionRenderer.transform.localRotation = _reflectionRestRotation;
    }

    private async UniTaskVoid FloatLoop(CancellationToken ct)
    {
        var config = _speakerSO.FloatingConfig;
        float elapsed = 0f;
        while (!ct.IsCancellationRequested)
        {
            elapsed += Time.deltaTime;

            float target = _floatFadingOut ? 0f : 1f;
            _floatIntensity = Mathf.MoveTowards(_floatIntensity, target, Time.deltaTime / _floatTransitionSecs);

            float yOffset = Mathf.Sin(elapsed * config.Frequency * Mathf.PI * 2f) * config.Amplitude * _floatIntensity;
            float sway = Mathf.Sin(elapsed * config.SwayFrequency * Mathf.PI * 2f) * config.SwayAngle * _floatIntensity;

            Vector3 pos = _spriteRestPosition + new Vector3(0f, yOffset, 0f);
            Quaternion rot = _spriteRestRotation * Quaternion.Euler(0f, 0f, sway);

            _spriteRenderer.transform.localPosition = pos;
            _spriteRenderer.transform.localRotation = rot;
            _reflectionRenderer.transform.localPosition = _reflectionRestPosition + new Vector3(0f, -yOffset, 0f);
            _reflectionRenderer.transform.localRotation = _reflectionRestRotation * Quaternion.Euler(0f, 0f, -sway);

            await UniTask.Yield(PlayerLoopTiming.Update, ct);
        }
    }

    private async UniTask WalkToPositionAsync(Vector2 start, Vector2 end, CancellationToken ct = default)
    {
        await WalkToPositionWithDurationAsync(start, end, _moveDurationSecs, ct);
    }

    private async UniTask WalkToPositionWithDurationAsync(Vector2 start, Vector2 end, float duration, CancellationToken ct = default)
    {
        float timeElapsedSecs = 0.0f;
        float speedMul = 1f;

        while (timeElapsedSecs < duration)
        {
            if (ct.IsCancellationRequested)
                speedMul = Mathf.Max(speedMul, 8f);

            timeElapsedSecs += Time.deltaTime * speedMul;

            float alpha = Mathf.Clamp01(timeElapsedSecs / duration);
            alpha = Mathf.SmoothStep(0f, 1f, alpha);
            Vector3 newPosition = Vector3.Lerp(start, end, alpha);

            float rotationZ = Mathf.Sin(timeElapsedSecs * _walkBobFrequency) * _walkBobAmplitude;

            float bobFade = Mathf.Clamp01((1f - alpha) / 0.3f);
            rotationZ *= bobFade;

            Quaternion newRotation = Quaternion.Euler(0f, 0f, rotationZ);

            transform.localPosition = newPosition;
            transform.localRotation = newRotation;
            await UniTask.Yield(PlayerLoopTiming.Update, this.GetCancellationTokenOnDestroy());
        }

        transform.localPosition = end;
        transform.localRotation = Quaternion.identity;
    }
}
