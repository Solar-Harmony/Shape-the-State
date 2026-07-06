using System;
using ArtificeToolkit.Attributes;
using ShapeTheState.Gameplay.World.Conditions;
using UnityEngine;

namespace ShapeTheState.Gameplay.Dialogue.Sequence;

[Serializable]
public class DialoguePromptCandidate
{
    [NotEmpty] [MaxLength(175)] [TextArea]
    public string Prompt;
    
    [ValidateInput(nameof(ValidateConditions), "Conditional prompt requires at least one condition")]
    [InlineProperty(InlinePropertyStyle.WithoutTitleBorderless)]
    public ConditionSet ConditionSet;
    public bool ValidateConditions => ConditionSet?.Conditions?.Count > 0;
}