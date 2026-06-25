using ArtificeToolkit.Attributes;
using UnityEngine;

namespace ShapeTheState.Gameplay.Kingdom
{
    [CreateAssetMenu(menuName = "Shape the State/Kingdom/Aspect")]
    public class KingdomAspectSO : ScriptableObject
    {
        public string Name => name;
        
        [Required]
        public Texture2D Icon;
        
        [MinValue(0)]
        public int StartingValue;
    }
}