using System;
using System.Threading;
using Cysharp.Threading.Tasks;
using ShapeTheState.Utils;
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
    public event Action<float> OnCycleToDayProgress;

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

    public async UniTask CycleToDay(float totalDuration = 4f)
    {
        CancelAndRenewCts();
        var ct = _cts.Token;

        await TweenUtils.TweenAsync(totalDuration, t =>
        {
            OnCycleToDayProgress?.Invoke(t);
        }, ct, ease: false);

        SetPhase(TimeOfDayPhase.Day);
    }

    private void CancelAndRenewCts()
    {
        _cts?.Cancel();
        _cts?.Dispose();
        _cts = new CancellationTokenSource();
    }
}
