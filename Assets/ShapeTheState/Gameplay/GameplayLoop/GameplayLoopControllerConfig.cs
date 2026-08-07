using ArtificeToolkit.Attributes;
using SolarHarmony.Config;
using UnityEngine;

namespace ShapeTheState.Gameplay.GameplayLoop;

[ServiceConfig("Gameplay Loop")]
public class GameplayLoopControllerConfig : ScriptableObject
{
    [BoxGroup("Debug")]
    public bool DoSpeakerAnimation = true;
}
