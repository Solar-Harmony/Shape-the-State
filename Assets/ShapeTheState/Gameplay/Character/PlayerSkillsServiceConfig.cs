using SolarHarmony.Config;
using UnityEngine;

namespace ShapeTheState.Gameplay.Character;

[ServiceConfig("Skills")]
public class PlayerSkillsServiceConfig : ScriptableObject
{
    [Range(1, 100)]
    public int SuccessProficiencyGainBase = 5;
}
