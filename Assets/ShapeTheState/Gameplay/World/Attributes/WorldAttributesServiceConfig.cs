using SolarHarmony.Config;
using UnityEngine;

namespace ShapeTheState.Gameplay.World.Attributes;

[RegisterConfig("Attributes")]
public class WorldAttributesServiceConfig : ScriptableObject
{
    // Size of the circular buffer for the attribute history.
    public int HistorySize = 7;
}
