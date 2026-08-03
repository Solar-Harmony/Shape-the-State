using System;
using System.Collections.Generic;
using ArtificeToolkit.Attributes;
using CleanLocalizedStringInspector;
using ShapeTheState.Gameplay.Dialogue.Localization;
using ShapeTheState.Gameplay.World.SideEffects;
using UnityEngine;
using UnityEngine.Localization;
using UnityEngine.Serialization;

namespace ShapeTheState.Gameplay.Dialogue.Sequence;

[Serializable]
public class DialogueOutcome
{
    [MinValue(1)]
    [Tooltip("Relative selection weight. A weight of 10 is twice as likely to be selected as a weight of 5.")]
    public int Weight = 1;
    
    [SerializeReference] [TypePicker(TrimSuffix = "EffectSpec")] [Required("You must provide a side effect.")]
    public List<ISideEffectDefinition> SideEffects = [];

    [SerializeReference, ForceArtifice]
    public List<DialogueLine> FollowUpLines = [];
}

[Serializable]
public class DialogueChoice
{
    [LocalizedTable("Dialogues")]
    [LocalizedMaxLength(40)]
    [CleanLocalizedString]
    public LocalizedString Prompt;
    
    public List<DialogueOutcome> Outcomes = [];
}

