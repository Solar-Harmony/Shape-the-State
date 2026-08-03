using CleanLocalizedStringInspector;
using UnityEngine;
using UnityEngine.Localization;

namespace ShapeTheState.Gameplay.Character;

[CreateAssetMenu(menuName = "Shape the State/Dialogue/Skill Check")]
public class SkillSO : ScriptableObject
{
    [CleanLocalizedString]
    public LocalizedString Name;
    
    public Sprite Icon;

    [Min(1)]
    public int MaxLevel = 1;
}