using System;
using System.Collections.Generic;
using System.Linq;
using Cysharp.Threading.Tasks;
using ShapeTheState.Gameplay.Dialogue.Sequence;
using ShapeTheState.Gameplay.World.Conditions;
using SolarHarmony.Config;
using UnityEngine;
using UnityEngine.AddressableAssets;
using Zenject;

namespace ShapeTheState.Gameplay.GameplayLoop;

public class SequencePoolService(
    WorldConditionsService conditions,
    SequenceScheduler scheduler
) : IInitializable
{
    public UniTask LoadTask { get; private set; }
    private IReadOnlyList<DialogueSequenceSO> _allSequences;

    public event Action OnNoSequenceAvailable;

#if UNITY_EDITOR
    public static readonly List<DialogueSequenceSO> DebugOverrideSequences = [];
#endif

    [Serializable, GameConfig]
    public class Config
    {
        public int MinSequencesPerDay = 5;
    }

    [Inject] private Config _config;
    
    public void Initialize()
    {
        LoadTask = LoadSequencesAsync();

        OnNoSequenceAvailable += () =>
        {
            Debug.LogWarning($"No dialogue sequence available.");
        };
    }

    private async UniTask LoadSequencesAsync()
    {
        _allSequences = (await Addressables.LoadAssetsAsync<DialogueSequenceSO>("DialogueSequence")).ToList();
        _availableSequences = _allSequences.ToHashSet();
        Debug.Assert(_allSequences.Count > 0);
    }

    // TODO: What do we do with scheduled sequences when their conditions don't match?
    private IReadOnlyList<DialogueSequenceSO> GetScheduledSequences()
    {
        return scheduler.DailySequences
            .Where(seq => conditions.Evaluate(seq.Conditions))
            .ToList();
    }
    
    private HashSet<DialogueSequenceSO> _availableSequences = [];
    
    /// <summary>
    /// Builds the list of sequences that should be played today.
    /// Starts with scheduled sequences, then adds random ones if needed.
    /// Chosen sequences will be excluded from future generations (permanently or temporarily depending on their repeat policy). 
    /// Sequences scheduled with DaysFromNow=0 via side effects are played immediately after the current sequence.
    /// </summary>
    public IEnumerable<DialogueSequenceSO> ConsumeDailySequences()
    {
        foreach (var seq in scheduler.SequencesToEnableToday)
        {
            _availableSequences.Add(seq);
        }
        
        int numSequences = 0;
        
#if UNITY_EDITOR
        if (DebugOverrideSequences.Count > 0)
        {
            foreach (var seq in DebugOverrideSequences)
            {
                yield return seq;
            }
            yield break;
        }
#endif
        
        var queue = new Queue<DialogueSequenceSO>(GetScheduledSequences());
        
        while (queue.Count > 0 || numSequences < _config.MinSequencesPerDay)
        {
            if (queue.Count == 0)
            {
                if (_availableSequences.Count == 0)
                {
                    OnNoSequenceAvailable?.Invoke();
                    yield break;
                }
                
                var seq = ChooseRandomSequence(_availableSequences);
                if (!conditions.Evaluate(seq.Conditions))
                {
                    _availableSequences.Remove(seq);
                    continue;
                }
                
                queue.Enqueue(seq);
            }
            
            var current = queue.Dequeue();
            numSequences++;
            TryConsumeSequence(current);
            yield return current;
            
            foreach (var immediate in scheduler.ConsumeImmediateQueue())
            {
                queue.Enqueue(immediate);
            }
        }
    }
    
    public void TryConsumeSequence(DialogueSequenceSO seq)
    {
        if (seq.Repeatable)
        {
            if (seq.MinDaysBeforeRepeat == 0)
            {
                return;
            }
            
            _availableSequences.Remove(seq);
            scheduler.ScheduleToEnable(seq, seq.MinDaysBeforeRepeat);
        }
        else
        {
            _availableSequences.Remove(seq);
        }
    }

    public bool IsAvailable(DialogueSequenceSO seq) => _availableSequences.Contains(seq);

    public DialogueSequenceSO ChooseRandomSequence(HashSet<DialogueSequenceSO> pool)
    {
        // TODO: This is O(n) on a hashset. 
        int idx = UnityEngine.Random.Range(0, pool.Count);
        return pool.ElementAt(idx);
    }
}
