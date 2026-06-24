using System;
using System.Threading;
using Cysharp.Threading.Tasks;
using ShapeTheState.Gameplay.Input;
using Zenject;

namespace ShapeTheState.Gameplay.Events
{
    public class DialogueService
    {
        [Inject] private DialogueInputController _dialogueInput;

        public delegate UniTask SpeakDialogueDelegate(string speakerName, string message, CancellationToken skipAnimationToken);
        public event SpeakDialogueDelegate OnShowMessageRequested = delegate { return UniTask.CompletedTask; };
        public event Action OnHideRequested;
        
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
            using var skipAnimationCts = new CancellationTokenSource();
            _dialogueInput.WaitAndCancelAsync(skipAnimationCts).Forget();
            await OnShowMessageRequested.Invoke(line.SpeakerSO.Name, line.Prompt, skipAnimationCts.Token);
            skipAnimationCts.Cancel();
        }
    }
}