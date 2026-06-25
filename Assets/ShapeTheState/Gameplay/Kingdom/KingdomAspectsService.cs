using System;
using System.Collections.Generic;
using Cysharp.Threading.Tasks;
using UnityEngine.AddressableAssets;
using Zenject;

namespace ShapeTheState.Gameplay.Kingdom
{
    public class KingdomAspectsService : IInitializable
    {
        public Dictionary<KingdomAspectSO, KingdomAspect> Aspects { get; private set; } = new();

        public UniTaskCompletionSource AspectsLoaded { get; private set; } = new();
        public event Action<KingdomAspectSO, int> OnAspectChanged;

        public void Initialize()
        {
            LoadAspectsAsync().Forget();
        }
        
        public int GetAspect(KingdomAspectSO aspect) => Aspects[aspect].Value;
        public int ModifyAspect(KingdomAspectSO aspect, int delta)
        {
            ref int value = ref Aspects[aspect].Value;
            value = Math.Max(0, value + delta);
            OnAspectChanged?.Invoke(aspect, value);
            return value;
        }

        private async UniTaskVoid LoadAspectsAsync()
        {
            IList<KingdomAspectSO> aspects = await Addressables.LoadAssetsAsync<KingdomAspectSO>("KingdomAspect");
            foreach (KingdomAspectSO aspect in aspects)
            {
                Aspects.Add(aspect, new KingdomAspect(aspect));
            }
            
            AspectsLoaded.TrySetResult();
        }
    }
}