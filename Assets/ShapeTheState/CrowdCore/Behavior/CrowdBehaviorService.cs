using System;
using Unity.Collections;

namespace SolarHarmony.Crowd2D;

public abstract class CrowdBehaviorService<T> : ICrowdBehaviorService where T : CrowdBehavior
{
    public Type BehaviorConfigType => typeof(T);
    public int BehaviorIndex { get; set; }

    void ICrowdBehaviorService.OnInitialize(CrowdContext ctx, CrowdBehavior config)
    {
        if (config is T typed) OnInitialize(ctx, typed);
    }

    void ICrowdBehaviorService.OnSpawnEntity(CrowdContext ctx, CrowdBehavior config, int entityIndex)
    {
        if (config is T typed) OnSpawnEntity(ctx, typed, entityIndex);
    }

    void ICrowdBehaviorService.OnUpdateStep(CrowdContext ctx, CrowdBehavior config, float deltaTime, NativeArray<int> entityBehavior)
    {
        if (config is T typed) OnUpdateStep(ctx, typed, deltaTime, entityBehavior);
    }

    void ICrowdBehaviorService.OnDispose(CrowdContext ctx)
    {
        OnDispose(ctx);
    }

    protected virtual void OnInitialize(CrowdContext ctx, T config) { }
    protected virtual void OnSpawnEntity(CrowdContext ctx, T config, int entityIndex) { }
    protected virtual void OnUpdateStep(CrowdContext ctx, T config, float deltaTime, NativeArray<int> entityBehavior) { }
    protected virtual void OnDispose(CrowdContext ctx) { }
}
