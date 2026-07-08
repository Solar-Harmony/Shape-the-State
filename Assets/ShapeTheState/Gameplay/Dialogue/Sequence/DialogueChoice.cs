using System;
using System.Collections.Generic;
using ArtificeToolkit.Attributes;
using ShapeTheState.Gameplay.World.SideEffects;
using UnityEngine;

namespace ShapeTheState.Gameplay.Dialogue.Sequence;

[Serializable]
public class DialogueChoice
{
    [NotEmpty]
    public string Prompt;
    
    [SerializeReference, ForceArtifice, Required("Invalid side effect type.")]
    public List<ISideEffectDefinition> SideEffects = [];

    [SerializeReference, ForceArtifice]
    public List<DialogueLine> FollowUpLines = [];
}

