using System.Collections.Generic;
using ArtificeToolkit.Attributes;
using ShapeTheState.Gameplay.World.Conditions;
using UnityEngine;

namespace ShapeTheState.Gameplay.Dialogue.Sequence;

/// <summary>
/// Represents a single interaction with a NPC. The lines are spoken in order,
/// separated by the player pressing [space]. After the last line, the outcomes
/// are evaluated: either nothing, or a player choice. 
/// </summary>
[CreateAssetMenu(menuName = "Shape the State/Dialogue/Sequence", order = -66)]
public class DialogueSequenceSO : ScriptableObject
{
    [Required]
    public SpeakerSO SpeakerSO;
    
    [InlineProperty(InlinePropertyStyle.WithoutTitle)]
    public ConditionSet Conditions;

    [NotEmpty]
    public List<DialogueLine> Lines;
}