using System.Threading;
using Cysharp.Threading.Tasks;
using ShapeTheState.Gameplay.GameplayLoop;
using ShapeTheState.Utils;
using UnityEngine;

namespace ShapeTheState.UI.Visuals;

[AddComponentMenu("Time of Day Influence (Astral)")]
public class TimeOfDayEffector_Astral : TimeOfDayEffector
{
    [SerializeField] private Transform _sun;
    [SerializeField] private Transform _moon;

    [Header("Day uses the edit-mode local positions")]
    [Header("Sun Y Positions")]
    [SerializeField] private float _sunsetSunY;
    [SerializeField] private float _twilightSunY;
    [SerializeField] private float _nightSunY;

    [Header("Moon Y Positions")]
    [SerializeField] private float _sunsetMoonY;
    [SerializeField] private float _twilightMoonY;
    [SerializeField] private float _nightMoonY;

    private float _daySunY;
    private float _dayMoonY;
    private CancellationTokenSource _cts;

    protected override void Awake()
    {
        if (_sun != null)
            _daySunY = _sun.localPosition.y;
        if (_moon != null)
            _dayMoonY = _moon.localPosition.y;
        base.Awake();
    }

    protected override void ApplyImmediate(TimeOfDayPhase phase)
    {
        if (_sun != null)
            _sun.localPosition = new Vector3(_sun.localPosition.x, GetSunY(phase), _sun.localPosition.z);
        if (_moon != null)
            _moon.localPosition = new Vector3(_moon.localPosition.x, GetMoonY(phase), _moon.localPosition.z);
    }

    protected override void OnPhaseChanged(TimeOfDayPhase phase)
    {
        if (_sun == null && _moon == null)
            return;
        TweenToPhase(phase).Forget();
    }

    private async UniTaskVoid TweenToPhase(TimeOfDayPhase phase)
    {
        var ct = TweenService.CancelAndRenew(ref _cts).Token;

        Vector3 startSunPos = _sun != null ? _sun.localPosition : Vector3.zero;
        Vector3 startMoonPos = _moon != null ? _moon.localPosition : Vector3.zero;
        float targetSunY = GetSunY(phase);
        float targetMoonY = GetMoonY(phase);

        await TweenUtils.TweenAsync(TweenService.Settings.TransitionDuration, t =>
        {
            if (_sun != null)
                _sun.localPosition = new Vector3(startSunPos.x, Mathf.Lerp(startSunPos.y, targetSunY, t), startSunPos.z);
            if (_moon != null)
                _moon.localPosition = new Vector3(startMoonPos.x, Mathf.Lerp(startMoonPos.y, targetMoonY, t), startMoonPos.z);
        }, ct);

        if (_sun != null)
            _sun.localPosition = new Vector3(startSunPos.x, targetSunY, startSunPos.z);
        if (_moon != null)
            _moon.localPosition = new Vector3(startMoonPos.x, targetMoonY, startMoonPos.z);
    }

    private float GetSunY(TimeOfDayPhase phase) => phase switch
    {
        TimeOfDayPhase.Day => _daySunY,
        TimeOfDayPhase.Sunset => _sunsetSunY,
        TimeOfDayPhase.Twilight => _twilightSunY,
        TimeOfDayPhase.Night => _nightSunY,
        _ => _daySunY
    };

    private float GetMoonY(TimeOfDayPhase phase) => phase switch
    {
        TimeOfDayPhase.Day => _dayMoonY,
        TimeOfDayPhase.Sunset => _sunsetMoonY,
        TimeOfDayPhase.Twilight => _twilightMoonY,
        TimeOfDayPhase.Night => _nightMoonY,
        _ => _dayMoonY
    };
}
