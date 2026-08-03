using System;
using ShapeTheState.Gameplay.Character;

namespace ShapeTheState.Gameplay.Dialogue.Sequence;

[Serializable]
public class SkillCheckConfig
{
    public int RequiredAbilityLevel = 1;
    public SkillCheckDifficulty Difficulty = SkillCheckDifficulty.Easy;
}