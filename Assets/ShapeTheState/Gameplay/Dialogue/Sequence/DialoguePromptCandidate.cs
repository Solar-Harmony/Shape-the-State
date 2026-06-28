using System;
using ArtificeToolkit.Attributes;
using ShapeTheState.Gameplay.Dialogue;

namespace ShapeTheState.Gameplay.Events;

[Serializable]
public class DialoguePromptCandidate
{
    [NotEmpty]
    public string Prompt;
    
    [InlineProperty(InlinePropertyStyle.WithoutTitleBorderless)]
    public DialogueConditions ConditionSet;
}