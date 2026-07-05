using System;
using System.Collections.Generic;
using Cysharp.Threading.Tasks;
using UnityEngine.AddressableAssets;
using Zenject;

namespace ShapeTheState.Gameplay.World.Attributes;

public class WorldAttributesService : IInitializable
{
    public Dictionary<WorldAttributeSO, WorldAttribute> Attributes { get; } = new();

    public UniTaskCompletionSource AttributesLoaded { get; } = new();
    public event Action<WorldAttributeSO, int> OnAttributeModified;

    public void Initialize()
    {
        LoadAttributesAsync().Forget();
    }
        
    public int GetAttribute(WorldAttributeSO aspect) => Attributes[aspect].Value;
    public int ModifyAttribute(WorldAttributeSO aspect, int delta)
    {
        ref int value = ref Attributes[aspect].Value;
        value += delta;
        OnAttributeModified?.Invoke(aspect, value);
        return value;
    }

    private async UniTaskVoid LoadAttributesAsync()
    {
        IList<WorldAttributeSO> aspects = await Addressables.LoadAssetsAsync<WorldAttributeSO>("KingdomAspect");
        foreach (WorldAttributeSO aspect in aspects)
        {
            Attributes.Add(aspect, new WorldAttribute(aspect));
        }
            
        AttributesLoaded.TrySetResult();
    }
}