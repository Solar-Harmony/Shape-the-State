using SolarHarmony.Config;
using UnityEngine;

namespace ShapeTheState.UI;

[RegisterConfig("UI")]
public class ToastViewConfig : ScriptableObject
{
    [Min(100)]
    public int DurationMs = 2000;
}
