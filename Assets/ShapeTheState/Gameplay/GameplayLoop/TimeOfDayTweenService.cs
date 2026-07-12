using System;
using System.Threading;
using SolarHarmony.Config;
using Zenject;

namespace ShapeTheState.Gameplay.GameplayLoop;

public class TimeOfDayTweenService : IInitializable
{
    [Serializable, GameConfig]
    public class Config
    {
        public float TransitionDuration = 1.5f;
    }

    private readonly Config _config;

    public Config Settings => _config;

    public TimeOfDayTweenService(Config config)
    {
        _config = config;
    }

    public void Initialize() { }

    public CancellationTokenSource CancelAndRenew(ref CancellationTokenSource cts)
    {
        cts?.Cancel();
        cts?.Dispose();
        cts = new CancellationTokenSource();
        return cts;
    }
}
