using System;
using System.Collections.Generic;
using ArtificeToolkit.Attributes;
using ShapeTheState.Gameplay.Dialogue.Attributes;
using ShapeTheState.Gameplay.World.SideEffects;
using Unity.Collections;
using UnityEngine;

namespace ShapeTheState.Gameplay.Dialogue.Sequence;

[Serializable]
[GraphNodeColor("#2f546e")]
public class DialogueLine
{
    [NotEmpty] [Multiline] [MaxLength(175)]
    public string Prompt;
    
    // Conditional prompts. If none matches, the default prompt is used. If multiple match, the first is taken.
    [GraphBranch, GraphPort(GraphPortDirection.Output)]
    public List<DialoguePromptCandidate> SpecialPrompts;
    
    [SerializeReference, ForceArtifice]
    [GraphBranch, GraphPort(GraphPortDirection.Input)]
    public List<ISideEffectDefinition> SideEffects;
    
    [GraphBranch, GraphPort(GraphPortDirection.Output, MergeToHeader = true)]
    public List<DialogueChoice> Choices;
}