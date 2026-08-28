using System;
using System.Threading;
using Cysharp.Threading.Tasks;
using ShapeTheState.Gameplay.Dialogue.Sequence;
using ShapeTheState.Gameplay.Visuals;
using UnityEngine;
using Zenject;

namespace ShapeTheState.Gameplay.Character;

public class SpriteSpeakerController : MonoBehaviour
{
    [SerializeField] private SpriteRenderer _spriteRenderer;
    [SerializeField] private SpriteRenderer _reflectionRenderer;
    [SerializeField] private Transform _speechBubble;
    [SerializeField] private Transform _visualRoot;
    [SerializeField] private ViewportEdgeAnchor _edgeAnchor;

    [Inject] private SpriteSpeakerControllerConfig _config;

    private SpeakerSO _speakerSO;
    private Vector3 _visualRootRestPosition;
    private Quaternion _visualRootRestRotation;
    private Vector3 _reflectionRestPosition;
    private Quaternion _reflectionRestRotation;
    private Vector3 _bubbleRestPosition;

    private CancellationTokenSource _floatCts;
    private float _floatIntensity;
    private bool _floatFadingOut;
    private bool _isOnScreen;
    private bool _isWalking;

    private void Awake()
    {
        _edgeAnchor ??= GetComponent<ViewportEdgeAnchor>();

        _visualRootRestPosition = _visualRoot.localPosition;
        _visualRootRestRotation = _visualRoot.localRotation;
        _reflectionRestPosition = _reflectionRenderer.transform.localPosition;
        _reflectionRestRotation = _reflectionRenderer.transform.localRotation;
        _bubbleRestPosition = _speechBubble.localPosition;
    }

    private void Update()
    {
        if (_isOnScreen)
            _speechBubble.localPosition = _bubbleRestPosition + _speakerSO.SpeechBubblePositionOffset;
    }

    private void LateUpdate()
    {
        if (_isOnScreen && !_isWalking)
        {
            Vector3 localPosition = transform.localPosition;
            localPosition.x = ToLocal(_edgeAnchor.PositionOnStage).x;
            transform.localPosition = localPosition;
        }
    }

    private void OnDestroy()
    {
        StopFloating();
    }

    public void UpdateSpeakerVisuals(SpeakerSO speaker)
    {
        _speakerSO = speaker;
        SetSprite(speaker.Avatar);
        ApplySpriteScale(speaker.Avatar);

        _edgeAnchor.AdditionalOffset = speaker.PositionOffset;
        _edgeAnchor.Recalculate();
    }

    public void SetMouthOpen(bool open)
    {
        if (_speakerSO == null)
            throw new InvalidOperationException($"{name}: SetMouthOpen called before UpdateSpeakerVisuals.");

        if (_speakerSO.AvatarSpeak == null)
            return;

        SetSprite(open ? _speakerSO.AvatarSpeak : _speakerSO.Avatar);
    }

    private void SetSprite(Sprite sprite)
    {
        _spriteRenderer.sprite = sprite;
        _reflectionRenderer.sprite = sprite;
    }

    public async UniTask WalkOnScreen(CancellationToken ct = default)
    {
        _isWalking = true;
        _spriteRenderer.flipX = false;
        await WalkAsync(ToLocal(_edgeAnchor.PositionOffStage), ToLocal(_edgeAnchor.PositionOnStage), ct);

        _isOnScreen = true;
        _isWalking = false;

        if (_speakerSO.FloatingConfig is { Enabled: true })
            StartFloating();
    }

    public async UniTask WalkOffScreen(CancellationToken ct = default)
    {
        _isWalking = true;
        await StopFloatingAsync();
        _isOnScreen = false;
        _spriteRenderer.flipX = true;

        await WalkAsync(transform.localPosition, ToLocal(_edgeAnchor.PositionOffStage), ct);
        _isWalking = false;
    }

    private void ApplySpriteScale(Sprite sprite)
    {
        if (!sprite)
            throw new ArgumentNullException(nameof(sprite));

        if (_config.TargetHeightUnits <= 0f)
            throw new ArgumentOutOfRangeException(nameof(_config.TargetHeightUnits));

        float scale = _config.TargetHeightUnits / sprite.bounds.size.y;
        _spriteRenderer.transform.localScale = new Vector3(scale, scale, 1f);
        _reflectionRenderer.transform.localScale = new Vector3(scale, Mathf.Sign(_reflectionRenderer.transform.localScale.y) * scale, 1f);
    }

    private Vector3 ToLocal(Vector3 worldPosition)
    {
        return transform.parent != null ? transform.parent.InverseTransformPoint(worldPosition) : worldPosition;
    }

    private async UniTask WalkAsync(Vector3 start, Vector3 end, CancellationToken ct)
    {
        float elapsed = 0f;
        float speed = 1f;
        CancellationToken destroyToken = this.GetCancellationTokenOnDestroy();

        while (elapsed < _config.MoveDurationSecs)
        {
            if (ct.IsCancellationRequested)
                speed = 8f;

            elapsed += Time.deltaTime * speed;

            float alpha = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(elapsed / _config.MoveDurationSecs));
            float bob = Mathf.Sin(elapsed * _config.WalkBobFrequency) * _config.WalkBobAmplitude
                * Mathf.Clamp01((1f - alpha) / 0.3f);

            transform.localPosition = Vector3.Lerp(start, end, alpha);
            _visualRoot.localRotation = _visualRootRestRotation * Quaternion.Euler(0f, 0f, bob);

            await UniTask.Yield(PlayerLoopTiming.Update, destroyToken);
        }

        transform.localPosition = end;
        _visualRoot.localRotation = _visualRootRestRotation;
    }

    private void StartFloating()
    {
        StopFloating();
        _floatIntensity = 0f;
        _floatFadingOut = false;
        _floatCts = new CancellationTokenSource();
        FloatLoop(_floatCts.Token).Forget();
    }

    private async UniTask StopFloatingAsync()
    {
        if (_floatCts == null)
            return;

        _floatFadingOut = true;
        await UniTask.WaitUntil(() => _floatCts == null || _floatIntensity <= 0f, PlayerLoopTiming.Update);
        StopFloating();
    }

    private void StopFloating()
    {
        if (_floatCts == null)
            return;

        _floatCts.Cancel();
        _floatCts.Dispose();
        _floatCts = null;

        _visualRoot.localPosition = _visualRootRestPosition;
        _visualRoot.localRotation = _visualRootRestRotation;
        _reflectionRenderer.transform.localPosition = _reflectionRestPosition;
        _reflectionRenderer.transform.localRotation = _reflectionRestRotation;
    }

    private async UniTaskVoid FloatLoop(CancellationToken ct)
    {
        SpeakerFloatingConfig config = _speakerSO.FloatingConfig;
        float elapsed = 0f;

        while (!ct.IsCancellationRequested)
        {
            elapsed += Time.deltaTime;

            float target = _floatFadingOut ? 0f : 1f;
            _floatIntensity = Mathf.MoveTowards(_floatIntensity, target, Time.deltaTime / _config.FloatTransitionSecs);

            float yOffset = Mathf.Sin(elapsed * config.Frequency * Mathf.PI * 2f) * config.Amplitude * _floatIntensity;
            float sway = Mathf.Sin(elapsed * config.SwayFrequency * Mathf.PI * 2f) * config.SwayAngle * _floatIntensity;

            _visualRoot.localPosition = _visualRootRestPosition + new Vector3(0f, yOffset, 0f);
            _visualRoot.localRotation = _visualRootRestRotation * Quaternion.Euler(0f, 0f, sway);
            _reflectionRenderer.transform.localPosition = _reflectionRestPosition + new Vector3(0f, -2f * yOffset, 0f);
            _reflectionRenderer.transform.localRotation = _reflectionRestRotation * Quaternion.Euler(0f, 0f, -2f * sway);

            await UniTask.Yield(PlayerLoopTiming.Update, ct);
        }
    }
}
