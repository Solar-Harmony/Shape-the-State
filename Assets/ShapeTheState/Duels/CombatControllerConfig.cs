using SolarHarmony.Config;
using UnityEngine;

namespace ShapeTheState.Duels;

[RegisterConfig("Gameplay")]
public class CombatControllerConfig : ScriptableObject
{
    public float MovementSpeedBase = 5.0f;
    public float JumpForce = 10.0f;
}