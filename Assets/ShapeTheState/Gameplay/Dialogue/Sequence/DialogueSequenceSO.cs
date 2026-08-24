using System.Collections.Generic;
using ArtificeToolkit.Attributes;
using SolarHarmony.ArtificeToolkitExtensions;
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

    [BoxGroup("Scheduling")]
    public bool Repeatable = true;
    
    [BoxGroup("Scheduling")] [MinValue(0)] [EnableIf(nameof(Repeatable))]
    public int MinDaysBeforeRepeat = 0;
    
    [BoxGroup("Scheduling")] [ShowEnumInfo]
    public DialogueConditionPolicy ConditionPolicy = DialogueConditionPolicy.Filter;
    
    [BoxGroup("Scheduling")]
    [InlineProperty(InlinePropertyStyle.WithoutTitleBorderless)] 
    [EnableIf(nameof(ConditionPolicy), DialogueConditionPolicy.Filter, DialogueConditionPolicy.Force)]
    [ValidateInput(nameof(ValidateConditions), "Provide at least one condition.")]
    public ConditionSet Conditions;
    private bool ValidateConditions() => ConditionPolicy != DialogueConditionPolicy.Force || Conditions?.Conditions?.Count != 0;

    [NotEmpty]
    public List<DialogueLine> Lines = [];
}