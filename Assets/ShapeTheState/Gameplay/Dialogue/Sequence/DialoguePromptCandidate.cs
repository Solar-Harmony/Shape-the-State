using System;
using ArtificeToolkit.Attributes;
using ShapeTheState.Gameplay.World.Conditions;

namespace ShapeTheState.Gameplay.Dialogue.Sequence;

[Serializable]
[Attributes.GraphNodeColor("#356a8f")]
public class DialoguePromptCandidate
{
    [NotEmpty]
    public string Prompt;
    
    [ValidateInput(nameof(ValidateConditions), "Conditional prompt requires at least one condition")]
    [InlineProperty(InlinePropertyStyle.WithoutTitleBorderless)]
    [Attributes.GraphPort(Attributes.GraphPortDirection.Input)]
    public ConditionSet ConditionSet;
    public bool ValidateConditions => ConditionSet?.Conditions?.Count > 0;
}