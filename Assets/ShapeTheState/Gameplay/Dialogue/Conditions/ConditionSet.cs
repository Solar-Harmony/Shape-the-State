using System;
using System.Collections.Generic;
using ArtificeToolkit.Attributes;
using UnityEngine;

namespace ShapeTheState.Gameplay.Dialogue;

[Serializable]
public class ConditionSet
{
    public DialogueConditionType Type = DialogueConditionType.All;
    
    [SerializeReference, ForceArtifice]
    public List<ICondition> Conditions;
}