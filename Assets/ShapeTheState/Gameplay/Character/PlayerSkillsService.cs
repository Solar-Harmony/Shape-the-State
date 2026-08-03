using System;
using System.Collections.Generic;
using System.Linq;
using Cysharp.Threading.Tasks;
using ShapeTheState.Gameplay.Dialogue.Sequence;
using ShapeTheState.Gameplay.Input;
using UnityEngine.AddressableAssets;
using Zenject;

namespace ShapeTheState.Gameplay.Character;

[Serializable]
public enum SkillCheckDifficulty
{
    Easy = 90,
    Medium = 75,
    Hard = 50
}

public class PlayerSkillsService(PlayerChoiceInputController input) : IInitializable
{
    private List<SkillSO> Abilities { get; set; }
    private List<PlayerSkill> Skills { get; set; }
    public UniTask LoadTask { get; private set; }

    public event Action<PlayerSkill> OnLevelUp;
    
    public void Initialize()
    {
        LoadTask = LoadAbilities();
    }

    private async UniTask LoadAbilities()
    {
        var result = await Addressables.LoadAssetsAsync<SkillSO>("Ability");
        Abilities = result.ToList();
        Skills = Abilities.Select(a => new PlayerSkill
        {
            Ability = a,
        }).ToList();
    }

    public async UniTask<bool> RequestPlayerSkillCheckAsync(SkillCheckConfig config)
    {
        // todo: show ui before
        int choice = await input.WaitForChooseAsync();
        if (choice < 0 || choice >= Abilities.Count)
            throw new ArgumentOutOfRangeException(nameof(choice));
        
        SkillSO ability = Abilities[choice];
        
        // todo: hide UI
        return PerformSkillCheck(ability, config);
    }

    private bool PerformSkillCheck(SkillSO ability, SkillCheckConfig config)
    {
        PlayerSkill skill = Skills.Find(s => s.Ability == ability);
        float normalizedProficiency = skill.Level / (float)config.RequiredAbilityLevel;
        float maxProficiencyWinChance = (int)config.Difficulty / 100.0f;
        float winChance = normalizedProficiency * maxProficiencyWinChance;
        bool isVictory = UnityEngine.Random.value < winChance;
        if (isVictory)
        {
            GainExperience(skill);
        }
        
        return isVictory;
    }

    public void GainExperience(PlayerSkill skill)
    {
        skill.Experience += 0.1f;
        
        if (skill.Experience >= 1f)
        {
            skill.Level++;
            skill.Experience = 0.0f;
            OnLevelUp?.Invoke(skill);
        }
    }
}