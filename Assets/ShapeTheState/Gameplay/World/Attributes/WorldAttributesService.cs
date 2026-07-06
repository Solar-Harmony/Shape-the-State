using System;
using System.Collections.Generic;
using Cysharp.Threading.Tasks;
using UnityEngine;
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
        
    public int GetAttribute(WorldAttributeSO attribute)
    {
        return Attributes[attribute].Value;
    }

    public void SetAttribute(WorldAttributeSO attribute, int value)
    {
        Attributes[attribute].Value = value;
        OnAttributeModified?.Invoke(attribute, value);
    }

    private async UniTaskVoid LoadAttributesAsync()
    {
        IList<WorldAttributeSO> aspects = await Addressables.LoadAssetsAsync<WorldAttributeSO>("WorldAttribute");
        foreach (WorldAttributeSO aspect in aspects)
        {
            Attributes.Add(aspect, new WorldAttribute(aspect));
        }
            
        AttributesLoaded.TrySetResult();
    }
}