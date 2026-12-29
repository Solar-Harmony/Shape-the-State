using ArtificeToolkit.Attributes;
using SolarHarmony.ArtificeToolkitExtensions;
using SolarHarmony.Config;
using UnityEngine;

namespace ShapeTheState.Gameplay.Character;

[RegisterConfig("Visuals")]
public class SpriteSpeakerControllerConfig : ScriptableObject
{
    [MeasureUnit("m")]
    public float MetersPerUnit = 1.0f;
    public float DefaultHeightMeters = 1.5f;
    
    public Vector2 BaseRestPositionOffset;
    
    [HorizontalLine]
    public float WalkDurationSecs = 2.5f;
    [Min(1), MeasureUnit("x")] 
    public float WalkAnimSkipSpeedMultiplier = 8.0f;
    public float WalkBobAmplitude = 3f;
    public float WalkBobFrequency = 10f;
}
