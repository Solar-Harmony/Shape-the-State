using System;
using Unity.Collections;

namespace ShapeTheState.Crowd;

public class WanderBehaviorData : IDisposable
{
    public NativeArray<float> EntityTravelBudget;

    public float MinLifespan;
    public float MaxLifespan;
    public float VisibleFraction;

    public void Allocate(int maxInstances)
    {
        if (EntityTravelBudget.IsCreated)
            return;

        EntityTravelBudget = new NativeArray<float>(maxInstances, Allocator.Persistent);
    }

    public void Dispose()
    {
        if (EntityTravelBudget.IsCreated)
            EntityTravelBudget.Dispose();
    }
}
