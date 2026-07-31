using System;
using UnityEngine;

namespace ShapeTheState.Crowd;

public enum BehaviorType
{
    Wander = 0,
    Plaza = 1,
}

[Serializable]
public abstract class CrowdBehavior
{
    public float ArriveDistance = 0.15f;
}

[Serializable]
public class WanderBehavior : CrowdBehavior
{
    public float MinSpeed = 0.1f;
    public float MaxSpeed = 0.2f;
}

[Serializable]
public class BehaviorEntry
{
    [SerializeReference] public CrowdBehavior Behavior;
    [Range(0f, 1f)] public float Ratio = 1f;
}
