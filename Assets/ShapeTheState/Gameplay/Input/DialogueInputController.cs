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
        private Channel<AsyncUnit> _confirmChannel;
        private Channel<int> _chooseChannel;
        
        public void Initialize()
        {
            _input.Actions.Player.Acknowledge.performed += OnConfirmDialogue;
            _input.Actions.Player.MakeChoice.performed += OnChooseOption;
            _confirmChannel = Channel.CreateSingleConsumerUnbounded<AsyncUnit>();
            _chooseChannel = Channel.CreateSingleConsumerUnbounded<int>();
        }
        
        public void Dispose()
        {
            _input.Actions.Player.Acknowledge.performed -= OnConfirmDialogue;
            _input.Actions.Player.MakeChoice.performed -= OnChooseOption;
        }
        
        private void OnConfirmDialogue(InputAction.CallbackContext ctx)
        {
            _confirmChannel.Writer.TryWrite(AsyncUnit.Default);
        }
        
        private void OnChooseOption(InputAction.CallbackContext ctx)
        {
            int index = (int)ctx.ReadValue<float>();
            _chooseChannel.Writer.TryWrite(index);
        }

        public async UniTask WaitForConfirmAsync(CancellationToken ct = default) => await WaitForInputAsync(_confirmChannel, ct);
        public async UniTask<int> WaitForChooseAsync(CancellationToken ct = default) => await WaitForInputAsync(_chooseChannel, ct);
        public async UniTask WaitForConfirmAndCancelAsync(CancellationTokenSource cts)
        {
            await WaitForInputAsync(_confirmChannel, cts.Token).SuppressCancellationThrow();
            cts.Cancel();
        }
        
        private async UniTask<T> WaitForInputAsync<T>(Channel<T> channel, CancellationToken cancellationToken)       
        {
            while (channel.Reader.TryRead(out _)) {}
            return await channel.Reader.ReadAsync(cancellationToken);
        }
    }
}