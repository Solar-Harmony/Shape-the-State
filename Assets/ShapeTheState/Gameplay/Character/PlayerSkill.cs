namespace ShapeTheState.Gameplay;

public class PlayerSkill(SkillSO config)
{
    public SkillSO Config = config;
    public int Proficiency = config.StartProficiency;
    public bool IsUnlocked => Proficiency > 0;
}