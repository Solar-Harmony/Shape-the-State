using System;
using System.Collections.Generic;
using ArtificeToolkit.Attributes;
using SolarHarmony.ArtificeToolkitExtensions;
using UnityEngine;

namespace ShapeTheState.Gameplay.World.Conditions;

[Serializable]
public class ConditionSet
{
    public WorldConditionType ConditionsMetWhen = WorldConditionType.AllMatch;
    
    [SerializeReference, ForceArtifice] [TypePicker]
    public List<IWorldConditionSpec> Conditions = [];
}