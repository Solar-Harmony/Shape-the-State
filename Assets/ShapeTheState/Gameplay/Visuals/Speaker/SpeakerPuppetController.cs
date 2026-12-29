using System;
using System.Threading;
using Cysharp.Threading.Tasks;
using ShapeTheState.Gameplay.Character;
using ShapeTheState.Gameplay.Dialogue.Sequence;
using ShapeTheState.Gameplay.Visuals.Speaker;
using UnityEngine;
using Zenject;

namespace ShapeTheState.Gameplay.Visuals;

public class SpeakerPuppetController : MonoBehaviour
{
    [SerializeField] private Transform _visualRoot;
    [SerializeField] private Transform _speechBubble;
    [SerializeField] private bool _showGizmos;
    
    [Inject] private SpriteSpeakerControllerConfig _config;
    [Inject] private SpeakerPuppetHoverService _hover;
    [Inject] private ViewportAnchorService _viewportService;
    [Inject] private Camera _camera;
    [Inject] private UIDocumentBoundsProvider _uiBoundsProvider;
    [Inject] private RenderBoundsProvider _renderBoundsProvider;

    private Vector2 _positionOnStage;
    private Vector2 _positionOffStage;
    private SpeakerSO _currentSpeaker;
    private ISpeakerVisuals _currentVisuals;
    private Bounds _cameraBounds;
    private Bounds _currentPuppetBounds;
    private Bounds _speechBubbleBounds;
    private bool _isWalking = false;
    private bool _isOnStage = false;

    private void Start()
    {
        _speechBubbleBounds = _uiBoundsProvider.ComputeBounds(_speechBubble);
    }

    private void LateUpdate()
    {
        if (!_viewportService.IsAnchoringEnabled)
            return;

        ComputePuppetPositions(ref _positionOnStage, ref _positionOffStage);

        if (_isOnStage && !_isWalking)
        {
            SetVisualPosition(_positionOnStage + _hover.PositionOffset);
            _visualRoot.localRotation = _hover.RotationOffset;
        }
    
        RepositionSpeechBubble();
    }

    private void RepositionSpeechBubble()
    {
        Vector2 offset = _config.BaseRestPositionOffset + new Vector2(0.0f, _speechBubbleBounds.extents.y + _currentPuppetBounds.size.y);
        _speechBubble.position = _viewportService.ComputeAnchorPosition(_camera, _speechBubbleBounds.extents, offset, AnchorSide.Right, AnchorPlacement.Inside);

        if (_currentSpeaker != null)
        {
            _speechBubble.position += (Vector3)_currentSpeaker.SpeechBubblePositionOffset;
        }
    }

#if UNITY_EDITOR
    private void OnDrawGizmos()
    {
        if (_showGizmos)
        {
            Gizmos.color = Color.deepSkyBlue;
            Gizmos.DrawWireSphere(_visualRoot.position, 0.25f);
            Gizmos.DrawWireCube(_visualRoot.position, _currentPuppetBounds.size);
            Gizmos.color = Color.blueViolet;
            Gizmos.DrawWireSphere(_positionOnStage, 0.2f);
            Gizmos.color = Color.crimson;
            Gizmos.DrawWireSphere(_positionOffStage, 0.2f);
        }
    }
#endif

    public void RecreateSpeakerVisuals(SpeakerSO speaker)
    {
        _currentSpeaker = speaker;
        
        _currentVisuals?.Dispose();
        _visualRoot.position = new Vector3(0f, 0f, _visualRoot.position.z);
        _visualRoot.localRotation = Quaternion.identity;
        _visualRoot.localScale = Vector3.one;
        
        _currentVisuals = new SpriteSpeaker();
        _currentVisuals.Initialize(_visualRoot, speaker);
        
        _currentPuppetBounds = _renderBoundsProvider.ComputeBounds(_visualRoot);
        _currentPuppetBounds = ApplyDesiredPuppetHeight(_currentPuppetBounds);
        
        ComputePuppetPositions(ref _positionOnStage, ref _positionOffStage);
    }

    public async UniTask WalkOnScreenAsync(CancellationToken ct = default)
    {
        await WalkAsync(_positionOffStage, () => _positionOnStage, ct);
        _hover.Start(_currentSpeaker.HoverConfig);
    }

    public async UniTask WalkOffScreenAsync(CancellationToken ct = default)
    {
        await _hover.SettleAsync();
        await WalkAsync(_positionOnStage, () => _positionOffStage, ct, flip: true);
    }

    private async UniTask WalkAsync(Vector2 start, Func<Vector2> end, CancellationToken ct, bool flip = false)
    {
        _isWalking = true;
        _currentVisuals.OnWalkStart(flip);
        
        float t = 0.0f;
        while (t < _config.WalkDurationSecs)
        {
            if (!_viewportService.IsAnchoringEnabled)
            {
                await UniTask.Yield(PlayerLoopTiming.Update, this.GetCancellationTokenOnDestroy());
                continue;
            }

            float timeScale = ct.IsCancellationRequested ? _config.WalkAnimSkipSpeedMultiplier : 1.0f;
            t += Time.deltaTime * timeScale;
            
            float a = Mathf.SmoothStep(0.0f, 1.0f, t / _config.WalkDurationSecs);
            SetVisualPosition(Vector2.Lerp(start, end(), a) + _hover.PositionOffset);
            _visualRoot.localRotation = _hover.RotationOffset;
                
            float bob = Mathf.Sin(t * _config.WalkBobFrequency) * _config.WalkBobAmplitude * Mathf.Clamp01((1f - a) / 0.3f);
            _visualRoot.localRotation *= Quaternion.Euler(0f, 0f, bob);
            
            await UniTask.Yield(PlayerLoopTiming.Update, this.GetCancellationTokenOnDestroy());
        }
        
        _currentVisuals.OnWalkEnd();
        _isOnStage = !flip;
        _isWalking = false;
    }

    private void SetVisualPosition(Vector2 position)
    {
        _visualRoot.position = new Vector3(position.x, position.y, _visualRoot.position.z);
    }

    private Bounds ApplyDesiredPuppetHeight(Bounds bounds)
    {
        float desiredHeightMeters = _currentSpeaker.OverrideHeight ? _currentSpeaker.HeightMeters : _config.DefaultHeightMeters;
        float desiredHeight = desiredHeightMeters * _config.MetersPerUnit;
        if (desiredHeight <= 0f)
            throw new InvalidOperationException($"{name}: invalid desired height: {desiredHeight}");
        
        float heightScale = desiredHeight / bounds.size.y;
        _visualRoot.localScale *= heightScale;
        return bounds with { size = bounds.size * heightScale };
    }
    
    private void ComputePuppetPositions(ref Vector2 positionOnStage, ref Vector2 positionOffStage)
    {
        if (_currentSpeaker == null)
            return;
        
        Vector2 offset = _config.BaseRestPositionOffset + _currentSpeaker.PositionOffset;
        positionOnStage = _viewportService.ComputeAnchorPosition(_camera, _currentPuppetBounds.extents, offset, AnchorSide.Right, AnchorPlacement.Inside);
        positionOffStage = _viewportService.ComputeAnchorPosition(_camera, _currentPuppetBounds.extents, offset, AnchorSide.Right, AnchorPlacement.Outside);
    }
    
    private void OnDestroy()
    {
        _currentVisuals?.Dispose();
        _hover.Cancel();
    }
}