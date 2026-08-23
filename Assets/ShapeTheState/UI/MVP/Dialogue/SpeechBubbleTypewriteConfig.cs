using ArtificeToolkit.Attributes;
using SolarHarmony.Config;
using UnityEngine;

namespace ShapeTheState.UI.Dialogue;

[RegisterConfig("Dialogue")]
public class SpeechBubbleTypewriteConfig : ScriptableObject
{
    [MeasureUnit("x")] [ArtificeToolkit.Attributes.Range(0.5f, 10f)]
    public float PauseLengthMultiplier = 1.0f;

    [MeasureUnit("ms")]
    public int TransitionDuration = 250;

    [MeasureUnit("ms")]
    public int DefaultPauseMs = 20;

    [MeasureUnit("ms")]
    public int ShortPunctuationPauseMs = 40;

    [MeasureUnit("ms")]
    public int MediumPunctuationPauseMs = 80;

    [MeasureUnit("ms")]
    public int LongPunctuationPauseMs = 160;
}
