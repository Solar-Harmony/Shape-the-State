using System;
using System.Collections.Generic;
using ArtificeToolkit.Attributes;
using CleanLocalizedStringInspector;
using UnityEngine.Localization;

namespace ShapeTheState.Gameplay;

[Serializable]
public class DialogueChoice
{
    [LocalizedTable("Dialogues")]
    [LocalizedMaxLength(40)]
    [CleanLocalizedString]
    public LocalizedString Prompt;
    
    public bool RequireSkillCheck = false;
    
    [EnableIf(nameof(RequireSkillCheck))]
    public DialogueSkillCheck SkillCheck;
    
    public List<DialogueOutcome> Outcomes = [];
}

