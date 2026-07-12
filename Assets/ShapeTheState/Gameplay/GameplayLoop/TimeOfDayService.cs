using System;
using System.Threading;
using Cysharp.Threading.Tasks;
using Zenject;

namespace ShapeTheState.Gameplay.GameplayLoop;

public enum TimeOfDayPhase
{
    Day,
    Sunset,
    Twilight,
    Night
}

public class TimeOfDayService : IInitializable
{
    public TimeOfDayPhase CurrentPhase { get; private set; } = TimeOfDayPhase.Day;
    public event Action<TimeOfDayPhase> OnPhaseChanged;

    private readonly TimeOfDayTweenService _tweenService;
    private CancellationTokenSource _cts;

    public TimeOfDayService(TimeOfDayTweenService tweenService)
    {
        _tweenService = tweenService;
    }

    public void Initialize()
    {
        OnPhaseChanged?.Invoke(CurrentPhase);
    }

    public void SetPhase(TimeOfDayPhase phase)
    {
        if (CurrentPhase == phase)
            return;
        CurrentPhase = phase;
        OnPhaseChanged?.Invoke(phase);
    }

    public async UniTask CycleToDay()
    {
        CancelAndRenewCts();
        var ct = _cts.Token;

        var phases = GetPhasesToDay(CurrentPhase);
        foreach (var phase in phases)
        {
            SetPhase(phase);
            await UniTask.Delay(TimeSpan.FromSeconds(_tweenService.Settings.TransitionDuration), cancellationToken: ct);
        }

        CurrentPhase = TimeOfDayPhase.Day;
        OnPhaseChanged?.Invoke(TimeOfDayPhase.Day);
    }

    private static TimeOfDayPhase[] GetPhasesToDay(TimeOfDayPhase current) => current switch
    {
        TimeOfDayPhase.Day => new[] { TimeOfDayPhase.Sunset, TimeOfDayPhase.Twilight, TimeOfDayPhase.Night },
        TimeOfDayPhase.Sunset => new[] { TimeOfDayPhase.Twilight, TimeOfDayPhase.Night },
        TimeOfDayPhase.Twilight => new[] { TimeOfDayPhase.Night },
        TimeOfDayPhase.Night => Array.Empty<TimeOfDayPhase>(),
        _ => Array.Empty<TimeOfDayPhase>()
    };

    private void CancelAndRenewCts()
    {
        _cts?.Cancel();
        _cts?.Dispose();
        _cts = new CancellationTokenSource();
    }
}
