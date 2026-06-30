using System;
using ArtificeToolkit.Attributes;
using ShapeTheState.Gameplay.World.Conditions;

namespace ShapeTheState.Gameplay.Dialogue.Sequence;

[Serializable]
public class DialoguePromptCandidate
{
    [NotEmpty]
    public string Prompt;
    
    [ValidateInput(nameof(ValidateConditions), "Conditional prompt requires at least one condition")]
    [InlineProperty(InlinePropertyStyle.WithoutTitleBorderless)]
    public ConditionSet ConditionSet;
    public bool ValidateConditions => ConditionSet?.Conditions?.Count > 0;
}