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

    [Header("Sun Y Positions")]
    [SerializeField] private float _daySunY = 2.4f;
    [SerializeField] private float _sunsetSunY;
    [SerializeField] private float _twilightSunY;
    [SerializeField] private float _nightSunY;

    [Header("Moon Y Positions")]
    [SerializeField] private float _dayMoonY = -0.981f;
    [SerializeField] private float _sunsetMoonY;
    [SerializeField] private float _twilightMoonY;
    [SerializeField] private float _nightMoonY;

    [Header("Wrap")]
    [SerializeField] private float _wrapMargin = 500f;

    private float _wrapExitY;
    private float _wrapEntryY;
    private CancellationTokenSource _cts;

    protected override void Awake()
    {
        float[] allY = { _daySunY, _dayMoonY, _sunsetSunY, _sunsetMoonY, _twilightSunY, _twilightMoonY, _nightSunY, _nightMoonY };
        _wrapEntryY = Mathf.Min(allY);
        _wrapExitY = Mathf.Max(allY) + _wrapMargin;

        base.Awake();
    }

    protected override void ApplyImmediate(TimeOfDayPhase phase)
    {
        if (_sun != null)
            _sun.localPosition = new Vector3(_sun.localPosition.x, GetSunY(phase), _sun.localPosition.z);
        if (_moon != null)
            _moon.localPosition = new Vector3(_moon.localPosition.x, GetMoonY(phase), _moon.localPosition.z);
    }

    public void ResetToDayPosition()
    {
        if (_sun != null)
            _sun.localPosition = new Vector3(_sun.localPosition.x, _daySunY, _sun.localPosition.z);
        if (_moon != null)
            _moon.localPosition = new Vector3(_moon.localPosition.x, _dayMoonY, _moon.localPosition.z);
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

        float targetSunY = GetSunY(phase);
        float targetMoonY = GetMoonY(phase);

        float sunStartY = _sun != null ? _sun.localPosition.y : 0f;
        float moonStartY = _moon != null ? _moon.localPosition.y : 0f;
        float sunDelta = targetSunY - sunStartY;
        float moonDelta = targetMoonY - moonStartY;

        var sun = _sun;
        var moon = _moon;
        float sunX = sun != null ? sun.localPosition.x : 0f;
        float sunZ = sun != null ? sun.localPosition.z : 0f;
        float moonX = moon != null ? moon.localPosition.x : 0f;
        float moonZ = moon != null ? moon.localPosition.z : 0f;

        bool handoff = sunDelta * moonDelta < 0 && Mathf.Abs(sunDelta) > 0.001f && Mathf.Abs(moonDelta) > 0.001f;

        if (handoff)
        {
            float duration = TweenService.Settings.TransitionDuration;

            Transform wrapBody, directBody;
            float wrapStartY, wrapTargetY, wrapX, wrapZ;
            float directStartY, directTargetY, directX, directZ;

            if (sunDelta < 0)
            {
                wrapBody = sun; directBody = moon;
                wrapStartY = sunStartY; wrapTargetY = targetSunY; wrapX = sunX; wrapZ = sunZ;
                directStartY = moonStartY; directTargetY = targetMoonY; directX = moonX; directZ = moonZ;
            }
            else
            {
                wrapBody = moon; directBody = sun;
                wrapStartY = moonStartY; wrapTargetY = targetMoonY; wrapX = moonX; wrapZ = moonZ;
                directStartY = sunStartY; directTargetY = targetSunY; directX = sunX; directZ = sunZ;
            }

            float wrapDist1 = _wrapExitY - wrapStartY;
            float wrapDist2 = wrapTargetY - _wrapEntryY;
            float wrapTotal = wrapDist1 + wrapDist2;
            float breakpoint = wrapTotal > 0.001f ? Mathf.Clamp01(wrapDist1 / wrapTotal) : 0f;

            await TweenUtils.TweenAsync(duration, t =>
            {
                if (wrapBody != null)
                {
                    float wrapY;
                    if (breakpoint <= 0f)
                        wrapY = Mathf.Lerp(_wrapEntryY, wrapTargetY, t);
                    else if (breakpoint >= 1f)
                        wrapY = Mathf.Lerp(wrapStartY, _wrapExitY, t);
                    else if (t < breakpoint)
                        wrapY = Mathf.Lerp(wrapStartY, _wrapExitY, t / breakpoint);
                    else
                        wrapY = Mathf.Lerp(_wrapEntryY, wrapTargetY, (t - breakpoint) / (1f - breakpoint));

                    wrapBody.localPosition = new Vector3(wrapX, wrapY, wrapZ);
                }

                if (directBody != null)
                    directBody.localPosition = new Vector3(directX, Mathf.Lerp(directStartY, directTargetY, t), directZ);
            }, ct);

            if (wrapBody != null)
                wrapBody.localPosition = new Vector3(wrapX, wrapTargetY, wrapZ);
            if (directBody != null)
                directBody.localPosition = new Vector3(directX, directTargetY, directZ);
        }
        else
        {
            await TweenUtils.TweenAsync(TweenService.Settings.TransitionDuration, t =>
            {
                if (sun != null)
                    sun.localPosition = new Vector3(sunX, Mathf.Lerp(sunStartY, targetSunY, t), sunZ);
                if (moon != null)
                    moon.localPosition = new Vector3(moonX, Mathf.Lerp(moonStartY, targetMoonY, t), moonZ);
            }, ct);

            if (sun != null)
                sun.localPosition = new Vector3(sunX, targetSunY, sunZ);
            if (moon != null)
                moon.localPosition = new Vector3(moonX, targetMoonY, moonZ);
        }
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
