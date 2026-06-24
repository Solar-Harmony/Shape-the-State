using System;
using System.Threading.Tasks;
using ShapeTheState.Gameplay.Events;
using Zenject;

namespace BoleteHell.Utils.Advisor
{
    public class SpeechBubbleVM : IInitializable, IDisposable
    {
        [Inject] private DialogueService _dialogueService;
        [Inject] private SpeechBubble _speechBubble;

        public void Initialize()
        {
            _dialogueService.OnShowMessageRequested += HandleShowMessage;
            _dialogueService.OnHideRequested += HandleHide;
        }

        public void Dispose()
        {
            _dialogueService.OnShowMessageRequested -= HandleShowMessage;
            _dialogueService.OnHideRequested -= HandleHide;
        }

        private async Task HandleShowMessage(string speakerName, string message)
        {
            await _speechBubble.ShowMessageAsync(speakerName, message);
        }

        private void HandleHide()
        {
            _speechBubble.Hide();
        }
    }
}