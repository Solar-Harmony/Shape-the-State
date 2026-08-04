using System;

namespace SolarHarmony.Crowd2D;

public interface ICrowdModuleService
{
    Type ModuleType { get; }
    void OnInitialize(CrowdContext ctx, CrowdModule config);
    void OnUpdate(CrowdContext ctx, float deltaTime, CrowdModule config);
    void OnBuildQuads(CrowdContext ctx, QuadBuilder builder, CrowdModule config);
    void OnDispose(CrowdContext ctx, CrowdModule config);
    void OnValidate(CrowdContext ctx, CrowdModule config);
}
