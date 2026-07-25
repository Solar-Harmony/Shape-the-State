using System;
using ArtificeToolkit.Attributes;
using CleanLocalizedStringInspector;
using ShapeTheState.Gameplay.Dialogue.Localization;
using ShapeTheState.Gameplay.World.Conditions;
using UnityEngine.Localization;

namespace ShapeTheState.Gameplay.Dialogue.Sequence;

[Serializable]
public class DialoguePromptCandidate
{
    [LocalizedTable("Dialogues")] [CleanLocalizedString(lineCount: 3)]
    public LocalizedString Prompt;
    
    [ValidateInput(nameof(ValidateConditions), "Provide at least one condition.")]
    [InlineProperty(InlinePropertyStyle.WithoutTitleBorderless)]
    public ConditionSet ConditionSet;
    public bool ValidateConditions => ConditionSet?.Conditions?.Count > 0;
}