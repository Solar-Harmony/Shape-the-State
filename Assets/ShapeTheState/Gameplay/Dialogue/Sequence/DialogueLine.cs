using System;
using System.Collections.Generic;
using ArtificeToolkit.Attributes;
using ShapeTheState.Gameplay.Dialogue.Localization;
using ShapeTheState.Gameplay.World.Conditions;
using ShapeTheState.Gameplay.World.SideEffects;
using UnityEngine;
using UnityEngine.Localization;
using UnityEngine.Serialization;

namespace ShapeTheState.Gameplay.Dialogue.Sequence;

[Serializable]
public class DialogueLine
{
    [FormerlySerializedAs("Prompt")]
    public string Prompt_Old;
    
    [ValidLocalizedString("Dialogues")]
    public LocalizedString Prompt;
    
    // Conditional prompts. If none matches, the default prompt is used. If multiple match, the first is taken.
    public List<DialoguePromptCandidate> SpecialPrompts = [];
    
    [InlineProperty(InlinePropertyStyle.WithoutTitle)]
    public ConditionSet Conditions;
    
    [SerializeReference, ForceArtifice, Required("Invalid side effect type.")]
    public List<ISideEffectDefinition> SideEffects = [];
    
    public List<DialogueChoice> Choices = [];
}