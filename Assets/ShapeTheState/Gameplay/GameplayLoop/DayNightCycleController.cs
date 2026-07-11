using System;

namespace ShapeTheState.Gameplay.GameplayLoop;

public class DayNightCycleController
{
    public int CurrentDay { get; private set; } = 1;
    public event Action<int> OnDayStart;

    public void AdvanceDay()
    {
        CurrentDay++;
        OnDayStart?.Invoke(CurrentDay);
    }
}
