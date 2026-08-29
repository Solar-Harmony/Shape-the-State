using SolarHarmony.Config;
using UnityEngine;

namespace ShapeTheState.Gameplay.Character;

[RegisterConfig("Visuals")]
public class SpriteSpeakerControllerConfig : ScriptableObject
{
    public float MoveDurationSecs = 2.5f;
    public float WalkBobAmplitude = 3f;
    public float WalkBobFrequency = 10f;
    [ArtificeToolkit.Attributes.Range(0, 1)]
    public float DefaultHeightRatio = 0.5f;
    public float FloatTransitionSecs = 0.5f;
}
