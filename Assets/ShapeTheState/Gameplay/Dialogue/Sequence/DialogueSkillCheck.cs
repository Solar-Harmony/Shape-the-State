using System;
using System.Collections.Generic;
using ArtificeToolkit.Attributes;
using UnityEngine;

namespace ShapeTheState.Gameplay;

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