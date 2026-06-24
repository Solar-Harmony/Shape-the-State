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
        private Channel<AsyncUnit> _channel;
        
        public void Initialize()
        {
            _input.Actions.Player.Acknowledge.performed += OnConfirmDialogue;
            _channel = Channel.CreateSingleConsumerUnbounded<AsyncUnit>();
        }
        
        public async UniTask WaitForConfirmAsync(CancellationToken cancellationToken = default)       
        {
            while (_channel.Reader.TryRead(out _)) {}
            await _channel.Reader.ReadAsync(cancellationToken);
        }

        public async UniTask WaitAndCancelAsync(CancellationTokenSource cts)
        {
            await WaitForConfirmAsync(cts.Token).SuppressCancellationThrow();
            cts.Cancel();
        }
        
        private void OnConfirmDialogue(InputAction.CallbackContext ctx)
        {
            _channel.Writer.TryWrite(AsyncUnit.Default);
        }

        public void Dispose()
        {
            _input.Actions.Player.Acknowledge.performed -= OnConfirmDialogue;
        }
    }
}