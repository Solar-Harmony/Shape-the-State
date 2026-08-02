using System;
using Unity.Collections;

namespace SolarHarmony.Crowd2D;

public interface ICrowdBehaviorState : IDisposable
{
    void Allocate(int maxInstances);
    void Swap(int dst, int src);
}

public interface ICrowdBehaviorService
{
    Type BehaviorConfigType { get; }
    int BehaviorIndex { get; set; }
    void OnInitialize(CrowdContext ctx, CrowdBehavior config);
    void OnSpawnEntity(CrowdContext ctx, CrowdBehavior config, int entityIndex);
    void OnUpdateStep(CrowdContext ctx, CrowdBehavior config, float deltaTime, NativeArray<int> entityBehavior);
    void OnDispose(CrowdContext ctx);
}
