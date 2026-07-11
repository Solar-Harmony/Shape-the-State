using System.Threading;
using Cysharp.Threading.Tasks;
using ShapeTheState.Gameplay.GameplayLoop;
using ShapeTheState.Utils;
using UnityEngine;

namespace ShapeTheState.UI.Visuals;

[AddComponentMenu("Time of Day Influence (Sprite Renderer)")]
public class TimeOfDayEffector_Sprite : TimeOfDayEffector
{
    [SerializeField] private SpriteRenderer _target;

    [Header("Day uses the SpriteRenderer's edit-mode color")]
    [Header("Phase Settings")]
    [SerializeField] private Color _sunsetColor = new(1f, 0.5f, 0.2f);
    [SerializeField] private Color _twilightColor = new(0.4f, 0.3f, 0.6f);
    [SerializeField] private Color _nightColor = new(0.1f, 0.1f, 0.3f);

    [SerializeField] private float _transitionDuration = 1.5f;

    private Color _dayColor;
    private CancellationTokenSource _cts;

    protected override void Awake()
    {
        if (_target != null)
            _dayColor = _target.color;
        base.Awake();
    }

    protected override void ApplyImmediate(TimeOfDayPhase phase)
    {
        if (_target == null)
            return;
        _target.color = GetPhaseTarget(phase);
    }

    protected override void OnPhaseChanged(TimeOfDayPhase phase)
    {
        if (_target == null)
            return;
        TweenToPhase(phase).Forget();
    }

    protected override void OnCycleToDayProgress(float progress)
    {
        if (_target == null)
            return;
        _cts?.Cancel();
        _target.color = GetCycleBlend(progress);
    }

    private async UniTaskVoid TweenToPhase(TimeOfDayPhase phase)
    {
        _cts?.Cancel();
        _cts?.Dispose();
        _cts = new CancellationTokenSource();
        var ct = _cts.Token;

        Color targetColor = GetPhaseTarget(phase);
        Color startColor = _target.color;

        await TweenUtils.TweenAsync(_transitionDuration, t =>
        {
            _target.color = Color.Lerp(startColor, targetColor, t);
        }, ct);

        _target.color = targetColor;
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
