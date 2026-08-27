using System.Threading;
using Cysharp.Threading.Tasks;
using ShapeTheState.Gameplay.Character;
using ShapeTheState.Gameplay.Dialogue;
using UnityEngine.Localization;

namespace ShapeTheState.UI.Dialogue;

public class DialogueUIPresenter(
    SpeechBubbleView speechBubble,
    IView<string[]> playerChoices,
    SpriteSpeakerController speakerMovement
) : IDialoguePresenter, IPresenter
{
    private static readonly LocalizedString EnterToSkip = new("GeneralGameplay", "UI.SpeechBubble.EnterToSkip");
    private static readonly LocalizedString WaitingForChoice = new("GeneralGameplay", "UI.SpeechBubble.WaitingForChoice");
    private static readonly LocalizedString EnterToContinue = new("GeneralGameplay", "UI.SpeechBubble.EnterToContinue");

    public async UniTask ShowMessageAsync(DialogueLineData info, CancellationToken skipAnimationToken)
    {
        string speakerName = await info.SpeakerName.GetLocalizedStringAsync();
        string message = await info.Message.GetLocalizedStringAsync();

        string[] choices = new string[info.Choices.Length];
        for (int i = 0; i < choices.Length; i++)
            choices[i] = await info.Choices[i].GetLocalizedStringAsync();

        var viewData = new DialogueLineViewData(
            speakerName,
            message,
            choices,
            await EnterToSkip.GetLocalizedStringAsync(),
            await WaitingForChoice.GetLocalizedStringAsync(),
            await EnterToContinue.GetLocalizedStringAsync());

        playerChoices.Show(choices);
        await speechBubble.ShowMessageAsync(viewData, skipAnimationToken, speakerMovement.SetMouthOpen);
    }

    public async UniTask UpdateChoices(LocalizedString[] choices)
    {
        string[] names = new string[choices.Length];
        for (int i = 0; i < names.Length; i++)
            names[i] = await choices[i].GetLocalizedStringAsync();

        playerChoices.Show(names);
    }

    public void HideChoices() => playerChoices.Hide();

    public void HideMessage()
    {
        speechBubble.HideMessage();
        playerChoices.Hide();
    }
}
