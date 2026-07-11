using System.Threading;
using Cysharp.Threading.Tasks;
using ShapeTheState.Gameplay.GameplayLoop;
using ShapeTheState.Utils;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace ShapeTheState.UI.Visuals;

[AddComponentMenu("Time of Day Influence (Color Grading)")]
public class TimeOfDayEffector_ColorGrading : TimeOfDayEffector
{
    [SerializeField] private Volume _volume;

    [Header("Day uses the Volume's edit-mode colorFilter")]
    [Header("Phase Settings")]
    [SerializeField] private Color _sunsetColor = new(1f, 0.5f, 0.2f);
    [SerializeField] private Color _twilightColor = new(0.4f, 0.3f, 0.6f);
    [SerializeField] private Color _nightColor = new(0.1f, 0.1f, 0.3f);

    [SerializeField] private float _transitionDuration = 1.5f;

    private Color _dayColor;
    private ColorAdjustments _colorAdjustments;
    private CancellationTokenSource _cts;

    protected override void Awake()
    {
        if (!_volume.profile.TryGet(out _colorAdjustments))
            _colorAdjustments = _volume.profile.Add<ColorAdjustments>(true);

        _dayColor = _colorAdjustments.colorFilter.value;
        base.Awake();
    }

    protected override void ApplyImmediate(TimeOfDayPhase phase)
    {
        _colorAdjustments.colorFilter.value = GetPhaseTarget(phase);
    }

    protected override void OnPhaseChanged(TimeOfDayPhase phase)
    {
        TweenToPhase(phase).Forget();
    }

    protected override void OnCycleToDayProgress(float progress)
    {
        _cts?.Cancel();
        _colorAdjustments.colorFilter.value = GetCycleBlend(progress);
    }

    private async UniTaskVoid TweenToPhase(TimeOfDayPhase phase)
    {
        _cts?.Cancel();
        _cts?.Dispose();
        _cts = new CancellationTokenSource();
        var ct = _cts.Token;

        Color targetColor = GetPhaseTarget(phase);
        Color startColor = _colorAdjustments.colorFilter.value;

        await TweenUtils.TweenAsync(_transitionDuration, t =>
        {
            _colorAdjustments.colorFilter.value = Color.Lerp(startColor, targetColor, t);
        }, ct);

        _colorAdjustments.colorFilter.value = targetColor;
    }

    private Color GetPhaseTarget(TimeOfDayPhase phase) => phase switch
    {
        TimeOfDayPhase.Day => _dayColor,
        TimeOfDayPhase.Sunset => _sunsetColor,
        TimeOfDayPhase.Twilight => _twilightColor,
        TimeOfDayPhase.Night => _nightColor,
        _ => _dayColor
    };

    private Color GetCycleBlend(float progress)
    {
        if (progress < TwilightToNightEnd)
        {
            float t = Mathf.SmoothStep(0f, 1f, progress / TwilightToNightEnd);
            return Color.Lerp(_twilightColor, _nightColor, t);
        }
        if (progress < NightHoldEnd)
            return _nightColor;
        if (progress < NightToSunriseEnd)
        {
            float t = Mathf.SmoothStep(0f, 1f, (progress - NightHoldEnd) / (NightToSunriseEnd - NightHoldEnd));
            return Color.Lerp(_nightColor, _sunsetColor, t);
        }
        float t2 = Mathf.SmoothStep(0f, 1f, (progress - NightToSunriseEnd) / (1f - NightToSunriseEnd));
        return Color.Lerp(_sunsetColor, _dayColor, t2);
    }
}
