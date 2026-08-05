using System.Collections.Generic;
using ArtificeToolkit.Attributes;
using CleanLocalizedStringInspector;
using UnityEngine;
using UnityEngine.Localization;

namespace ShapeTheState.Gameplay.Character;

[CreateAssetMenu(menuName = "Shape the State/Dialogue/Skill Check")]
public class SkillSO : ScriptableObject
{
    [CleanLocalizedString]
    public LocalizedString Name;
    
    [Required]
    public Sprite Icon;

    [ArtificeToolkit.Attributes.Range(0, 100)]
    public int StartProficiency = 0;
    
    [CleanLocalizedString(lineCount: 2, tableNameOrGuid: "GeneralGameplay")]
    public List<LocalizedString> OnSuccessReactions = [];
    
    [CleanLocalizedString(lineCount: 2, tableNameOrGuid: "GeneralGameplay")]
    public List<LocalizedString> OnFailureReactions = [];
}