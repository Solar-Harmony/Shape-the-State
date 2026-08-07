using UnityEngine;

namespace ShapeTheState.UI.Visuals;

[CreateAssetMenu(fileName = "TimeOfDayLight2DPreset", menuName = "Solar Harmony/Time of Day/Light 2D Preset")]
public class TimeOfDayLight2DPreset : ScriptableObject
{
    [Header("Day uses the Light2D's edit-mode color & intensity")]
    [Header("Phase Settings")]
    public Color SunsetColor = new(1f, 0.5f, 0.2f);
    public float SunsetIntensity = 0.7f;
    public Color TwilightColor = new(0.4f, 0.3f, 0.6f);
    public float TwilightIntensity = 0.5f;
    public Color NightColor = new(0.1f, 0.1f, 0.3f);
    public float NightIntensity = 0.2f;
}
