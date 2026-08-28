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
    
    [BoxGroupBegin("Visuals")]
    public bool UseSkinnedMesh = false;
    [EnableIf("!UseSkinnedMesh")]
    public Sprite Avatar;
    [EnableIf("!UseSkinnedMesh")]
    public Sprite AvatarSpeak;
    [EnableIf("UseSkinnedMesh")]
    public GameObject SkinnedMeshPrefab;
    
    [ArtificeToolkit.Attributes.Space(8)]
    public Vector3 PositionOffset;
    public Vector3 SpeechBubblePositionOffset;
    
    [BoxGroup("Floating")]
    public SpeakerFloatingConfig FloatingConfig;
}