using SolarHarmony.Config;
using UnityEngine;

namespace ShapeTheState.UI.Toast;

[GameConfig("UI")]
public class ToastViewConfig : ScriptableObject
{
    [Min(100)]
    public int DurationMs = 2000;
}
