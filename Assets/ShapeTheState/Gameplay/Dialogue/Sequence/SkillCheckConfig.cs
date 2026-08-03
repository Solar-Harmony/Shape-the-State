using System;
using ShapeTheState.Gameplay.Character;
using UnityEngine;

namespace ShapeTheState.Gameplay.Dialogue.Sequence;

[Serializable]
public class SkillCheckConfig
{
    [Min(1)]
    public int RequiredProficiency = 1;
    public SkillCheckDifficulty Difficulty = SkillCheckDifficulty.Easy;
    
    [Tooltip("When set, only this skill can be used for the check. When empty, any unlocked skill qualifies.")]
    public SkillSO PersuasionSkill;
}