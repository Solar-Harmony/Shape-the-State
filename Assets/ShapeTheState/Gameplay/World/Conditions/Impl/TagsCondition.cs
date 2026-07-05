using System;
using System.Collections.Generic;
using System.Text;
using BandoWare.GameplayTags;
using ShapeTheState.Gameplay.Dialogue;

namespace ShapeTheState.Gameplay.World.Conditions.Impl;

[Serializable]
public class TagsConditionSpec : IWorldConditionSpec
{
    public GameplayTagContainer IncludedTags;
    public GameplayTagContainer ExcludedTags;

    public string Describe()
    {
        if (IncludedTags.TagCount + ExcludedTags.TagCount > 5)
        {
            return $"has {IncludedTags.TagCount} tags and does not have {ExcludedTags.TagCount} tags";
        }

        StringBuilder builder = new();
        builder.Append("has tags: ");

        foreach (var tag in IncludedTags)
        {
            builder.Append(tag);
            builder.Append(", ");
        }
            
        builder.Append(" and does not have tags: ");
            
        foreach (var tag in ExcludedTags)
        {
            builder.Append(tag);
        }
            
        return builder.ToString();
    }
}

[Serializable]
public class TagsCondition(WorldTagsService tagsService) : WorldCondition<TagsConditionSpec>
{
    protected override bool IsTrue(TagsConditionSpec condition)
    {
        return tagsService.Tags.HasAll(condition.IncludedTags) && !tagsService.Tags.HasAny(condition.ExcludedTags);
    }
}