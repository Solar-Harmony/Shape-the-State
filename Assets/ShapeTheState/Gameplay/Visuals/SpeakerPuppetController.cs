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

    private float _xPositionOnStage;
    private float _xPositionOffStage;
    private SpeakerSO _currentSpeaker;
    private ISpeakerVisuals _currentVisuals;
    private Bounds _currentPuppetBounds;
    private Bounds _cameraBounds;

    public void RecreateSpeakerVisuals(SpeakerSO speaker)
    {
        _currentSpeaker = speaker;
        
        _currentVisuals?.Dispose();
        _currentVisuals = speaker.UseSkinnedMesh ? new SkinnedMeshSpeaker() : new SpriteSpeaker();
        _currentVisuals.Initialize(_visualRoot, speaker);
        
        _currentPuppetBounds = ComputePuppetBounds(_visualRoot);
        
        _cameraBounds = ComputeCameraBounds();
        _xPositionOnStage = _cameraBounds.center.x + _cameraBounds.extents.x - _currentPuppetBounds.extents.x;
        _xPositionOffStage = _cameraBounds.center.x + _cameraBounds.extents.x + _currentPuppetBounds.extents.x;
    }

    private void OnDrawGizmos()
    {
        if (_showGizmos)
        {
            Gizmos.color = Color.deepSkyBlue;
            Gizmos.DrawWireSphere(_visualRoot.position, 0.25f);
            Gizmos.DrawWireCube(_visualRoot.position, _currentPuppetBounds.size);
            Gizmos.color = Color.blueViolet;
            Gizmos.DrawWireSphere(new Vector3(_xPositionOnStage, _yPositionBase, 0f), 0.2f);
            Gizmos.color = Color.crimson;
            Gizmos.DrawWireSphere(new Vector3(_xPositionOffStage, _yPositionBase, 0f), 0.2f);
        }
    }

    public async UniTask WalkOnScreenAsync(CancellationToken ct = default)
    {
        var start = new Vector2(_xPositionOffStage, _yPositionBase);
        var destination = new Vector2(_xPositionOnStage, _yPositionBase);
        await WalkAsync(start, destination, ct);
    }

    public async UniTask WalkOffScreenAsync(CancellationToken ct = default)
    {
        var start = new Vector2(_xPositionOnStage, _yPositionBase);
        var destination = new Vector2(_xPositionOffStage, _yPositionBase);
        await WalkAsync(start, destination, ct, flip: true);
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
}