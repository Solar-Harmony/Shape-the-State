using System;
using BandoWare.GameplayTags;

namespace ShapeTheState.Gameplay.Dialogue;

[Serializable]
public class HasTagConditionEvaluator(WorldTagsService tagsService) : ConditionEvaluator<HasTagsCondition>
{
    protected override bool IsTrue(HasTagsCondition condition)
    {
        return tagsService.Tags.HasAll(condition.IncludedTags) && !tagsService.Tags.HasAny(condition.ExcludedTags);
    }
}
