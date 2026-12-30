using System;
using System.Collections.Generic;
using ArtificeToolkit.Attributes;
using SolarHarmony.ArtificeToolkitExtensions;
using UnityEngine;
using UnityEngine.Scripting.APIUpdating;

namespace ShapeTheState.Gameplay;

[Serializable]
[MovedFrom(false, "ShapeTheState.Gameplay.Dialogue.Sequence")]
public class DialogueOutcome
{
    [MinValue(1)]
    [Tooltip("Relative selection weight. A weight of 10 is twice as likely to be selected as a weight of 5.")]
    public int Weight = 1;
    
    [SerializeReference] [TypePicker] [Required("You must provide a side effect.")]
    public List<ISideEffectDefinition> SideEffects = [];

    [SerializeReference, ForceArtifice]
    public List<DialogueLine> FollowUpLines = [];
}