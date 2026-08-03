using System.Threading;
using Cysharp.Threading.Tasks;

namespace ShapeTheState.Gameplay.Character;

public record SkillCheckOption(SkillSO Skill, string Name);

public record SkillCheckVM(SkillCheckOption[] Options);

public interface ISkillCheckPresenter
{
    UniTask<SkillSO> ShowSkillCheckAsync(SkillCheckVM vm, CancellationToken ct);
}
