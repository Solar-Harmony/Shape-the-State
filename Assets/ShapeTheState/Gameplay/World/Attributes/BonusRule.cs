using System;
using ArtificeToolkit.Attributes;

namespace ShapeTheState.Gameplay.World.Attributes;

[Serializable]
public class BonusRule
{
    [Required]
    public WorldAttributeSO Source;
    [Required]
    public WorldAttributeSO Target;

    public int HighThreshold = 50;

    public float HighRisingRatio = 0.01f;
    public float HighFallingRatio = 0.02f;
    public float LowRisingRatio = 0.02f;
    public float LowFallingRatio = 0.01f;
    public int MinBonus = 1;

    public string RisingMessage;
    public string FallingMessage;
}
