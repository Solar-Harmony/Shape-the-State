using System;
using System.Collections.Generic;
using Cysharp.Threading.Tasks;
using SolarHarmony.Config;
using UnityEngine;
using UnityEngine.AddressableAssets;
using Zenject;

namespace ShapeTheState.Gameplay.World.Attributes;

public class WorldAttributesService(
    WorldAttributesService.Config config
) : IInitializable
{
    [Serializable, GameConfig]
    public class Config
    {
        // Size of the circular buffer for the attribute history.
        public int HistorySize = 7;
    }
    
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

    public IReadOnlyList<int> GetAttributeHistory(WorldAttributeSO attribute)
    {
        return Attributes[attribute].ValueHistory;
    }

    public IReadOnlyList<int> GetDailyHistory(WorldAttributeSO attribute)
    {
        return Attributes[attribute].DailyHistory;
    }

    // Captures the current value of every attribute into its daily history buffer.
    // Should be called once per day so trend analysis reflects day-over-day change.
    public void CaptureDailySnapshot()
    {
        foreach (var attribute in Attributes.Values)
        {
            var daily = attribute.DailyHistory;
            if (daily.Count == config.HistorySize)
                daily.RemoveAt(0);

            daily.Add(attribute.Value);
        }
    }

    public void SetAttribute(WorldAttributeSO attribute, int value)
    {
        var history = Attributes[attribute].ValueHistory;
        if (history.Count == config.HistorySize)
            history.RemoveAt(0);

        history.Add(value);
        
        OnAttributeModified?.Invoke(attribute, value);
    }

    private async UniTaskVoid LoadAttributesAsync()
    {
        IList<WorldAttributeSO> aspects = await Addressables.LoadAssetsAsync<WorldAttributeSO>("WorldAttribute");
        foreach (WorldAttributeSO aspect in aspects)
        {
            Attributes.Add(aspect, new WorldAttribute(aspect, config.HistorySize));
        }
            
        AttributesLoaded.TrySetResult();
    }
}