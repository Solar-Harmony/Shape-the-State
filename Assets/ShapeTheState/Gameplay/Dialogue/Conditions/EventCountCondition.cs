using System;
using ArtificeToolkit.Attributes;
using ShapeTheState.Gameplay.Events;

namespace ShapeTheState.Gameplay.Dialogue
{
    [Serializable]
    public class EventCountCondition : IDialogueCondition
    {
        [Required]
        [HorizontalGroup("Condition"), HideLabel]
        public DialogueSequenceSO Sequence;
        
        [HorizontalGroup("Condition"), HideLabel]
        public ComparisonOperator ComparisonOperator;
        
        [MinValue(0)]
        [HorizontalGroup("Condition"), HideLabel]
        public int Count;
    }
}
