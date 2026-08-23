using SolarHarmony.Config;
using UnityEngine;

namespace ShapeTheState.Gameplay.Input;

[RegisterConfig("View")]
public class KingdomViewModeServiceConfig : ScriptableObject
{
    public float ThroneRoomScaleFactor = 3f;
    public float KingdomScaleFactor = 1.2f;
    public float TransitionDuration = 0.5f;
}
