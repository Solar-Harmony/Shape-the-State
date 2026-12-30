using ArtificeToolkit.Attributes;
using SolarHarmony.Config;
using UnityEngine;

namespace ShapeTheState.UI;

[RegisterConfig("UI")]
public class WorldAttributesPanelViewConfig : ScriptableObject
{
    [MeasureUnit("ms")]
    public int UpdateAnimDuration = 200;
}
