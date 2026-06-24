using ArtificeToolkit.Attributes;
using UnityEngine;

namespace ShapeTheState.Gameplay.Events
{
    [CreateAssetMenu(menuName = "Shape the State/Dialogue/Speaker")]
    public class SpeakerSO : ScriptableObject
    {
        public string Name => name;
        
        [Required]
        public Sprite Avatar;
    }
}