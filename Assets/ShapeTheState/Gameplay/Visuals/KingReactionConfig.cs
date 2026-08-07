using SolarHarmony.Config;
using UnityEngine;

namespace ShapeTheState.Gameplay.Character;

[ServiceConfig("Visuals")]
public class KingReactionConfig : ScriptableObject
{
    public float ReactionDuration = 0.5f;
}
