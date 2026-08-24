using System;
using System.Collections.Generic;
using ArtificeToolkit.Attributes;
using SolarHarmony.ArtificeToolkitExtensions;
using CleanLocalizedStringInspector;
using ShapeTheState.Gameplay.Dialogue.Localization;
using ShapeTheState.Gameplay.World.Conditions;
using ShapeTheState.Gameplay.World.SideEffects;
using UnityEngine;
using UnityEngine.Localization;

namespace ShapeTheState.Gameplay.Dialogue.Sequence;

[Serializable]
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