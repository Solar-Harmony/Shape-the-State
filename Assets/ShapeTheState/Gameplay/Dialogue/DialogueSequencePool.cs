using System;
using System.Collections.Generic;
using System.Linq;
using Cysharp.Threading.Tasks;
using ShapeTheState.Gameplay.Dialogue.Sequence;
using ShapeTheState.Gameplay.GameplayLoop.Scheduler;
using ShapeTheState.Gameplay.World.Conditions;
using SolarHarmony.Config;
using UnityEngine;
using UnityEngine.AddressableAssets;
using Zenject;

namespace ShapeTheState.Gameplay.Dialogue;

public class DialogueSequencePool(
    WorldConditionsService conditions,
    SequenceDayScheduler scheduleScheduler,
    SequenceRepeatCooldownScheduler sequenceRepeatCooldownScheduler,
    DialogueHistory history,
    DialogueSequencePool.Config config
) : IInitializable
{
    [Serializable, GameConfig]
    public class Config
    {
        public int MinSequencesPerDay = 5;
        public List<ScheduledSequence> ScheduledSequences = [];
    }
    
    public UniTask LoadTask { get; private set; }
    private IReadOnlyList<DialogueSequenceSO> _allSequences = [];
    private IReadOnlyList<DialogueSequenceSO> _conditionalSequences = [];
    private IndexedSet<DialogueSequenceSO> _randomSequencesPool = [];
    private readonly List<DialogueSequenceSO> _quarantinedPool = [];
    private int _playedToday;
    public event Action OnNoSequenceAvailable;

#if UNITY_EDITOR
    public static readonly List<DialogueSequenceSO> DebugOverrideSequences = [];
#endif
    
    public void Initialize()
    {
        LoadTask = LoadSequencesAsync();
        LoadScheduledSequences();

        OnNoSequenceAvailable += () =>
        {
            Debug.LogWarning($"No random dialogue sequence available.");
        };
    }

    private void LoadScheduledSequences()
    {
        foreach (var entry in config.ScheduledSequences)
        {
            scheduleScheduler.ScheduleFor(entry.Day, entry.Sequence);
        }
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
        sequenceRepeatCooldownScheduler.ConsumeDailySchedule();
        _playedToday = 0;

        foreach (var seq in _quarantinedPool)
        {
            if (!_randomSequencesPool.Contains(seq))
                _randomSequencesPool.Add(seq);
        }
        _quarantinedPool.Clear();

        var scheduled = scheduleScheduler.ConsumeDailySchedule();
        foreach (var seq in scheduled)
        {
            if (!seq.Repeatable && history.GetPlayCount(seq) > 0)
                continue;

            int cooldownDueDay = sequenceRepeatCooldownScheduler.GetDueDay(seq);
            if (cooldownDueDay != -1)
            {
                scheduleScheduler.ScheduleFor(cooldownDueDay, seq);
                continue;
            }

            foreach (var result in RecursiveYieldSequence(seq))
            {
                yield return result;
            }
        }

        foreach (var seq in _conditionalSequences)
        {
            if (!seq.Repeatable && history.GetPlayCount(seq) > 0)
                continue;

            if (!conditions.Evaluate(seq.Conditions))
                continue;

            bool bInCooldown = sequenceRepeatCooldownScheduler.GetDueDay(seq) != -1;
            if (bInCooldown)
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
                _quarantinedPool.Add(seq);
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
            var subScheduledSequences = scheduleScheduler.ConsumeDailySchedule();
            if (subScheduledSequences.Count == 0)
                yield break;
            
            foreach (var sub in subScheduledSequences)
            {
                // note that we don't increment _playedToday here. immediately scheduled sequences don't count towards the min
                // since they're usually "reactions" by another character
                TryConsumeSequence(sub);
                yield return sub;
            }
        }
    }

    private void TryConsumeSequence(DialogueSequenceSO sequence)
    {
        if (sequence.ConditionPolicy == DialogueConditionPolicy.Ignore)
        {
            if (sequence.Repeatable && sequence.MinDaysBeforeRepeat > 0)
            {
                sequenceRepeatCooldownScheduler.ScheduleIn(sequence, sequence.MinDaysBeforeRepeat);
            }

            return;
        }

        if (sequence.ConditionPolicy == DialogueConditionPolicy.Force)
        {
            if (sequence.Repeatable && sequence.MinDaysBeforeRepeat > 0)
            {
                sequenceRepeatCooldownScheduler.ScheduleIn(sequence, sequence.MinDaysBeforeRepeat);
            }

            return;    
        }

        if (sequence.Repeatable)
        {
            if (sequence.MinDaysBeforeRepeat == 0)
                return;

            if (_randomSequencesPool.Contains(sequence)) 
                _randomSequencesPool.Remove(sequence);
            
            sequenceRepeatCooldownScheduler.ScheduleIn(
                sequence, 
                sequence.MinDaysBeforeRepeat, 
                seq => _randomSequencesPool.Add(seq));
        }
        else if (_randomSequencesPool.Contains(sequence))
        {
            _randomSequencesPool.Remove(sequence);
        }
    }

    public bool IsAvailable(DialogueSequenceSO seq) => _randomSequencesPool.Contains(seq);
}
