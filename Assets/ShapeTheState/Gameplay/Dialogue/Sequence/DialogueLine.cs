using System;
using System.Collections.Generic;
using ArtificeToolkit.Attributes;
using CleanLocalizedStringInspector;
using SolarHarmony.ArtificeToolkitExtensions;
using UnityEngine;
using UnityEngine.Localization;
using UnityEngine.Scripting.APIUpdating;

namespace ShapeTheState.Gameplay;

[Serializable]
[MovedFrom(false, "ShapeTheState.Gameplay.Dialogue.Sequence")]
public class DialogueLine
{
    [LocalizedTable("Dialogues")] [CleanLocalizedString(lineCount: 3)]
    public LocalizedString Prompt;
    
    // Conditional prompts. If none matches, the default prompt is used. If multiple match, the first is taken.
    public List<DialoguePromptCandidate> SpecialPrompts = [];
    
    [InlineProperty(InlinePropertyStyle.WithoutTitle)]
    public ConditionSet Conditions;
    
    [SerializeReference] [Required("Invalid side effect type.")] [TypePicker]
    public List<ISideEffectDefinition> SideEffects = [];
    
    public List<DialogueChoice> Choices = [];
}