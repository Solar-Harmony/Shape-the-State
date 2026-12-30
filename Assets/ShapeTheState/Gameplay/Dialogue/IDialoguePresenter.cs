using System.Threading;
using Cysharp.Threading.Tasks;
using UnityEngine.Localization;

namespace ShapeTheState.Gameplay;

public interface IDialoguePresenter
{
    UniTask ShowMessageAsync(DialogueLineData info, CancellationToken skipAnimationToken);
    UniTask UpdateChoices(LocalizedString[] choices);
    void HideChoices();
    void HideMessage();
}
