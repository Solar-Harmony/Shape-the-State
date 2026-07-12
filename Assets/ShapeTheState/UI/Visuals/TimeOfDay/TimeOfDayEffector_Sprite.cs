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

    private async UniTaskVoid TweenToPhase(TimeOfDayPhase phase)
    {
        var ct = TweenService.CancelAndRenew(ref _cts).Token;

        Color targetColor = GetPhaseTarget(phase);
        Color startColor = _target.color;

        await TweenUtils.TweenAsync(TweenService.Settings.TransitionDuration, t =>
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
}
