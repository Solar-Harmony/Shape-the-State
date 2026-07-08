using System;
using System.Collections.Generic;
using ArtificeToolkit.Attributes;
using ShapeTheState.Gameplay.World.Conditions;
using ShapeTheState.Gameplay.World.SideEffects;
using UnityEngine;

namespace ShapeTheState.Gameplay.Dialogue.Sequence;

[Serializable]
public class DialogueLine
{
    [NotEmpty] [TextArea] [MaxLength(175)]
    public string Prompt;
    
    // Conditional prompts. If none matches, the default prompt is used. If multiple match, the first is taken.
    public List<DialoguePromptCandidate> SpecialPrompts = [];
    
    [InlineProperty(InlinePropertyStyle.WithoutTitle)]
    public ConditionSet Conditions;
    
    [SerializeReference, ForceArtifice, Required("Invalid side effect type.")]
    public List<ISideEffectDefinition> SideEffects = [];
    
    public List<DialogueChoice> Choices = [];
}