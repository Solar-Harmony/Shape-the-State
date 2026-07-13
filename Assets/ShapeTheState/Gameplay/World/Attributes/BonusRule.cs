using System;
using ArtificeToolkit.Attributes;
using ShapeTheState.Gameplay.Dialogue.Localization;
using UnityEngine.Localization;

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
    
    [LocalizedTable("GeneralGameplay")]
    public LocalizedString RisingMessage;
    [LocalizedTable("GeneralGameplay")]
    public LocalizedString FallingMessage;
}
