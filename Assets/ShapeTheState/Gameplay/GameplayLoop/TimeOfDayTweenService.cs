using System;
using System.Threading;
using SolarHarmony.Config;
using UnityEngine;
using Zenject;

namespace ShapeTheState.Gameplay.GameplayLoop;

public class TimeOfDayTweenService(TimeOfDayTweenServiceConfig config) : IInitializable
{
    public TimeOfDayTweenServiceConfig Settings => config;

    public void Initialize() { }

    public CancellationTokenSource CancelAndRenew(ref CancellationTokenSource cts)
    {
        cts?.Cancel();
        cts?.Dispose();
        cts = new CancellationTokenSource();
        return cts;
    }
}
