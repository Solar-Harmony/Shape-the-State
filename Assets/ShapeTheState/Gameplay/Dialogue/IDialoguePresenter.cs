using System.Threading;
using Cysharp.Threading.Tasks;

namespace ShapeTheState.Gameplay.Dialogue;

public interface IDialoguePresenter
{
    UniTask ShowMessageAsync(MessageInfo info, CancellationToken skipAnimationToken);                                                                                                                                                                                                                                          
    void HideMessage();       
}