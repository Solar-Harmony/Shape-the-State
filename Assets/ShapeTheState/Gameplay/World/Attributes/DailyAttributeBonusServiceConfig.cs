using System.Collections.Generic;
using ArtificeToolkit.Attributes;
using SolarHarmony.Config;
using UnityEngine;

namespace ShapeTheState.Gameplay.World.Attributes;

[GameConfig("Attributes")]
public class DailyAttributeBonusServiceConfig : ScriptableObject
{
    [ForceArtifice]
    public List<BonusRule> Rules = new();
}
