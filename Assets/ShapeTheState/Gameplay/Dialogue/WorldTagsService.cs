using BandoWare.GameplayTags;

namespace ShapeTheState.Gameplay.Dialogue;

public class WorldTagsService
{
    public GameplayTagContainer Tags { get; } = [];
    
    public void AddTag(GameplayTag tag)
    {
        Tags.AddTag(tag);
    }

    public void RemoveTag(GameplayTag tag)
    {
        Tags.RemoveTag(tag);
    }
}