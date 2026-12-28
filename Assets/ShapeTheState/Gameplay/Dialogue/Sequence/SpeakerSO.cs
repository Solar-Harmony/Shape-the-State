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
    public Sprite Avatar;
    
    [BoxGroup("Transform")] 
    public Vector2 PositionOffset;
    
    [BoxGroup("Transform")] 
    public Vector2 SpeechBubblePositionOffset;
    
    [BoxGroup("Transform")]
    public bool OverrideHeight = false;
    
    [BoxGroup("Transform")] [EnableIf(nameof(OverrideHeight))] [MeasureUnit("m")]
    public float HeightMeters = 0.5f;
    
    [BoxGroup("Floating")]
    public SpeakerHoverConfig HoverConfig;
}
