using Unity.Burst;
using Unity.Collections;
using Unity.Jobs;
using UnityEngine;

namespace SolarHarmony.Crowd2D;

[BurstCompile]
public struct WanderBudgetStep : IJob
{
    [ReadOnly] public NativeArray<int> EntityBehavior;
    public int BehaviorIndex;
    public NativeArray<EntityLifecycle> EntityLifecycleState;
    public NativeArray<float> EntityTravelBudget;
    public int ActiveCount;
    public float DeltaTime;

    public void Execute()
    {
        for (int i = 0; i < ActiveCount; i++)
        {
            if (EntityBehavior[i] != BehaviorIndex)
                continue;

            if (EntityLifecycleState[i] != EntityLifecycle.Active)
                continue;

            float budget = EntityTravelBudget[i] - DeltaTime;
            if (budget <= 0f)
            {
                EntityLifecycleState[i] = EntityLifecycle.FadingOut;
                EntityTravelBudget[i] = 0f;
            }
            else
            {
                EntityTravelBudget[i] = budget;
            }
        }
    }
}

public class WanderBehaviorService : CrowdBehaviorService<WanderBehavior>
{
    private WanderBehaviorData _data;

    protected override void OnInitialize(CrowdContext ctx, WanderBehavior config)
    {
        _data = new WanderBehaviorData();
        _data.Allocate(ctx.MaxInstances);
        ctx.Register(_data);
    }

    protected override void OnSpawnEntity(CrowdContext ctx, WanderBehavior config, int entityIndex)
    {
        if (_data?.EntityTravelBudget.IsCreated == true)
            _data.EntityTravelBudget[entityIndex] = Random.Range(config.MinLifespan, config.MaxLifespan);
    }

    protected override void OnUpdateStep(CrowdContext ctx, WanderBehavior config, float deltaTime, NativeArray<int> entityBehavior)
    {
        if (_data == null || !_data.EntityTravelBudget.IsCreated)
            return;

        if (!ctx.TryGet<TopologicalRoadGraphData>(out var graph) || !graph.EntityLifecycleState.IsCreated)
            return;

        new WanderBudgetStep
        {
            EntityBehavior = entityBehavior,
            BehaviorIndex = BehaviorIndex,
            EntityLifecycleState = graph.EntityLifecycleState,
            EntityTravelBudget = _data.EntityTravelBudget,
            ActiveCount = ctx.ActiveCount,
            DeltaTime = deltaTime,
        }.Schedule().Complete();
    }

    protected override void OnDispose(CrowdContext ctx)
    {
        if (_data != null)
        {
            ctx.Unregister<WanderBehaviorData>();
            _data.Dispose();
            _data = null;
        }
    }
}
