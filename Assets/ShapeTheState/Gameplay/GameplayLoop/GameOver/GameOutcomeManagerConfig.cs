using System.Collections.Generic;
using ArtificeToolkit.Attributes;
using SolarHarmony.Config;
using UnityEngine;

namespace ShapeTheState.Gameplay.GameplayLoop;

[ServiceConfig("Gameplay Loop")]
public class GameOutcomeManagerConfig : ScriptableObject
{
    [ForceArtifice]
    public List<GameOverCondition> GameOverConditions = [];
}
