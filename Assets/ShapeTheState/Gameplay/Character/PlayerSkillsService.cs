using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Cysharp.Threading.Tasks;
using ShapeTheState.Gameplay.Dialogue.Sequence;
using SolarHarmony.Config;
using UnityEngine;
using UnityEngine.AddressableAssets;
using UnityEngine.Localization;

namespace ShapeTheState.Gameplay.Character;

[Serializable]
public enum SkillCheckDifficulty
{
    Easy = 90,
    Medium = 75,
    Hard = 50
}

public class PlayerSkillsService(
    PlayerSkillsService.Config config,
    ISkillCheckPresenter presenter,
    IRandom rng,
    IToastPresenter toast
)
{
    private static readonly LocalizedString SuccessToast = new("GeneralGameplay", "SkillCheck.SuccessToast");
    private static readonly LocalizedString FailureToast = new("GeneralGameplay", "SkillCheck.FailureToast");

    private readonly List<PlayerSkill> _skills = [];

    public event Action<PlayerSkill, float> OnSkillGain;

    public Task LoadTask => field ??= LoadAbilitiesAsync().AsTask();

    [Serializable, GameConfig]
    public class Config
    {
        [Range(1, 100)]
        public int SuccessProficiencyGainBase = 5;
    }

    private async UniTask LoadAbilitiesAsync()
    {
        IList<SkillSO> skills = await Addressables.LoadAssetsAsync<SkillSO>("Skill");
        foreach (SkillSO cfg in skills)
        {
            _skills.Add(new PlayerSkill(cfg));
        }
    }
    
    public record SkillCheckResult(PlayerSkill Skill, bool Success);

    public async UniTask<SkillCheckResult> RequestPlayerSkillCheckAsync(DialogueSkillCheck cfg)
    {
        await LoadTask;

        List<SkillCheckOption> options;
        if (cfg.AvailableSkillsWhitelist.Count > 0)
        {
            options = new List<SkillCheckOption>(cfg.AvailableSkillsWhitelist.Count);
            foreach (var s in cfg.AvailableSkillsWhitelist)
            {
                options.Add(new SkillCheckOption(s, await s.Name.GetLocalizedStringAsync()));
            }
        }
        else
        {
            options = new List<SkillCheckOption>(_skills.Count);
            foreach (var s in _skills)
            {
                options.Add(new SkillCheckOption(s.Config, await s.Config.Name.GetLocalizedStringAsync()));
            }
        }

        SkillSO chosen = await presenter.ShowSkillCheckAsync(new SkillCheckVM(options.ToArray()), CancellationToken.None);
        PlayerSkill skill = GetSkill(chosen);

        float maxWinChance = (int)cfg.Difficulty / 100.0f;
        float winChance = Mathf.Clamp01(skill.Proficiency / (float)cfg.RequiredProficiency * maxWinChance);
        float rollValue = rng.Value01;
        bool isSuccess = rollValue < winChance;

        Debug.Log($"[SkillCheck] {skill.Config.name} | proficiency {skill.Proficiency} / required {cfg.RequiredProficiency} | {cfg.Difficulty} (ceiling {maxWinChance:P0}) | win chance {winChance:P0} | roll {rollValue:F3} | {(isSuccess ? "SUCCESS" : "FAILURE")}");

        if (isSuccess)
            GainProficiency(skill, maxWinChance);

        string skillName = await skill.Config.Name.GetLocalizedStringAsync();
        string toastMessage = await (isSuccess ? SuccessToast : FailureToast).GetLocalizedStringAsync(skillName);
        toast.ShowToastAsync(toastMessage, CancellationToken.None).Forget();

        return new SkillCheckResult(skill, isSuccess);
    }

    private PlayerSkill GetSkill(SkillSO ability)
    {
        PlayerSkill skill = _skills.FirstOrDefault(s => s.Config == ability);
        if (skill == null)
            throw new InvalidOperationException($"No runtime skill exists for '{ability.name}'.");
        return skill;
    }

    public void GainProficiency(PlayerSkill skill, float winChance)
    {
        int gain = (int)(config.SuccessProficiencyGainBase * (1 - winChance));
        skill.Proficiency += gain;
        skill.Proficiency = Mathf.Clamp(skill.Proficiency, 0, 100);
        OnSkillGain?.Invoke(skill, gain);
    }
}
