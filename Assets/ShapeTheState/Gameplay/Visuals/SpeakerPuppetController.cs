using System;
using System.Linq;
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
    [SerializeField] private float _yPositionBase;
    [SerializeField] private bool _showGizmos;
    [Inject] private SpriteSpeakerControllerConfig _config;

    private Vector2 _positionOnStage;
    private Vector2 _positionOffStage;
    private SpeakerSO _currentSpeaker;
    private ISpeakerVisuals _currentVisuals;
    private Bounds _currentPuppetBounds;
    private Bounds _cameraBounds;
    private Camera _camera;
    private bool _isWalking = false;
    private bool _isOnStage = false;

    private void Awake()
    {
        _camera = Camera.main;
    }

    private void LateUpdate()
    {
        _cameraBounds = ComputeCameraBounds();
        ComputePuppetPositions(out _positionOnStage, out _positionOffStage);

        if (_isOnStage && !_isWalking)
        {
            _visualRoot.position = _positionOnStage;
        }
    }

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

    public void RecreateSpeakerVisuals(SpeakerSO speaker)
    {
        _currentSpeaker = speaker;
        
        _currentVisuals?.Dispose();
        _visualRoot.localScale = Vector3.one;
        _visualRoot.localPosition = Vector3.zero;
        _visualRoot.localRotation = Quaternion.identity;
        
        _currentVisuals = speaker.UseSkinnedMesh ? new SkinnedMeshSpeaker() : new SpriteSpeaker();
        _currentVisuals.Initialize(_visualRoot, speaker);
        
        _currentPuppetBounds = ComputePuppetBounds(_visualRoot);
        _currentPuppetBounds = ApplyDesiredPuppetHeight(_currentPuppetBounds);
        _cameraBounds = ComputeCameraBounds();
        
        ComputePuppetPositions(out _positionOnStage, out _positionOffStage);
    }

    public async UniTask WalkOnScreenAsync(CancellationToken ct = default)
    {
        await WalkAsync(_positionOffStage, () => _positionOnStage, ct);
    }

    public async UniTask WalkOffScreenAsync(CancellationToken ct = default)
    {
        await WalkAsync(_positionOnStage, () => _positionOffStage, ct, flip: true);
    }

    private async UniTask WalkAsync(Vector2 start, Func<Vector2> end, CancellationToken ct, bool flip = false)
    {
        _isWalking = true;
        _currentVisuals.OnWalkStart(flip);
        
        float t = 0.0f;
        while (t < _config.WalkDurationSecs)
        {
            float timeScale = ct.IsCancellationRequested ? _config.WalkAnimSkipSpeedMultiplier : 1.0f;
            t += Time.deltaTime * timeScale;
            
            float a = t / _config.WalkDurationSecs;
            _visualRoot.position = Vector2.Lerp(start, end(), a);
            
            await UniTask.Yield(PlayerLoopTiming.Update, this.GetCancellationTokenOnDestroy());
        }
        
        _currentVisuals.OnWalkEnd();
        _isOnStage = !flip;
        _isWalking = false;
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
    
    private static Bounds ComputePuppetBounds(Transform obj)
    {
        return obj
            .GetComponentsInChildren<Renderer>()
            .Select(c => c.bounds)
            .Aggregate((b1, b2) =>
            {
                b1.Encapsulate(b2);
                return b1;
            });
    }

    private Bounds ComputeCameraBounds()
    {
        float height = _camera.orthographicSize * 2f;
        float width = height * _camera.aspect;
        Vector3 center = _camera.transform.position;
        
        return new Bounds(center, new Vector3(width, height, 0f));
    }
    
    private void ComputePuppetPositions(out Vector2 positionOnStage, out Vector2 positionOffStage)
    {
        float xPositionOnStage = _cameraBounds.center.x + _cameraBounds.extents.x - _currentPuppetBounds.extents.x;
        float xPositionOffStage = _cameraBounds.center.x + _cameraBounds.extents.x + _currentPuppetBounds.extents.x;
        float yPosition = _yPositionBase + _currentPuppetBounds.extents.y;

        positionOnStage = new Vector2(xPositionOnStage, yPosition);
        positionOffStage = new Vector2(xPositionOffStage, yPosition);
    }
}