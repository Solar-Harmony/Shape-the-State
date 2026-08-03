using ShapeTheState.Gameplay.Dialogue.Sequence;
using UnityEngine;

namespace ShapeTheState.Gameplay.Character;

public class PlayerSkill(SkillSO config)
{
    public SkillSO Config = config;
    public int Proficiency = config.StartProficiency;
    public bool IsUnlocked => Proficiency > 0;
}