using System;
using UnityEngine.InputSystem.LowLevel;

namespace ShapeTheState.Gameplay.GameplayLoop;

/// <summary>
/// Handles the day night cycle. One "turn" = one day.
/// </summary>
public class DayNightCycleController
{
    public const int StartHour = 8;
    public int CurrentDay { get; private set; } = 1;
    public int CurrentHour24 { get; private set; } = StartHour;
    public float CurrentTime01 => CurrentHour24 / 24.0f;

    public delegate void DayDelegate(int day);
    public delegate void HourDelegate(int hour);
    
    public event DayDelegate OnDayStart;
    public event HourDelegate OnTimePassed;

    // time is scripted and used only to drive visuals
    // each sequence played adds one hour, until we reach late night
    // no need to wrap around, it's unlikely we get 24 sequences per day anyway
    public void AdvanceTime(int numHours)
    {
        CurrentHour24 = Math.Min(CurrentHour24 + numHours, 23);
        OnTimePassed?.Invoke(CurrentHour24);
    }
    
    public void AdvanceDay()
    {
        CurrentDay++;
        CurrentHour24 = StartHour;
        OnTimePassed?.Invoke(CurrentHour24);
        OnDayStart?.Invoke(CurrentDay);
    }
}
