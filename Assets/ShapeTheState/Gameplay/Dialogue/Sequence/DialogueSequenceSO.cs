using System.Collections.Generic;
using ArtificeToolkit.Attributes;
using ShapeTheState.Gameplay.World.Conditions;
using UnityEngine;

namespace ShapeTheState.Gameplay.Dialogue.Sequence;

/// <summary>
/// Represents a single interaction with a NPC. The lines are spoken in order,
/// separated by the player pressing [space]. After the last line, the outcomes
/// are evaluated: either nothing, or a player choice.
///
/// Ideas:
/// - Randomize speaker sprite
/// - Markdown in prompt
/// - Text template expansion in prompt
/// - Fix dialogue still working when defeated
/// - Bias sequence selection so you can never get same in a row, and the probability of 2 in a row is ery low
/// - Add skip speaker animation
/// - Support sequence right after the other
/// </summary>
[CreateAssetMenu(menuName = "Shape the State/Dialogue/Sequence", order = -66)]
public class DialogueSequenceSO : ScriptableObject
{
    [Required]
    public SpeakerSO SpeakerSO;
    
    [HorizontalGroup("r")] [HideLabel]
    public bool Repeatable = true;
    
    [HorizontalGroup("r")] [MinValue(0)]
    public int MinDaysBeforeRepeat = 0;
    
    [InlineProperty(InlinePropertyStyle.WithoutTitle)]
    public ConditionSet Conditions;

    [NotEmpty]
    public List<DialogueLine> Lines;
}