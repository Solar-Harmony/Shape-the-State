using ArtificeToolkit.Attributes;
using UnityEngine;

namespace ShapeTheState.Gameplay.World.Attributes;

[CreateAssetMenu(menuName = "Shape the State/Kingdom/Aspect")]
public class WorldAttributeSO : ScriptableObject
{
    public string Name => name;
        
    [Required]
    public Texture2D Icon;
        
    [MinValue(0)]
    public int StartingValue;
}