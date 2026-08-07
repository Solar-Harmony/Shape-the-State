using SolarHarmony.Config;
using UnityEngine;

namespace ShapeTheState.Gameplay.Character;

[GameConfig("Visuals")]
public class KingReactionConfig : ScriptableObject
{
    public float ReactionDuration = 0.5f;
}
