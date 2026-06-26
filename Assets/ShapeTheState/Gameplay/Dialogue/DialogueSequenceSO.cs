using System.Collections.Generic;
using ArtificeToolkit.Attributes;
using ShapeTheState.Gameplay.Dialogue;
using UnityEngine;

namespace ShapeTheState.Gameplay.Events
{
    /// <summary>
    /// Represents a single interaction with a NPC. The lines are spoken in order,
    /// separated by the player pressing [space]. After the last line, the outcomes
    /// are evaluated: either nothing, or a player choice. 
    /// </summary>
    [CreateAssetMenu(menuName = "Shape the State/Dialogue/Sequence")]
    public class DialogueSequenceSO : ScriptableObject
    {
        [Required]
        public SpeakerSO SpeakerSO;
        
        [SerializeReference, ForceArtifice]
        public List<IDialogueCondition> Conditions = new();
        
        [ValidateInput(nameof(HasLines), "You must provide lines")]
        [ListElementName("Prompt")]
        public DialogueLine[] Lines;
        public bool HasLines => Lines.Length > 0;
    }
}