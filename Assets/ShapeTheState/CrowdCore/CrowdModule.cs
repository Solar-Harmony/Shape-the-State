using System;

namespace ShapeTheState.Crowd;

[Serializable]
public abstract class CrowdModule
{
    public bool Enabled = true;
    public virtual string DisplayName => GetType().Name;
    public virtual Type[] DependsOn => Type.EmptyTypes;
    public virtual Type[] InterchangeableWith => Type.EmptyTypes;
}
