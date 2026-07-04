using System.Threading;
using ArtificeToolkit.Attributes;
using Cysharp.Threading.Tasks;
using ShapeTheState.Gameplay.Dialogue.Sequence;
using UnityEngine;

namespace ShapeTheState.Gameplay.Character;

public class SpeakerMovement : MonoBehaviour
{
    [SerializeField]
    private SpriteRenderer _spriteRenderer;
    
    [SerializeField]
    private SpriteRenderer _reflectionRenderer;
        
    [SerializeField]
    private Transform _onScreenPosition;
        
    [SerializeField]
    private Transform _offScreenPosition;
        
    [SerializeField] [MeasureUnit("s")]
    private float _moveDurationSecs;
        
    [BoxGroup("Bobbing")]
    [SerializeField]
    private float _walkBobAmplitude;
        
    [BoxGroup("Bobbing")]
    [SerializeField]
    private float _walkBobFrequency;
    
    [BoxGroup("Sizing")]
    [SerializeField] [MeasureUnit("u")]
    private float _targetHeightUnits = 8.5f;
    
    private Sprite _closedMouthSprite;
    private Sprite _openMouthSprite;
    
    private Vector3 _spriteRestPosition;
    private Quaternion _spriteRestRotation;
    private Vector3 _reflectionRestPosition;
    private Quaternion _reflectionRestRotation;
    private CancellationTokenSource _floatCts;
    private SpeakerSO.FloatConfig _floatConfig;
    private Vector3 _positionOffset;
    
    [BoxGroup("Floating")]
    [SerializeField] [MeasureUnit("s")]
    private float _floatTransitionSecs = 0.25f;
    
    private float _floatIntensity;
    private bool _floatFadingOut;

    private void Awake()
    {
        _spriteRestPosition = _spriteRenderer.transform.localPosition;
        _spriteRestRotation = _spriteRenderer.transform.localRotation;
        _reflectionRestPosition = _reflectionRenderer.transform.localPosition;
        _reflectionRestRotation = _reflectionRenderer.transform.localRotation;
    }

    private void OnDestroy()
    {
        StopFloating();
    }

    public void SetSpeakingSprites(Sprite closedMouth, Sprite openMouth, SpeakerSO.FloatConfig floatConfig = null, Vector3 positionOffset = default)
    {
        _closedMouthSprite = closedMouth;
        _openMouthSprite = openMouth;
        _floatConfig = floatConfig;
        _positionOffset = positionOffset;
        _spriteRenderer.sprite = closedMouth;
        _reflectionRenderer.sprite = closedMouth;
        ApplySpriteScale(closedMouth);
    }

    private void ApplySpriteScale(Sprite sprite)
    {
        if (sprite == null || _targetHeightUnits <= 0f)
            return;
        
        float nativeHeight = sprite.bounds.size.y;
        if (nativeHeight <= 0f)
            return;
        
        float scale = _targetHeightUnits / nativeHeight;
        _spriteRenderer.transform.localScale = new Vector3(scale, scale, 1f);
        
        float reflectionScaleY = Mathf.Sign(_reflectionRenderer.transform.localScale.y) * scale;
        _reflectionRenderer.transform.localScale = new Vector3(scale, reflectionScaleY, 1f);
    }

    public void SetMouthOpen(bool open)
    {
        if (_openMouthSprite == null)
            return;
        
        Sprite target = open ? _openMouthSprite : _closedMouthSprite;
        _spriteRenderer.sprite = target;
        _reflectionRenderer.sprite = target;
    }

    public async UniTask WalkOnScreen()
    {
        _spriteRenderer.flipX = false;
        Vector3 target = _onScreenPosition.position + _positionOffset;
        await WalkToPositionAsync(_offScreenPosition.position, target);
        
        if (_floatConfig is { Enabled: true })
            StartFloating();
    }

    public async UniTask WalkOffScreen()
    {
        await StopFloatingAsync();
        _spriteRenderer.flipX = true;
        await WalkToPositionAsync(transform.position, _offScreenPosition.position);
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
        float elapsed = 0f;
        while (!ct.IsCancellationRequested)
        {
            elapsed += Time.deltaTime;
            
            float target = _floatFadingOut ? 0f : 1f;
            _floatIntensity = Mathf.MoveTowards(_floatIntensity, target, Time.deltaTime / _floatTransitionSecs);
            
            float yOffset = Mathf.Sin(elapsed * _floatConfig.Frequency * Mathf.PI * 2f) * _floatConfig.Amplitude * _floatIntensity;
            float sway = Mathf.Sin(elapsed * _floatConfig.SwayFrequency * Mathf.PI * 2f) * _floatConfig.SwayAngle * _floatIntensity;
            
            Vector3 pos = _spriteRestPosition + new Vector3(0f, yOffset, 0f);
            Quaternion rot = _spriteRestRotation * Quaternion.Euler(0f, 0f, sway);
            
            _spriteRenderer.transform.localPosition = pos;
            _spriteRenderer.transform.localRotation = rot;
            _reflectionRenderer.transform.localPosition = _reflectionRestPosition + new Vector3(0f, yOffset, 0f);
            _reflectionRenderer.transform.localRotation = _reflectionRestRotation * Quaternion.Euler(0f, 0f, sway);
            
            await UniTask.Yield(PlayerLoopTiming.Update, ct);
        }
    }

    private async UniTask WalkToPositionAsync(Vector2 start, Vector2 end)
    {
        float timeElapsedSecs = 0.0f;

        while (timeElapsedSecs < _moveDurationSecs)
        {
            timeElapsedSecs += Time.deltaTime;
                
            float alpha = timeElapsedSecs / _moveDurationSecs;
            alpha = Mathf.SmoothStep(0f, 1f, alpha);
            Vector3 newPosition = Vector3.Lerp(start, end, alpha);
                
            float rotationZ = Mathf.Sin(timeElapsedSecs * _walkBobFrequency) * _walkBobAmplitude;
            
            float bobFade = Mathf.Clamp01((1f - alpha) / 0.3f);
            rotationZ *= bobFade;
            
            Quaternion newRotation = Quaternion.Euler(0f, 0f, rotationZ);
                
            transform.SetPositionAndRotation(newPosition, newRotation);
            await UniTask.Yield(PlayerLoopTiming.Update, this.GetCancellationTokenOnDestroy());
        }
            
        transform.position = end;
        transform.localRotation = Quaternion.identity;
    }
}