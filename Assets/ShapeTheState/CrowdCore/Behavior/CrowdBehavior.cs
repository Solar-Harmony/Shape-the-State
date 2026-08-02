using System;
using UnityEngine;

namespace SolarHarmony.Crowd2D;

public enum EdgeRole
{
    Road = 0,
    Plaza = 1,
}

[Serializable]
public abstract class CrowdBehavior
{
}

public enum EntityLifecycle : byte
{
    Inactive = 0,
    FadingIn = 1,
    Active = 2,
    FadingOut = 3,
}

[Serializable]
public class BehaviorEntry
{
    [SerializeReference] public CrowdBehavior Behavior;
    [Range(0f, 1f)] public float Ratio = 1f;
}
