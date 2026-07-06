using System;
using System.Collections.Generic;
using ArtificeToolkit.Attributes;
using UnityEngine;

namespace ShapeTheState.Gameplay.World.Conditions;

[Serializable]
public class ConditionSet
{
    public WorldConditionType Type = WorldConditionType.All;
    
    [SerializeReference, ForceArtifice]
    public List<IWorldConditionSpec> Conditions = [];
}