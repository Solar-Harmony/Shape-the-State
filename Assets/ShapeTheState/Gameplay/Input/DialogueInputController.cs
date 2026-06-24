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
        public Task WaitForAcknowledgementAsync()
        {
            _acknowledgeTcs = new TaskCompletionSource<bool>();
            return _acknowledgeTcs.Task;
        }

        private void OnAcknowledgeDialogue(InputAction.CallbackContext ctx)
        {
            if (_acknowledgeTcs != null)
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