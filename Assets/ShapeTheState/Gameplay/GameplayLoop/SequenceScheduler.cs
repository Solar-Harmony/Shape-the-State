using System;
using System.Collections.Generic;
using ArtificeToolkit.Attributes;
using ShapeTheState.Gameplay.Dialogue.Sequence;
using ShapeTheState.Utils;
using SolarHarmony.Config;
using UnityEngine;
using Zenject;

namespace ShapeTheState.Gameplay.GameplayLoop;

[Serializable]
public class ScheduleSequence
{
    [Required]
    public DialogueSequenceSO Sequence;
    
    [Min(1)]
    public int Day;
}

/// <summary>
/// Schedules a sequence in N turns.
/// </summary>
public class SequenceScheduler(DayNightCycleController calendar) : IInitializable
{
    private readonly Dictionary<int, List<DialogueSequenceSO>> _schedule = [];
    
    // FIXME: This probably shouldn't be here. Maybe we could have a generic schedule with callbacks?
    private readonly Dictionary<int, List<DialogueSequenceSO>> _disabledSequencesSchedule = [];
    
    [Serializable, GameConfig]
    public class Config
    {
        public List<ScheduleSequence> ScheduledSequences = [];
    }
    
    [Inject]
    private Config _config;
    
    public void Initialize()
    {
       foreach (var sequence in _config.ScheduledSequences)
       {
           ScheduleFor(sequence.Sequence, sequence.Day);
       }
    }
    
    // FIXME: We never clear past days' sequences
    public IReadOnlyList<DialogueSequenceSO> DailySequences
    {
        get
        {
            _schedule.TryGetValue(calendar.CurrentDay, out var sequences);
            return sequences ?? [];
        }
    }
    
    public IReadOnlyList<DialogueSequenceSO> SequencesToEnableToday
    {
        get
        {
            _disabledSequencesSchedule.TryGetValue(calendar.CurrentDay, out var sequences);
            return sequences ?? [];
        }
    }

    public void ScheduleIn(DialogueSequenceSO sequence, int daysFromNow)
    {
        int key = calendar.CurrentDay + daysFromNow;
        _schedule.MultimapAdd(key, sequence);
    }
    
    public void ScheduleToEnable(DialogueSequenceSO sequence, int daysFromNow)
    {
        int key = calendar.CurrentDay + daysFromNow;
        _disabledSequencesSchedule.MultimapAdd(key, sequence);
    }

    public void ScheduleFor(DialogueSequenceSO sequence, int specificDay)
    {
        _schedule.MultimapAdd(specificDay, sequence);
    }
}