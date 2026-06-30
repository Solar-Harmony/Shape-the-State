using System;
using System.Collections.Generic;
using Cysharp.Threading.Tasks;
using UnityEngine.AddressableAssets;
using Zenject;

namespace ShapeTheState.Gameplay.World.Attributes;

public class WorldAttributesService : IInitializable
{
    public Dictionary<WorldAttributeSO, WorldAttribute> Aspects { get; private set; } = new();

    public UniTaskCompletionSource AspectsLoaded { get; private set; } = new();
    public event Action<WorldAttributeSO, int> OnAspectChanged;

    public void Initialize()
    {
        LoadAspectsAsync().Forget();
    }
        
    public int GetAspect(WorldAttributeSO aspect) => Aspects[aspect].Value;
    public int ModifyAspect(WorldAttributeSO aspect, int delta)
    {
        ref int value = ref Aspects[aspect].Value;
        value = Math.Max(0, value + delta);
        OnAspectChanged?.Invoke(aspect, value);
        return value;
    }

    private async UniTaskVoid LoadAspectsAsync()
    {
        IList<WorldAttributeSO> aspects = await Addressables.LoadAssetsAsync<WorldAttributeSO>("KingdomAspect");
        foreach (WorldAttributeSO aspect in aspects)
        {
            Aspects.Add(aspect, new WorldAttribute(aspect));
        }
            
        AspectsLoaded.TrySetResult();
    }
}