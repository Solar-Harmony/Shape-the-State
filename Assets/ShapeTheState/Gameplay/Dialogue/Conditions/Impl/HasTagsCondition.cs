using System;
using ArtificeToolkit.Attributes;
using BandoWare.GameplayTags;

namespace ShapeTheState.Gameplay.Dialogue;

[Serializable]
public class HasTagsCondition : ICondition
{
    public GameplayTagContainer IncludedTags;
    public GameplayTagContainer ExcludedTags;
}
