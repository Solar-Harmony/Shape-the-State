using System;
using ArtificeToolkit.Attributes;
using ShapeTheState.Gameplay.Dialogue;

namespace ShapeTheState.Gameplay.Events;

[Serializable]
public class DialoguePromptCandidate
{
    [NotEmpty]
    public string Prompt;
    
    [ValidateInput(nameof(ValidateConditions), "Conditional prompt requires at least one condition")]
    [InlineProperty(InlinePropertyStyle.WithoutTitleBorderless)]
    public DialogueConditions ConditionSet;
    public bool ValidateConditions => ConditionSet?.Conditions?.Count > 0;
}