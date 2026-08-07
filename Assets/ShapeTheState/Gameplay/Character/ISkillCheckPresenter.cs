using System.Threading;
using Cysharp.Threading.Tasks;
using UnityEngine.Localization;

namespace ShapeTheState.Gameplay.Character;

public record SkillCheckOptionData(SkillSO Skill, LocalizedString Name);

public record SkillCheckData(SkillCheckOptionData[] Options);

public interface ISkillCheckPresenter
{
    UniTask<SkillSO> ShowSkillCheckAsync(SkillCheckData data, CancellationToken ct);
}
