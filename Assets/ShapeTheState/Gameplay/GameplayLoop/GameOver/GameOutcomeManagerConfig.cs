using System.Collections.Generic;
using ArtificeToolkit.Attributes;
using SolarHarmony.Config;
using UnityEngine;

namespace ShapeTheState.Gameplay.GameplayLoop;

[GameConfig("Gameplay Loop")]
public class GameOutcomeManagerConfig : ScriptableObject
{
    [ForceArtifice]
    public List<GameOverCondition> GameOverConditions = [];
}
