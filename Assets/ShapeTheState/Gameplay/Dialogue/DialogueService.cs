using System;
using System.Threading.Tasks;
using ShapeTheState.Gameplay.Input;
using UnityEngine;
using Zenject;

namespace ShapeTheState.Gameplay.Events
{
    public class DialogueService
    {
        [Inject] private DialogueInputController _dialogueInput;
        
        public delegate Task ShowMessageDelegate(string speakerName, string message);
        public event ShowMessageDelegate OnShowMessageRequested;
        public event Action OnHideRequested;
        public event Action OnSkipRequested;
        
        public async Task RunDialogue(DialogueSequenceSO sequence)
        {
            foreach (var line in sequence.Lines)
            {
                var showTask = Task.CompletedTask;
                if (OnShowMessageRequested != null)
                {
                    showTask = OnShowMessageRequested.Invoke(line.SpeakerSO.Name, line.Prompt);
                }

                // If the player acknowledges while typing, skip typing
                while (!showTask.IsCompleted)
                {
                    var inputTask = _dialogueInput.WaitForAcknowledgementAsync();
                    var completedTask = await Task.WhenAny(showTask, inputTask);

                    if (completedTask == inputTask)
                    {
                        OnSkipRequested?.Invoke();
                        // Once skipped, we wait for the showTask to finish (it will finish instantly)
                        await showTask;
                    }
                    else
                    {
                        // If showTask finished naturally, cancel the pending input task
                        _dialogueInput.CancelPendingAcknowledgement();
                    }
                }

                // Wait for one final acknowledgement after typing is done
                try
                {
                    await _dialogueInput.WaitForAcknowledgementAsync();
                }
                catch (OperationCanceledException)
                {
                    // This is expected if we call WaitForAcknowledgementAsync again immediately
                }
            }
            
            OnHideRequested?.Invoke();
        }
    }
}