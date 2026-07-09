using System;
using System.ComponentModel;
using UnityEngine;

namespace ShapeTheState.Gameplay.Dialogue.Sequence;

[Serializable]
public enum DialogueConditionPolicy
{
    [Description("Sequence can only play if manually scheduled.")]
    Ignore,
    
    [Description("Sequence may play randomly if its conditions are met.")]
    Filter,
    
    [Description("Sequence will play only when its conditions are met.")]
    Force,
}