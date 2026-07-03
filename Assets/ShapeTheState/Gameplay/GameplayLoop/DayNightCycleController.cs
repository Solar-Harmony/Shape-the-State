namespace ShapeTheState.Gameplay.GameplayLoop;

/// <summary>
/// Handles the day night cycle. One "turn" = one day.
/// </summary>
public class DayNightCycleController
{
    public int CurrentDay { get; private set; } = 1;

    public void AdvanceDay()
    {
        CurrentDay++;
    }
}
