using ArtificeToolkit.Attributes;
using SolarHarmony.Config;
using UnityEngine;

namespace ShapeTheState.Gameplay.Character;

[RegisterConfig("Visuals")]
public class SpriteSpeakerControllerConfig : ScriptableObject
{
    public float WalkBobAmplitude = 3f;
    public float WalkBobFrequency = 10f;
    [ArtificeToolkit.Attributes.Range(0, 1)]
    public float DefaultHeightRatio = 0.5f;
    public float FloatTransitionSecs = 0.5f;

    [MeasureUnit("m")]
    public float MetersPerUnit = 1.0f;
    
    public float DefaultHeightMeters = 1.5f;

    public float WalkDurationSecs = 2.5f;
    
    [Min(1), MeasureUnit("x")]
    public float WalkAnimSkipSpeedMultiplier = 8.0f;
}
