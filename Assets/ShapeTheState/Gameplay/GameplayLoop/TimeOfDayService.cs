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

public class TimeOfDayService(TimeOfDayTweenService tweenService) : IInitializable
{
    public TimeOfDayPhase CurrentPhase { get; private set; } = TimeOfDayPhase.Day;
    public event Action<TimeOfDayPhase> OnPhaseChanged;

    private CancellationTokenSource _cts;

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
            await UniTask.Delay(TimeSpan.FromSeconds(tweenService.Settings.TransitionDuration), cancellationToken: ct);
        }

        CurrentPhase = TimeOfDayPhase.Day;
        OnPhaseChanged?.Invoke(TimeOfDayPhase.Day);
    }

    private static readonly TimeOfDayPhase[] FromDay = [TimeOfDayPhase.Sunset, TimeOfDayPhase.Twilight, TimeOfDayPhase.Night];
    private static readonly TimeOfDayPhase[] FromSunset = [TimeOfDayPhase.Twilight, TimeOfDayPhase.Night];
    private static readonly TimeOfDayPhase[] FromTwilight = [TimeOfDayPhase.Night];
    
    private static TimeOfDayPhase[] GetPhasesToDay(TimeOfDayPhase current) => current switch
    {
        TimeOfDayPhase.Day => FromDay,
        TimeOfDayPhase.Sunset => FromSunset,
        TimeOfDayPhase.Twilight => FromTwilight,
        _ => []
    };

    private void CancelAndRenewCts()
    {
        _cts?.Cancel();
        _cts?.Dispose();
        _cts = new CancellationTokenSource();
    }
}
