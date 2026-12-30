using System;
using System.Text;
using ArtificeToolkit.Attributes;
using BandoWare.GameplayTags;
using SolarHarmony.ArtificeToolkitExtensions;
using UnityEngine.Scripting.APIUpdating;

namespace ShapeTheState.Gameplay;

[Serializable] [TypePickerName("Check for tags presence")]
[MovedFrom(false, "ShapeTheState.Gameplay.World.Conditions.Impl")]
public sealed class TagsConditionSpec : IWorldConditionSpec
{
    [ValidateInput(nameof(IsValid), "Need at least one tag to include or exclude!")]
    public GameplayTagContainer IncludedTags;
    public GameplayTagContainer ExcludedTags;

    private bool IsValid()
    {
        return IncludedTags.TagCount > 0 || ExcludedTags.TagCount > 0;
    }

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

public class TagsCondition(WorldTagsService tagsService) : WorldCondition<TagsConditionSpec>
{
    protected override bool IsTrue(TagsConditionSpec condition)
    {
        return tagsService.Tags.HasAll(condition.IncludedTags) && !tagsService.Tags.HasAny(condition.ExcludedTags);
    }
}