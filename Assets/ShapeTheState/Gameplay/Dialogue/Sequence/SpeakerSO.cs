using System;
using ArtificeToolkit.Attributes;
using UnityEngine;

namespace ShapeTheState.Gameplay.Dialogue.Sequence;

[CreateAssetMenu(menuName = "Shape the State/Dialogue/Speaker")]
public class SpeakerSO : ScriptableObject
{
    public string Name => name;
        
    [Required]
    public Sprite Avatar;

    public Sprite AvatarSpeak;

    public Vector3 PositionOffset;
    
    [Serializable]
    public class FloatConfig
    {
        public bool Enabled;
        
        [MeasureUnit("u")]
        public float Amplitude = 0.2f;
        
        public float Frequency = 1.2f;
        
        [MeasureUnit("°")]
        public float SwayAngle = 2f;
        
        public float SwayFrequency = 0.6f;
    }
    
    [BoxGroup("Floating")]
    public FloatConfig Floats;
}