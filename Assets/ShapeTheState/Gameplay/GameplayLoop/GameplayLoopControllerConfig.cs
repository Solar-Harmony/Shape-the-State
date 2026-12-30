using ArtificeToolkit.Attributes;
using SolarHarmony.Config;
using UnityEngine;

namespace ShapeTheState.Gameplay;

[RegisterConfig("Gameplay Loop")]
public class GameplayLoopControllerConfig : ScriptableObject
{
    [BoxGroup("Debug")]
    public bool DoSpeakerAnimation = true;
}
