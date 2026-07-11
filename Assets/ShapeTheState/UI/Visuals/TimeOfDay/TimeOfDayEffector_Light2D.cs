using System.Threading;
using Cysharp.Threading.Tasks;
using ShapeTheState.Gameplay.GameplayLoop;
using ShapeTheState.Utils;
using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace ShapeTheState.UI.Visuals;

[AddComponentMenu("Time of Day Influence (Light 2D)")]
public class TimeOfDayEffector_Light2D : TimeOfDayEffector
{
    [SerializeField] private Light2D _target;

    [Header("Day uses the Light2D's edit-mode color & intensity")]
    [Header("Phase Settings")]
    [SerializeField] private Color _sunsetColor = new(1f, 0.5f, 0.2f);
    [SerializeField] private float _sunsetIntensity = 0.7f;
    [SerializeField] private Color _twilightColor = new(0.4f, 0.3f, 0.6f);
    [SerializeField] private float _twilightIntensity = 0.5f;
    [SerializeField] private Color _nightColor = new(0.1f, 0.1f, 0.3f);
    [SerializeField] private float _nightIntensity = 0.2f;

    [SerializeField] private float _transitionDuration = 1.5f;

    private Color _dayColor;
    private float _dayIntensity;
    private CancellationTokenSource _cts;

    protected override void Awake()
    {
        _dayColor = _target is { } t ? t.color : Color.white;
        _dayIntensity = _target ? _target.intensity : 1f;
        base.Awake();
    }

    protected override void ApplyImmediate(TimeOfDayPhase phase)
    {
        var (color, intensity) = GetPhaseTarget(phase);
        _target.color = color;
        _target.intensity = intensity;
    }

    protected override void OnPhaseChanged(TimeOfDayPhase phase)
    {
        TweenToPhase(phase).Forget();
    }

    protected override void OnCycleToDayProgress(float progress)
    {
        _cts?.Cancel();
        var (color, intensity) = GetCycleBlend(progress);
        _target.color = color;
        _target.intensity = intensity;
    }

    private async UniTaskVoid TweenToPhase(TimeOfDayPhase phase)
    {
        _cts?.Cancel();
        _cts?.Dispose();
        _cts = new CancellationTokenSource();
        var ct = _cts.Token;

        var (targetColor, targetIntensity) = GetPhaseTarget(phase);
        float startIntensity = _target.intensity;
        Color startColor = _target.color;

        await TweenUtils.TweenAsync(_transitionDuration, t =>
        {
            _target.intensity = Mathf.Lerp(startIntensity, targetIntensity, t);
            _target.color = Color.Lerp(startColor, targetColor, t);
        }, ct);

        _target.intensity = targetIntensity;
        _target.color = targetColor;
    }

    private (Color color, float intensity) GetPhaseTarget(TimeOfDayPhase phase) => phase switch
    {
        TimeOfDayPhase.Day => (_dayColor, _dayIntensity),
        TimeOfDayPhase.Sunset => (_sunsetColor, _sunsetIntensity),
        TimeOfDayPhase.Twilight => (_twilightColor, _twilightIntensity),
        TimeOfDayPhase.Night => (_nightColor, _nightIntensity),
        _ => (_dayColor, _dayIntensity)
    };

    private (Color color, float intensity) GetCycleBlend(float progress)
    {
        if (progress < TwilightToNightEnd)
        {
            float t = Mathf.SmoothStep(0f, 1f, progress / TwilightToNightEnd);
            return (Color.Lerp(_twilightColor, _nightColor, t),
                    Mathf.Lerp(_twilightIntensity, _nightIntensity, t));
        }
        if (progress < NightHoldEnd)
            return (_nightColor, _nightIntensity);
        if (progress < NightToSunriseEnd)
        {
            float t = Mathf.SmoothStep(0f, 1f, (progress - NightHoldEnd) / (NightToSunriseEnd - NightHoldEnd));
            return (Color.Lerp(_nightColor, _sunsetColor, t),
                    Mathf.Lerp(_nightIntensity, _sunsetIntensity, t));
        }
        float t2 = Mathf.SmoothStep(0f, 1f, (progress - NightToSunriseEnd) / (1f - NightToSunriseEnd));
        return (Color.Lerp(_sunsetColor, _dayColor, t2),
                Mathf.Lerp(_sunsetIntensity, _dayIntensity, t2));
    }
}
