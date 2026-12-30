using SolarHarmony.Config;
using UnityEngine;

namespace ShapeTheState.Gameplay;

[RegisterConfig("Time of Day")]
public class TimeOfDayTweenServiceConfig : ScriptableObject
{
    public float TransitionDuration = 1.5f;
}
