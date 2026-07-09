using System;
using System.Collections.Generic;
using System.Linq;
using ShapeTheState.Utils;

namespace ShapeTheState.Gameplay.GameplayLoop.Scheduler;

/// <summary>
/// Schedules something to happen on a specific day.
/// </summary>
public abstract class Scheduler<T>(DayNightCycleController calendar) where T : class
{
    private readonly Dictionary<int, List<ScheduleEntry<T>>> _schedule = [];
    private readonly Dictionary<T, int> _payloadToDay = [];

    public void ScheduleFor(int day, T payload, Action<T> onDue = null)
    {
        if (payload == null)
            throw new ArgumentNullException(nameof(payload));

        if (day < 0)
            throw new ArgumentOutOfRangeException(nameof(day), "Cannot schedule a sequence in the past.");

        _schedule.MultimapAdd(day, new ScheduleEntry<T>(payload, onDue));
        _payloadToDay[payload] = day;
    }

    public void ScheduleIn(T sequence, int daysFromNow, Action<T> onExpiry = null)
    {
        ScheduleFor(calendar.CurrentDay + daysFromNow, sequence, onExpiry);
    }

    public IReadOnlyList<T> ConsumeDailySchedule()
    {
        if (_schedule.Remove(calendar.CurrentDay, out List<ScheduleEntry<T>> sequences))
        {
            return sequences.Select(e =>
            {
                _payloadToDay.Remove(e.Payload);
                e.OnExpiry?.Invoke(e.Payload);
                return e.Payload;
            }).ToList();
        }

        return [];
    }

    public int GetDueDay(T payload)
    {
        return _payloadToDay.GetValueOrDefault(payload, -1);
    }
}