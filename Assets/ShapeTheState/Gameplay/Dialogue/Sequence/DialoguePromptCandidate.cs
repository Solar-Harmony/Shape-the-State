using System;
using ArtificeToolkit.Attributes;
using ShapeTheState.Gameplay.Dialogue.Localization;
using ShapeTheState.Gameplay.World.Conditions;
using UnityEngine;
using UnityEngine.Localization;
using UnityEngine.Serialization;

namespace ShapeTheState.Gameplay.Dialogue.Sequence;

[Serializable]
public class DialoguePromptCandidate
{
    [FormerlySerializedAs("Prompt")]
    public string Prompt_Old;
    
    [ValidLocalizedString("Dialogues")]
    public LocalizedString Prompt;
    
    [ValidateInput(nameof(ValidateConditions), "Provide at least one condition.")]
    [InlineProperty(InlinePropertyStyle.WithoutTitleBorderless)]
    public ConditionSet ConditionSet;
    public bool ValidateConditions => ConditionSet?.Conditions?.Count > 0;
}