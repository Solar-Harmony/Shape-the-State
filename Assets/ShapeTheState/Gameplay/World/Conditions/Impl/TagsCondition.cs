using System;
using BandoWare.GameplayTags;
using ShapeTheState.Gameplay.Dialogue;

namespace ShapeTheState.Gameplay.World.Conditions.Impl;

[Serializable]
public class TagsConditionSpec : IWorldConditionSpec
{
    public GameplayTagContainer IncludedTags;
    public GameplayTagContainer ExcludedTags;
}

[Serializable]
public class TagsCondition(WorldTagsService tagsService) : WorldCondition<TagsConditionSpec>
{
    protected override bool IsTrue(TagsConditionSpec condition)
    {
        return tagsService.Tags.HasAll(condition.IncludedTags) && !tagsService.Tags.HasAny(condition.ExcludedTags);
    }
}