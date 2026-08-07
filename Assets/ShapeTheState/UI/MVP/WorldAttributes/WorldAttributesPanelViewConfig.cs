using ArtificeToolkit.Attributes;
using SolarHarmony.Config;
using UnityEngine;

namespace ShapeTheState.UI.World;

[GameConfig("UI")]
public class WorldAttributesPanelViewConfig : ScriptableObject
{
    [MeasureUnit("ms")]
    public int UpdateAnimDuration = 200;
}
