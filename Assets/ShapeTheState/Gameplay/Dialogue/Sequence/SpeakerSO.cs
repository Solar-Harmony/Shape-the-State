using ArtificeToolkit.Attributes;
using ShapeTheState.Gameplay.Dialogue;
using ShapeTheState.Gameplay.Dialogue.Localization;
using UnityEngine;
using UnityEngine.Localization;

namespace ShapeTheState.Gameplay.Dialogue.Sequence;

[CreateAssetMenu(menuName = "Shape the State/Dialogue/Speaker")]
public class SpeakerSO : ScriptableObject
{
    [LocalizedTable("Dialogues")]
    public LocalizedString Name;
        
    [Required]
    public Sprite Avatar;
    public Sprite AvatarSpeak;
    public Vector3 PositionOffset;
    public Vector3 SpeechBubblePositionOffset;

    public bool UseSkinnedMesh = false;
    public GameObject SkinnedMeshPrefab;
    
    [BoxGroup("Floating")]
    public SpeakerFloatingConfig FloatingConfig;
}