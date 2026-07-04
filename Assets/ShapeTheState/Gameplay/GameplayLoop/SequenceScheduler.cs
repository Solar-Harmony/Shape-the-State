using System;
using System.Collections.Generic;
using System.Linq;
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
    
    [MinValue(1)]
    public int Day;
}

/// <summary>
/// Schedules a sequence on a specific day.
/// </summary>
public class SequenceScheduler(DayNightCycleController calendar) : IInitializable
{
    private readonly Dictionary<int, List<DialogueSequenceSO>> _schedule = [];

    // FIXME: This probably shouldn't be here. Maybe we could have a generic schedule with callbacks?
    private readonly Dictionary<int, List<DialogueSequenceSO>> _disabledSequencesSchedule = [];
    
    // Sequences scheduled to play immediately after the current sequence (DaysFromNow = 0).
    private readonly List<DialogueSequenceSO> _immediateQueue = [];
    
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
        Debug.Assert(sequence, "Tried to schedule null sequence");
        Debug.Assert(daysFromNow >= 0, "Tried to schedule sequence to the past");

        if (daysFromNow == 0)
        {
            _immediateQueue.Add(sequence);
            return;
        }
        
        int key = calendar.CurrentDay + daysFromNow;
        _schedule.MultimapAdd(key, sequence);
    }

    public IReadOnlyList<DialogueSequenceSO> ConsumeImmediateQueue()
    {
        var items = _immediateQueue.ToList();
        _immediateQueue.Clear();
        return items;
    }

    public void ScheduleToEnable(DialogueSequenceSO sequence, int daysFromNow)
    {
        int key = calendar.CurrentDay + daysFromNow;
        _disabledSequencesSchedule.MultimapAdd(key, sequence);
    }
    
    public void ScheduleFor(DialogueSequenceSO sequence, int specificDay)
    {
        Debug.Assert(sequence, "Tried to schedule null sequence");
        Debug.Assert(specificDay >= 0, "Tried to schedule to negative day");
        
        _schedule.MultimapAdd(specificDay, sequence);
    }

    public void ClearDay(int day)
    {
        Debug.Assert(_schedule.ContainsKey(day), "Tried to clear non-existent day");
        _schedule.Remove(day);
    }

    public int GetScheduledDay(DialogueSequenceSO sequence)
    {
        foreach (var kvp in _schedule)
        {
            if (kvp.Value.Contains(sequence))
                return kvp.Key;
        }
        return -1;
    }

    public int GetReEnableDay(DialogueSequenceSO sequence)
    {
        foreach (var kvp in _disabledSequencesSchedule)
        {
            if (kvp.Value.Contains(sequence))
                return kvp.Key;
        }
        return -1;
    }
}
