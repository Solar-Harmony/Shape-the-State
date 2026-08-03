using System;
using System.Collections.Generic;
using ArtificeToolkit.Attributes;
using UnityEngine;

namespace ShapeTheState.Gameplay.World.Conditions;

[Serializable]
public class ConditionSet
{
    public WorldConditionType ConditionsMetWhen = WorldConditionType.AllMatch;
    
    [SerializeReference, ForceArtifice] [TypePicker(TrimSuffix = "ConditionSpec")]
    public List<IWorldConditionSpec> Conditions = [];
}