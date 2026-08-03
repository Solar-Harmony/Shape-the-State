using ShapeTheState.Gameplay.Dialogue.Sequence;
using UnityEngine;

namespace ShapeTheState.Gameplay.Character;

public class PlayerSkill
{
    public SkillSO Ability;
    public int Level;
    public float Experience = 0.0f;
    public bool IsUnlocked => Level > 0;
}