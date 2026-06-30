namespace ShapeTheState.Gameplay.GameplayLoop;

/// <summary>
/// Handles the day night cycle. One "turn" = one day.
/// </summary>
public class DayNightCycleController
{
    public float TimeOfDay { get; private set; }
    public int Today { get; private set; }
}