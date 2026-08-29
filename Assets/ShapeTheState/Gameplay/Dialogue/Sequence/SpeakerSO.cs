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
    
    [BoxGroup("Visuals")]
    public bool UseSkinnedMesh = false;
    
    [BoxGroup("Visuals")] [EnableIf(nameof(UseSkinnedMesh), false)]
    public Sprite Avatar;
    
    [BoxGroup("Visuals")] [EnableIf(nameof(UseSkinnedMesh), false)]
    public Sprite AvatarSpeak;
    
    [BoxGroup("Visuals")] [EnableIf(nameof(UseSkinnedMesh))]
    public GameObject SkinnedMeshPrefab;
    
    [BoxGroup("Visuals")] [EnableIf(nameof(UseSkinnedMesh))]
    public AnimationClip SkinnedMeshAnimation;
    
    [BoxGroup("Visuals")] [EnableIf(nameof(UseSkinnedMesh))]
    public AnimationClip SkinnedMeshIdleAnimation;
    
    [BoxGroup("Transform")] 
    public Vector3 PositionOffset;
    
    [BoxGroup("Transform")] 
    public Vector3 SpeechBubblePositionOffset;
    
    [BoxGroup("Transform")]
    public bool OverrideHeightRatio = false;
    
    [BoxGroup("Transform")] [EnableIf(nameof(OverrideHeightRatio))] [ArtificeToolkit.Attributes.Range(0, 1)]
    public float DesiredHeightRatio = 0.5f;
    
    [BoxGroup("Floating")]
    public SpeakerFloatingConfig FloatingConfig;
}