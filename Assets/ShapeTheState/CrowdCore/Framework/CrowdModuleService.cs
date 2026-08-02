using System;

namespace SolarHarmony.Crowd2D;

public abstract class CrowdModuleService<T> : ICrowdModuleService where T : CrowdModule
{
    public Type ModuleType => typeof(T);

    void ICrowdModuleService.OnInitialize(CrowdContext ctx, CrowdModule config)
    {
        if (config is T typed) OnInitialize(ctx, typed);
    }

    void ICrowdModuleService.OnUpdate(CrowdContext ctx, float deltaTime, CrowdModule config)
    {
        if (config is T typed) OnUpdate(ctx, deltaTime, typed);
    }

    void ICrowdModuleService.OnBuildQuads(CrowdContext ctx, QuadBuilder builder, CrowdModule config)
    {
        if (config is T typed) OnBuildQuads(ctx, builder, typed);
    }

    void ICrowdModuleService.OnDispose(CrowdContext ctx, CrowdModule config)
    {
        if (config is T typed) OnDispose(ctx, typed);
    }

    void ICrowdModuleService.OnValidate(CrowdContext ctx, CrowdModule config)
    {
        if (config is T typed) OnValidate(ctx, typed);
    }

    protected virtual void OnInitialize(CrowdContext ctx, T config) { }
    protected virtual void OnUpdate(CrowdContext ctx, float deltaTime, T config) { }
    protected virtual void OnBuildQuads(CrowdContext ctx, QuadBuilder builder, T config) { }
    protected virtual void OnDispose(CrowdContext ctx, T config) { }
    protected virtual void OnValidate(CrowdContext ctx, T config) { }
}
