using UnityEngine;

namespace ShapeTheState.UI.Visuals;

[CreateAssetMenu(fileName = "TimeOfDayAstralPreset", menuName = "Solar Harmony/Time of Day/Astral Preset")]
public class TimeOfDayAstralPreset : ScriptableObject
{
    [Header("Sun Y Positions")]
    public float DaySunY = 2.4f;
    public float SunsetSunY;
    public float TwilightSunY;
    public float NightSunY;

    [Header("Moon Y Positions")]
    public float DayMoonY = -0.981f;
    public float SunsetMoonY;
    public float TwilightMoonY;
    public float NightMoonY;

    [Header("Wrap")]
    public float WrapMargin = 500f;
}
