using Unity.Collections;

namespace SolarHarmony.Crowd2D;

public class WanderBehaviorData : ICrowdBehaviorState
{
    public NativeArray<float> EntityTravelBudget;

    public void Allocate(int maxInstances)
    {
        if (EntityTravelBudget.IsCreated)
            return;

        EntityTravelBudget = new NativeArray<float>(maxInstances, Allocator.Persistent);
    }

    public void Swap(int dst, int src)
    {
        if (EntityTravelBudget.IsCreated)
            EntityTravelBudget[dst] = EntityTravelBudget[src];
    }

    public void Dispose()
    {
        if (EntityTravelBudget.IsCreated)
            EntityTravelBudget.Dispose();
    }
}
