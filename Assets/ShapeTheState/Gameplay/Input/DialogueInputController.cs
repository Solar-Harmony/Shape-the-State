using System;
using System.Threading.Tasks;
using UnityEngine.InputSystem;
using Zenject;

namespace ShapeTheState.Gameplay.Input
{
    public class DialogueInputController : IInitializable, IDisposable
    {
        [Inject] private InputRouter _input;
        private TaskCompletionSource<bool> _acknowledgeTcs;
        
        public void Initialize()
        {
            _input.Actions.Player.Acknowledge.performed += OnAcknowledgeDialogue;
        }
        
        // Wait for the player to confirm.
        public async Task WaitForAcknowledgementAsync()
        {
            CancelPendingAcknowledgement();
            
            // Wait a frame to clear any input system buffers/double-fires
            await Task.Yield();
            
            _acknowledgeTcs = new TaskCompletionSource<bool>();
            await _acknowledgeTcs.Task;
        }

        public void CancelPendingAcknowledgement()
        {
            if (_acknowledgeTcs != null)
            {
                _acknowledgeTcs.TrySetCanceled();
                _acknowledgeTcs = null;
            }
        }

        private void OnAcknowledgeDialogue(InputAction.CallbackContext ctx)
        {
            if (_acknowledgeTcs != null && !_acknowledgeTcs.Task.IsCompleted)
            {
                _acknowledgeTcs.TrySetResult(true);
                _acknowledgeTcs = null;
            }
        }

        public void Dispose()
        {
            _input.Actions.Player.Acknowledge.performed -= OnAcknowledgeDialogue;
        }
    }
}