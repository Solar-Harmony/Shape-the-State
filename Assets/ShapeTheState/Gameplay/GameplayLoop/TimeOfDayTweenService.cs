using System;
using System.Threading;
using SolarHarmony.Config;
using Zenject;

namespace ShapeTheState.Gameplay.GameplayLoop;

public class TimeOfDayTweenService(TimeOfDayTweenService.Config config) : IInitializable
{
    [Serializable, GameConfig]
    public class Config
    {
        public float TransitionDuration = 1.5f;
    }

    public Config Settings => config;

    public void Initialize() { }

    public CancellationTokenSource CancelAndRenew(ref CancellationTokenSource cts)
    {
        cts?.Cancel();
        cts?.Dispose();
        cts = new CancellationTokenSource();
        return cts;
    }
}
