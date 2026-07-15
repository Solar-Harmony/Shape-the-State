using System;
using ArtificeToolkit.Attributes;
using UnityEngine;

namespace ShapeTheState.Gameplay.World.Attributes;

[CreateAssetMenu(menuName = "Shape the State/Kingdom/Aspect")]
public class WorldAttributeSO : ScriptableObject, IEquatable<WorldAttributeSO>
{
    public string Name => name;
        
    [Required]
    public Texture2D Icon;
        
    [MinValue(0)]
    public int StartingValue;
    
    public bool Equals(WorldAttributeSO other) => name == other?.name;
    public override bool Equals(object other) => other is WorldAttributeSO attribute && Equals(attribute);
    public override int GetHashCode() => name.GetHashCode(StringComparison.Ordinal);   
}