using System;
using System.Collections.Generic;
using ArtificeToolkit.Attributes;
using ShapeTheState.Gameplay.Dialogue.Attributes;
using UnityEngine;

namespace ShapeTheState.Gameplay.World.Conditions;

[Serializable]
[GraphNodeColor("#383838")]
public class ConditionSet
{
    public WorldConditionType Type = WorldConditionType.All;
    
    [SerializeReference, ForceArtifice]
    [GraphBranch, GraphPort(GraphPortDirection.Input)]
    public List<IWorldConditionSpec> Conditions;
}