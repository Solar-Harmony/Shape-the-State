using System;
using System.Linq;
using System.Threading;
using BoleteHell.Utils.Advisor;
using Cysharp.Threading.Tasks;
using ShapeTheState.Gameplay.Dialogue;
using ShapeTheState.Gameplay.Input;
using UnityEngine;
using Zenject;

namespace ShapeTheState.Gameplay.Events
{
    public class DialogueService
    {
        [Inject] private DialogueInputController _dialogueInput;
        [Inject] private SideEffectsService _sideEffects;
        [Inject] private DialogueHistoryService _historyService;

        public delegate UniTask SpeakDialogueDelegate(MessageInfo info, CancellationToken skipAnimationToken);
        public event SpeakDialogueDelegate OnShowMessageRequested;
        public event Action OnInvalidChoice;
        public event Action OnHideRequested;
        
        public async UniTask RunDialogueAsync(DialogueSequenceSO sequence)
        {
            Debug.Assert(sequence);
            Debug.Assert(sequence.SpeakerSO, "Sequence has no speaker!");
            
            foreach (var line in sequence.Lines)
            {
                await SpeakDialogueLineAsync(sequence.SpeakerSO, line);

                if (line.Choices.Length == 0)
                {
                    await _dialogueInput.WaitForConfirmAsync();
                }
                else
                {
                    int choiceIdx = await GetChoiceAsync(line);
                    DialogueChoice choice = line.Choices[choiceIdx];

                    foreach (var sideEffect in choice.SideEffects)
                    {
                        _sideEffects.Execute(sideEffect);
                    }
                }
            }
            
            _historyService.RecordPlayed(sequence);
            OnHideRequested?.Invoke();
        }

        private async UniTask<int> GetChoiceAsync(DialogueLine line)
        {
            while (true)
            {
                int choice = await _dialogueInput.WaitForChooseAsync();
                if (choice >= 0 && choice < line.Choices.Length)
                    return choice;
                        
                OnInvalidChoice?.Invoke();
            }
        }

        private async UniTask SpeakDialogueLineAsync(SpeakerSO speaker, DialogueLine line)
        {
            using var skipAnimationCts = new CancellationTokenSource();
            _dialogueInput.WaitForConfirmAndCancelAsync(skipAnimationCts).Forget();
            if (OnShowMessageRequested != null)
            {
                MessageInfo info = new(speaker.Name, line.Prompt, GetChoiceNames(line));
                await OnShowMessageRequested.Invoke(info, skipAnimationCts.Token);
            }
            skipAnimationCts.Cancel();
        }

        private string[] GetChoiceNames(DialogueLine line)
        {
            return line.Choices.Length == 0 
                ? new[] { "ENTER to continue" } 
                : line.Choices.Select(x => x.Prompt).ToArray();
        }
    }
}