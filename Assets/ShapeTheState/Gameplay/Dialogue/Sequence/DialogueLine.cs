using System;
using System.Collections.Generic;
using ArtificeToolkit.Attributes;
using UnityEngine;

namespace ShapeTheState.Gameplay.Events;

[Serializable]
public class DialogueLine
{
    [NotEmpty]
    public string Prompt;
    
    // Conditional prompts. If none matches, the default prompt is used. If multiple match, the first is taken.
    public List<DialoguePromptCandidate> SpecialPrompts;
    
    [SerializeReference, ForceArtifice]
    public List<IDialogueSideEffect> SideEffects;
    
    public List<DialogueChoice> Choices;
}