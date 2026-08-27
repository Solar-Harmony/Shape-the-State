using System;
using ArtificeToolkit.Attributes;

namespace ShapeTheState.Gameplay.Dialogue.Sequence;

[Serializable]
public class SpeakerFloatingConfig
{
    public bool Enabled;
    
    [MeasureUnit("u")] 
    public float Amplitude = 0.2f;
    
    public float Frequency = 1.2f;
    
    [MeasureUnit("°")] 
    public float SwayAngle = 2f;
    
    public float SwayFrequency = 0.6f;
}