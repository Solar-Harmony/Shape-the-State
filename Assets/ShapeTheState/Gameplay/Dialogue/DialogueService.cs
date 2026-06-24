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
        
        public async Task RunDialogue(DialogueSequenceSO sequence)
        {
            foreach (var line in sequence.Lines)
            {
                if (OnShowMessageRequested != null)
                {
                    await OnShowMessageRequested.Invoke(line.SpeakerSO.Name, line.Prompt);
                }
                await _dialogueInput.WaitForAcknowledgementAsync();
            }
            
            OnHideRequested?.Invoke();
        }
    }
}