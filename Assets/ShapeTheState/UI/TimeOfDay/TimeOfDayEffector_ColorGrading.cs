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

    private async UniTaskVoid TweenToPhase(TimeOfDayPhase phase)
    {
        var ct = TweenService.CancelAndRenew(ref _cts).Token;

        Color targetColor = GetPhaseTarget(phase);
        Color startColor = _colorAdjustments.colorFilter.value;

        await TweenUtils.TweenAsync(TweenService.Settings.TransitionDuration, t =>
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
}
