using System;
using System.Threading;
using System.Threading.Tasks;
using Cysharp.Threading.Tasks;
using UnityEngine.InputSystem;
using Zenject;

namespace ShapeTheState.Gameplay.Input
{
    public class DialogueInputController : IInitializable, IDisposable
    {
        [Inject] private InputRouter _input;
        private UniTaskCompletionSource _confirmTcs;
        
        public void Initialize()
        {
            _input.Actions.Player.Acknowledge.performed += OnConfirmDialogue;
        }
        
        public async UniTask WaitForConfirmAsync(CancellationToken cancellationToken = default)        {
            CancelPendingConfirm();
            
            await UniTask.NextFrame(cancellationToken);
            
            if (cancellationToken.IsCancellationRequested) 
                return;

            _confirmTcs = new UniTaskCompletionSource();
            await _confirmTcs.Task.AttachExternalCancellation(cancellationToken);
        }
        
        private void OnConfirmDialogue(InputAction.CallbackContext ctx)
        {
            if (_confirmTcs != null)
            {
                var temp = _confirmTcs;
                _confirmTcs = null; 
                temp.TrySetResult();
            }
        }
        
        private void CancelPendingConfirm()
        {
            if (_confirmTcs != null)
            {
                var temp = _confirmTcs;
                _confirmTcs = null;
                temp.TrySetCanceled();
            }
        }

        public void Dispose()
        {
            _input.Actions.Player.Acknowledge.performed -= OnConfirmDialogue;
        }
    }
}