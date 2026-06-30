using System.Collections.Generic;
using ArtificeToolkit.Attributes;
using ShapeTheState.Gameplay.Dialogue.Attributes;
using ShapeTheState.Gameplay.World.Conditions;
using UnityEngine;

namespace ShapeTheState.Gameplay.Dialogue.Sequence;

/// <summary>
/// Represents a single interaction with a NPC. The lines are spoken in order,
/// separated by the player pressing [space]. After the last line, the outcomes
/// are evaluated: either nothing, or a player choice. 
/// </summary>
[CreateAssetMenu(menuName = "Shape the State/Dialogue/Sequence", order = -66)]
[GraphNodeColor("#2f6e3c")]
public class DialogueSequenceSO : ScriptableObject
{
    [Required]
    public SpeakerSO SpeakerSO;
    
    [InlineProperty(InlinePropertyStyle.WithoutTitle)]
    [GraphPort(GraphPortDirection.Input)]
    public ConditionSet Conditions;

    [NotEmpty]
    [GraphSequence]
    [GraphPort(GraphPortDirection.Output, MergeToHeader = true)]
    public List<DialogueLine> Lines;
}