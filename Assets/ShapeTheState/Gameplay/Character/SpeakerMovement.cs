using ArtificeToolkit.Attributes;
using Cysharp.Threading.Tasks;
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

    public void SetSprite(Sprite sprite)
    {
        _spriteRenderer.sprite = sprite;
        _reflectionRenderer.sprite = sprite;
    }

    public async UniTask WalkOnScreen()
    {
        _spriteRenderer.flipX = false;
        await WalkToPositionAsync(_offScreenPosition.position, _onScreenPosition.position);
    }

    public async UniTask WalkOffScreen()
    {
        _spriteRenderer.flipX = true;
        await WalkToPositionAsync(_onScreenPosition.position, _offScreenPosition.position);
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
            Quaternion newRotation = Quaternion.Euler(0f, 0f, rotationZ);
                
            transform.SetPositionAndRotation(newPosition, newRotation);
            await UniTask.Yield(PlayerLoopTiming.Update, this.GetCancellationTokenOnDestroy());
        }
            
        transform.position = end;
        transform.localRotation = Quaternion.identity;
    }
}