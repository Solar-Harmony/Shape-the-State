using System;
using System.Collections.Generic;
using ArtificeToolkit.Attributes;

namespace ShapeTheState.Gameplay.Events;

[Serializable]
public record DialogueLine
{
    [ValidateInput(nameof(HasPrompt), "Prompt must not be empty.")]
    public string Prompt;
    public bool HasPrompt => !string.IsNullOrEmpty(Prompt);
        
    [ListElementName("Prompt")]
    public List<DialogueChoice> Choices;
}