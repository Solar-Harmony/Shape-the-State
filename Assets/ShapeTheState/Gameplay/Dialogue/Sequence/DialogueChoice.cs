using System;
using System.Collections.Generic;
using ArtificeToolkit.Attributes;
using UnityEngine;

namespace ShapeTheState.Gameplay.Events;

[Serializable]
public class DialogueChoice
{
    [NotEmpty]
    public string Prompt;
    
    [SerializeReference, ForceArtifice]
    public List<IDialogueSideEffect> SideEffects;

    [SerializeReference, ForceArtifice] 
    public List<DialogueLine> FollowUpLines;
}

