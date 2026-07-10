using System;
using System.Threading;
using Cysharp.Threading.Tasks;
using ShapeTheState.Gameplay.Dialogue;
using UnityEngine;
using Zenject;

namespace ShapeTheState.Gameplay.Character;

public class KingReaction : MonoBehaviour
{
    [SerializeField] private SpriteRenderer _spriteRenderer;
    [SerializeField] private Sprite _approveSprite;
    [SerializeField] private Sprite _disapproveSprite;
    [SerializeField] private float _reactionDuration = 0.5f;
    [SerializeField] private float _throneEdgeOffset;
    
    [Inject] private DialoguePlayer _dialoguePlayer;
    
    private CancellationTokenSource _reactionCts;
    
    private void Awake()
    {
        transform.position = CalculateThronePosition();
    }
    
    private Vector3 CalculateThronePosition()
    {
        Camera cam = Camera.main;
        float leftEdgeX = cam.transform.position.x - cam.orthographicSize * cam.aspect;

        Bounds bounds = _spriteRenderer.bounds;
        float halfWidth = bounds.extents.x;
        float localOffsetX = bounds.center.x - transform.position.x;

        float throneX = leftEdgeX + halfWidth - localOffsetX + _throneEdgeOffset;
        return new Vector3(throneX, transform.position.y, transform.position.z);
    }
    
    private void Start()
    {
        _dialoguePlayer.OnChoiceMade += OnChoiceMade;
    }
    
    private void OnDestroy()
    {
        _dialoguePlayer.OnChoiceMade -= OnChoiceMade;
    }
    
    private void OnChoiceMade(int choiceIndex)
    {
        if (_spriteRenderer == null)
            return;
        
        _reactionCts?.Cancel();
        _reactionCts = new CancellationTokenSource();
        
        var sprite = choiceIndex == 0 ? _approveSprite : _disapproveSprite;
        ReactAsync(sprite, _reactionCts.Token).Forget();
    }
    
    private async UniTaskVoid ReactAsync(Sprite sprite, CancellationToken ct)
    {
        var previousSprite = _spriteRenderer.sprite;
        _spriteRenderer.sprite = sprite;
        
        await UniTask.Delay(TimeSpan.FromSeconds(_reactionDuration), cancellationToken: ct)
            .SuppressCancellationThrow();
        
        if (!ct.IsCancellationRequested)
            _spriteRenderer.sprite = previousSprite;
    }
}
