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
    public Vector3 SpeechBubblePositionOffset;
    
    [BoxGroup("Floating")]
    public SpeakerFloatingConfig FloatingConfig;
}