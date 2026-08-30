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

[ExecuteAlways]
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
        await WalkAsync(_positionOffStage, _positionOnStage, ct);
    }

    public async UniTask WalkOffScreenAsync(CancellationToken ct = default)
    {
        await WalkAsync(_positionOnStage, _positionOffStage, ct, flip: true);
    }

    private async UniTask WalkAsync(Vector2 start, Vector2 end, CancellationToken ct, bool flip = false)
    {
        _currentVisuals.OnWalkStart(flip);
        
        float t = 0.0f;
        while (t < _config.WalkDurationSecs)
        {
            float timeScale = ct.IsCancellationRequested ? _config.WalkAnimSkipSpeedMultiplier : 1.0f;
            t += Time.deltaTime * timeScale;
            
            float a = t / _config.WalkDurationSecs;
            Vector2 pos = Vector2.Lerp(start, end, a);
            _visualRoot.position = pos;
            
            await UniTask.Yield(PlayerLoopTiming.Update, this.GetCancellationTokenOnDestroy());
        }
        
        _currentVisuals.OnWalkEnd();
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

    private static Bounds ComputeCameraBounds()
    {
        Camera cam = Camera.main!;
        float height = cam.orthographicSize * 2f;
        float width = height * cam.aspect;
        Vector3 center = cam.transform.position;
        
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