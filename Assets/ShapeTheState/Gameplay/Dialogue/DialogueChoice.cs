using System;
using System.Collections.Generic;
using ArtificeToolkit.Attributes;
using UnityEngine;

namespace ShapeTheState.Gameplay.Events;

[Serializable]
public class DialogueChoice
{
    [ValidateInput(nameof(IsValidPrompt), "Prompt must not be empty.")]
    public string Prompt;

    public bool IsValidPrompt => !string.IsNullOrWhiteSpace(Prompt);
        
    [SerializeReference, ForceArtifice]
    public List<IDialogueSideEffect> SideEffects = [];

    [SerializeReference, ForceArtifice] 
    public List<DialogueLine> FollowUpLines = [];
}

