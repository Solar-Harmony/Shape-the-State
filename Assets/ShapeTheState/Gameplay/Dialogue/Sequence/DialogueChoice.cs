using System;
using System.Collections.Generic;
using ArtificeToolkit.Attributes;
using ShapeTheState.Gameplay.Dialogue.Localization;
using ShapeTheState.Gameplay.World.SideEffects;
using UnityEngine;
using UnityEngine.Localization;
using UnityEngine.Serialization;

namespace ShapeTheState.Gameplay.Dialogue.Sequence;

[Serializable]
public class DialogueChoice
{
    [FormerlySerializedAs("Prompt")]
    public string Prompt_Old;
    
    [ValidLocalizedString("Dialogues")]
    [LocalizedMaxLength(40)]
    public LocalizedString Prompt;
    
    [SerializeReference, ForceArtifice, Required("Invalid side effect type.")]
    public List<ISideEffectDefinition> SideEffects = [];

    [SerializeReference, ForceArtifice]
    public List<DialogueLine> FollowUpLines = [];
}

