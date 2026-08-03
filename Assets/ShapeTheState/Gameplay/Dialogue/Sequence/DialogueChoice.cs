using System;
using System.Collections.Generic;
using ArtificeToolkit.Attributes;
using CleanLocalizedStringInspector;
using ShapeTheState.Gameplay.Dialogue.Localization;
using UnityEngine.Localization;
using UnityEngine.Serialization;

namespace ShapeTheState.Gameplay.Dialogue.Sequence;

[Serializable]
public class DialogueChoice
{
    [LocalizedTable("Dialogues")]
    [LocalizedMaxLength(40)]
    [CleanLocalizedString]
    public LocalizedString Prompt;
    
    public bool RequireSkillCheck = false;
    
    [EnableIf(nameof(RequireSkillCheck))]
    public SkillCheckConfig SkillCheckConfig;
    
    public List<DialogueOutcome> Outcomes = [];
}

