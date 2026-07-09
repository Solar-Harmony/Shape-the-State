using System;
using System.Collections.Generic;
using System.Linq;
using Cysharp.Threading.Tasks;
using ShapeTheState.Gameplay.Dialogue;
using ShapeTheState.Gameplay.Dialogue.Sequence;
using ShapeTheState.Gameplay.World.Conditions;
using SolarHarmony.Config;
using UnityEngine;
using UnityEngine.AddressableAssets;
using Zenject;

namespace ShapeTheState.Gameplay.GameplayLoop;

public class SequencePoolService(
    WorldConditionsService conditions,
    SequenceScheduler scheduler,
    SequencePoolService.Config config
) : IInitializable
{
    [Serializable, GameConfig]
    public class Config
    {
        public int MinSequencesPerDay = 5;
    }
    
    public UniTask LoadTask { get; private set; }
    private IReadOnlyList<DialogueSequenceSO> _allSequences = [];
    private IReadOnlyList<DialogueSequenceSO> _conditionalSequences = [];
    private IndexedSet<DialogueSequenceSO> _randomSequencesPool = [];
    private int _playedToday;
    public event Action OnNoSequenceAvailable;

#if UNITY_EDITOR
    public static readonly List<DialogueSequenceSO> DebugOverrideSequences = [];
#endif
    
    public void Initialize()
    {
        LoadTask = LoadSequencesAsync();

        OnNoSequenceAvailable += () =>
        {
            Debug.LogWarning($"No random dialogue sequence available.");
        };
    }

    private async UniTask LoadSequencesAsync()
    {
        var sequences = await Addressables.LoadAssetsAsync<DialogueSequenceSO>("DialogueSequence");
        _allSequences = sequences.ToList();
        _randomSequencesPool = sequences
            .Where(seq => seq.ConditionPolicy == DialogueConditionPolicy.Filter)
            .ToIndexedSet();
        _conditionalSequences = sequences
            .Where(seq => seq.ConditionPolicy == DialogueConditionPolicy.Force)
            .ToList();
        
        Debug.Assert(_allSequences.Count > 0);
    }
    
    /// <summary>
    /// Builds the list of sequences that should be played today.
    /// 1. Checks if repeatable sequences on cooldown can now be played again 
    /// 2. Plays today's scheduled sequences, with recursive side-effect drain
    /// 3. Plays force-policy sequences whose conditions are met
    /// 4. If we still have time, fills remaining from random pool
    /// Sequences scheduled with DaysFromNow=0 via side effects play immediately
    /// after the triggering sequence (recursively).
    /// </summary>
    public IEnumerable<DialogueSequenceSO> ConsumeDailySequences()
    {
        foreach (var seq in scheduler.SequencesToEnableToday)
        {
            _randomSequencesPool.Add(seq);
        }
        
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

        _playedToday = 0;
        
        var scheduled = scheduler.ConsumeDailySequences();
        foreach (var seq in scheduled)
        {
            foreach (var result in RecursiveYieldSequence(seq))
            {
                yield return result;
            }
        }

        foreach (var seq in _conditionalSequences)
        {
            if (!conditions.Evaluate(seq.Conditions))
                continue;

            foreach (var result in RecursiveYieldSequence(seq))
            {
                yield return result;
            }
        }

        while (_playedToday < config.MinSequencesPerDay)
        {
            if (_randomSequencesPool.Count == 0)
            {
                OnNoSequenceAvailable?.Invoke();
                yield break;
            }

            var seq = _randomSequencesPool.GetRandom();
            if (!conditions.Evaluate(seq.Conditions))
            {
                _randomSequencesPool.Remove(seq);
                continue;
            }
            
            foreach (var result in RecursiveYieldSequence(seq))
                yield return result;
        }
    }

    private IEnumerable<DialogueSequenceSO> RecursiveYieldSequence(DialogueSequenceSO sequence)
    {
        _playedToday++;
        TryConsumeSequence(sequence);
        yield return sequence;

        while (true)
        {
            var immediates = scheduler.ConsumeDailySequences();
            if (immediates.Count == 0)
                yield break;
            
            foreach (var sub in immediates)
            {
                _playedToday++;
                TryConsumeSequence(sub);
                yield return sub;
            }
        }
    }

    public void TryConsumeSequence(DialogueSequenceSO seq)
    {
        if (seq.Repeatable)
        {
            if (seq.MinDaysBeforeRepeat == 0)
                return;

            if (_randomSequencesPool.Contains(seq)) 
                _randomSequencesPool.Remove(seq);
            
            scheduler.ScheduleToEnable(seq, seq.MinDaysBeforeRepeat);
        }
        else if (_randomSequencesPool.Contains(seq))
        {
            _randomSequencesPool.Remove(seq);
        }
    }

    public bool IsAvailable(DialogueSequenceSO seq) => _randomSequencesPool.Contains(seq);
}
