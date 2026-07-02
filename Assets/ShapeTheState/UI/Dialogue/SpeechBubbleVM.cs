using System;
using System.Threading;
using Cysharp.Threading.Tasks;
using ShapeTheState.Gameplay.Dialogue;
using Zenject;

namespace ShapeTheState.UI.Dialogue
{
    public class SpeechBubbleVM(
        DialogueService dialogueService,
        SpeechBubble speechBubble
    ) : IInitializable, IDisposable
    {
        public void Initialize()
        {
            dialogueService.OnShowMessageRequested += HandleShowMessage;
            dialogueService.OnHideRequested += HandleHide;
        }

        public void Dispose()
        {
            dialogueService.OnShowMessageRequested -= HandleShowMessage;
            dialogueService.OnHideRequested -= HandleHide;
        }

        private async UniTask HandleShowMessage(MessageInfo info, CancellationToken skipAnimationToken)
        {
            await speechBubble.ShowMessageAsync(info, skipAnimationToken);
        }

        private void HandleHide()
        {
            speechBubble.Hide();
        }
    }
}