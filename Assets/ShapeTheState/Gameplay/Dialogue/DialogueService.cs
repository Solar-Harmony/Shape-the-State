using System;
using System.Threading;
using System.Threading.Tasks;
using Cysharp.Threading.Tasks;
using ShapeTheState.Gameplay.Input;
using Zenject;

namespace ShapeTheState.Gameplay.Events
{
    public class DialogueService
    {
        [Inject] private DialogueInputController _dialogueInput;
        
        public delegate UniTask ShowMessageDelegate(string speakerName, string message);
        public event ShowMessageDelegate OnShowMessageRequested;
        public event Action OnHideRequested;
        public event Action OnSkipRequested;
        
        public async UniTask RunDialogueAsync(DialogueSequenceSO sequence)
        {
            foreach (var line in sequence.Lines)
            {
                await SpeakDialogueLineAsync(line);
                await _dialogueInput.WaitForConfirmAsync();
            }
            
            OnHideRequested?.Invoke();
        }

        private async UniTask SpeakDialogueLineAsync(DialogueLine line)
        {
            using var cts = new CancellationTokenSource();
            var speakLineTask = (OnShowMessageRequested?.Invoke(line.SpeakerSO.Name, line.Prompt) ?? UniTask.CompletedTask).AsTask();
            var skipLineTask = _dialogueInput.WaitForConfirmAsync(cts.Token).SuppressCancellationThrow().AsTask();
            
            var completedTask = await Task.WhenAny(speakLineTask, skipLineTask);
            bool skipRequested = completedTask == skipLineTask;
            if (skipRequested)
            {
                OnSkipRequested?.Invoke();
            }
            
            cts.Cancel();
            await speakLineTask;
        }
    }
}