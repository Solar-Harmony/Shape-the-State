using System;
using System.Collections.Generic;
using ArtificeToolkit.Attributes;
using UnityEngine;

namespace ShapeTheState.Gameplay.Events;

[Serializable]
public record DialogueLine
{
    [ValidateInput(nameof(HasPrompt), "Prompt must not be empty.")]
    public string Prompt;
    public bool HasPrompt => !string.IsNullOrEmpty(Prompt);
    
    [SerializeReference, ForceArtifice]
    public IDialogueSideEffect[] SideEffects;
        
    public List<DialogueChoice> Choices;
}