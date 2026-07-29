using System;
using ShapeTheState.Crowd;
using Unity.Jobs;

namespace ShapeTheState.Gameplay.World.Crowd;

[Serializable]
public class SortModuleConfig : CrowdModule
{
    public override string DisplayName => "Sort";
}

public class SortModule : CrowdModuleService<SortModuleConfig>
{
    protected override void OnUpdate(CrowdContext ctx, float deltaTime, SortModuleConfig config)
    {
        int visible = ctx.VisibleCount[0];

        new BucketSortJob
        {
            Positions     = ctx.Positions,
            SourceIndices = ctx.VisibleOrder,
            SourceCount   = visible,
            Order         = ctx.Order,
            YMin          = ctx.AreaBounds.yMin,
            YSpan         = ctx.AreaBounds.height,
            NumBuckets    = CrowdContext.NumBuckets,
            BucketCounts  = ctx.BucketCounts,
            BucketOffsets = ctx.BucketOffsets,
        }.Schedule().Complete();
    }
}
