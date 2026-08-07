using System.Threading;
using Cysharp.Threading.Tasks;
using ShapeTheState.Gameplay.Character;
using ShapeTheState.Gameplay.Input;
using UnityEngine;

namespace ShapeTheState.UI.Dialogue;

public class SkillCheckPresenter(
    IView<SkillCheckViewData> view,
    PlayerChoiceInputController input
) : ISkillCheckPresenter, IPresenter
{
    public async UniTask<SkillSO> ShowSkillCheckAsync(SkillCheckData data, CancellationToken ct)
    {
        var options = new SkillCheckOptionViewData[data.Options.Length];
        for (int i = 0; i < options.Length; i++)
            options[i] = new SkillCheckOptionViewData(data.Options[i].Skill.Icon, await data.Options[i].Name.GetLocalizedStringAsync());

        view.Show(new SkillCheckViewData(options));

        try
        {
            int choice = await input.WaitForChooseAsync(ct);
            choice = Mathf.Clamp(choice, 0, options.Length - 1);
            return data.Options[choice].Skill;
        }
        finally
        {
            view.Hide();
        }
    }
}
