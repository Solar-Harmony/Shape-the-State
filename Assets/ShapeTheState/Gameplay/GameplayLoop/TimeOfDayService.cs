using System;
using System.Threading;
using Cysharp.Threading.Tasks;
using ShapeTheState.Utils;
using UnityEngine;
using Zenject;

namespace ShapeTheState.Gameplay.GameplayLoop;

public class TimeOfDayService : IInitializable
{
    public const int StartHour = 8;
    public const int MaxHour = 23;

    public int DisplayHour { get; private set; } = StartHour;
    public float NormalizedTime { get; private set; } = StartHour / 24f;
    public bool IsRollingOver { get; private set; }

    public event Action<float> OnTimeChanged;
    public event Action OnRolloverStart;
    public event Action OnRolloverComplete;

    private CancellationTokenSource _cts;

    public void Initialize()
    {
        OnTimeChanged?.Invoke(NormalizedTime);
    }

    public async UniTask AdvanceHour(int numHours = 1)
    {
        if (DisplayHour >= MaxHour)
            return;

        DisplayHour = Math.Min(DisplayHour + numHours, MaxHour);
        float startT = NormalizedTime;
        float endT = DisplayHour / 24f;

        CancelAndRenewCts();

        await TweenUtils.TweenAsync(0.5f, t =>
        {
            NormalizedTime = Mathf.Lerp(startT, endT, t);
            OnTimeChanged?.Invoke(NormalizedTime);
        }, _cts.Token);

        NormalizedTime = endT;
        OnTimeChanged?.Invoke(NormalizedTime);
    }

    public const int DuskHour = 22;

    public async UniTask TransitionToDusk()
    {
        if (DisplayHour >= DuskHour)
            return;

        float startT = NormalizedTime;
        float endT = DuskHour / 24f;

        CancelAndRenewCts();

        await TweenUtils.TweenAsync(2.0f, t =>
        {
            NormalizedTime = Mathf.Lerp(startT, endT, t);
            OnTimeChanged?.Invoke(NormalizedTime);
        }, _cts.Token);

        DisplayHour = DuskHour;
        NormalizedTime = endT;
        OnTimeChanged?.Invoke(NormalizedTime);
    }

    public async UniTask RolloverToMorning()
    {
        IsRollingOver = true;
        OnRolloverStart?.Invoke();

        float startT = NormalizedTime;
        float endT = StartHour / 24f;

        CancelAndRenewCts();

        await TweenUtils.TweenAsync(1.0f, t =>
        {
            NormalizedTime = Mathf.Lerp(startT, 1f, t);
            OnTimeChanged?.Invoke(NormalizedTime);
        }, _cts.Token);

        await UniTask.Delay(300, cancellationToken: _cts.Token);

        await TweenUtils.TweenAsync(1.2f, t =>
        {
            NormalizedTime = Mathf.Lerp(0f, endT, t);
            OnTimeChanged?.Invoke(NormalizedTime);
        }, _cts.Token);

        DisplayHour = StartHour;
        NormalizedTime = endT;
        IsRollingOver = false;
        OnTimeChanged?.Invoke(NormalizedTime);
        OnRolloverComplete?.Invoke();
    }

    private void CancelAndRenewCts()
    {
        _cts?.Cancel();
        _cts?.Dispose();
        _cts = new CancellationTokenSource();
    }
}
