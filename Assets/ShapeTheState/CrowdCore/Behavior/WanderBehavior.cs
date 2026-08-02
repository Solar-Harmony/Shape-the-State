using System;

namespace SolarHarmony.Crowd2D;

[Serializable]
public class WanderBehavior : CrowdBehavior
{
    public float MinSpeed = 0.1f;
    public float MaxSpeed = 0.2f;
    public float MinLifespan = 10f;
    public float MaxLifespan = 30f;
}
