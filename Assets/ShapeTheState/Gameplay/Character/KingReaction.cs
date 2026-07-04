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
    
    [Inject] private DialogueService _dialogueService;
    
    private CancellationTokenSource _reactionCts;
    
    private void Start()
    {
        _dialogueService.OnChoiceMade += OnChoiceMade;
    }
    
    private void OnDestroy()
    {
        _dialogueService.OnChoiceMade -= OnChoiceMade;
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
