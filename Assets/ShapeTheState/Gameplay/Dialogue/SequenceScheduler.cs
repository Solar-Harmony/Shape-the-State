using System;
using System.Collections.Generic;
using System.Linq;
using ArtificeToolkit.Attributes;
using ShapeTheState.Gameplay.Dialogue.Sequence;
using ShapeTheState.Utils;
using SolarHarmony.Config;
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

public record ScheduleEntry<T>(T Payload, Action<T> OnExpiry);

/// <summary>
/// Schedules something to happen on a specific day.
/// </summary>
public class DayScheduler<T>(DayNightCycleController calendar) where T : class
{
    private readonly Dictionary<int, List<ScheduleEntry<T>>> _schedule = [];
    
    // Absolute schedule.
    public void ScheduleFor(int day, T payload, Action<T> onDue = null)
    {
        if (payload == null)
            throw new ArgumentNullException(nameof(payload));
        
        if (day < 0)
            throw new ArgumentOutOfRangeException(nameof(day), "Cannot schedule a sequence in the past.");
        
        _schedule.MultimapAdd(day, new ScheduleEntry<T>(payload, onDue));
    }
    
    // Relative schedule.
    public void ScheduleIn(T sequence, int daysFromNow, Action<T> onExpiry = null)
    {
        ScheduleFor(calendar.CurrentDay + daysFromNow, sequence, onExpiry);
    }
    
    // Returns the schedule for the current day and clears it.
    public IReadOnlyList<T> DrainDailySchedule()
    {
        if (_schedule.Remove(calendar.CurrentDay, out List<ScheduleEntry<T>> sequences))
        {
            return sequences.Select(e =>
            {
                e.OnExpiry?.Invoke(e.Payload);
                return e.Payload;
            }).ToList();
        }
        
        return [];
    }

    public int GetDueDay(T payload)
    {
        return _schedule
            .Where(pair => pair.Value.Any(e => e.Payload == payload))
            .Select(pair => pair.Key)
            .Min();
    }
}

/// <summary>
/// Schedules a sequence on a specific day.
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

    public IReadOnlyList<DialogueSequenceSO> ConsumeDailySequences()
    {
        return _schedule.Remove(calendar.CurrentDay, out var sequences) 
            ? sequences 
            : [];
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
        if (!sequence) 
            throw new ArgumentNullException(nameof(sequence));
        
        if (daysFromNow < 0)
            throw new ArgumentOutOfRangeException(nameof(daysFromNow), "Cannot schedule a sequence in the past.");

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
        if (!sequence)
            throw new ArgumentNullException(nameof(sequence));
        
        if (specificDay < 0)
            throw new ArgumentOutOfRangeException(nameof(specificDay), "Cannot schedule a sequence in the past.");
        
        _schedule.MultimapAdd(specificDay, sequence);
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
