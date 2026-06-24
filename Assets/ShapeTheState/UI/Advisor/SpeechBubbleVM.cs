using System;
using Cysharp.Threading.Tasks;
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
            _dialogueService.OnSkipRequested += HandleSkip;
        }

        public void Dispose()
        {
            _dialogueService.OnShowMessageRequested -= HandleShowMessage;
            _dialogueService.OnHideRequested -= HandleHide;
            _dialogueService.OnSkipRequested -= HandleSkip;
        }

        private async UniTask HandleShowMessage(string speakerName, string message)
        {
            await _speechBubble.ShowMessageAsync(speakerName, message);
        }

        private void HandleHide()
        {
            _speechBubble.Hide();
        }

        private void HandleSkip()
        {
            _speechBubble.SkipTypewriting();
        }
    }
}