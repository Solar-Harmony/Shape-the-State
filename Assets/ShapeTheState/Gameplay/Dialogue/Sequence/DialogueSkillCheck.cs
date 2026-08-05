using System;
using System.Collections.Generic;
using ArtificeToolkit.Attributes;
using CleanLocalizedStringInspector;
using ShapeTheState.Gameplay.Character;
using ShapeTheState.Gameplay.Dialogue.Localization;
using UnityEngine;
using UnityEngine.Localization;

namespace ShapeTheState.Gameplay.Dialogue.Sequence;

[Serializable]
public enum DialogueSkillCheckFailBehavior
{
    Nothing,
    EndSequence,
    Branch
}

[Serializable]
public class DialogueSkillCheck
{
    [Min(1)]
    public int RequiredProficiency = 1;
    public SkillCheckDifficulty Difficulty = SkillCheckDifficulty.Easy;

    public DialogueSkillCheckFailBehavior BehaviorOnFailure;
    
    [EnableIf(nameof(BehaviorOnFailure), DialogueSkillCheckFailBehavior.Branch)]
    public List<DialogueOutcome> OutcomesOnFailure = [];
    
    // Leave empty to allow all skills.
    public List<SkillSO> AvailableSkillsWhitelist = [];
}