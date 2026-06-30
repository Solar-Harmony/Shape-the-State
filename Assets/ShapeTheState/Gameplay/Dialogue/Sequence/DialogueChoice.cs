using System;
using System.Collections.Generic;
using ArtificeToolkit.Attributes;
using ShapeTheState.Gameplay.World.SideEffects;
using UnityEngine;

namespace ShapeTheState.Gameplay.Dialogue.Sequence;

[Serializable]
[Attributes.GraphNodeColor("#755227")]
public class DialogueChoice
{
    [NotEmpty]
    public string Prompt;
    
    [SerializeReference, ForceArtifice]
    [Attributes.GraphBranch]
    [Attributes.GraphPort(Attributes.GraphPortDirection.Input)]
    public List<ISideEffectDefinition> SideEffects;

    [SerializeReference, ForceArtifice] 
    [Attributes.GraphSequence]
    [Attributes.GraphPort(Attributes.GraphPortDirection.Output, MergeToHeader = true)]
    public List<DialogueLine> FollowUpLines;
}

