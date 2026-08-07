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
    [SerializeField] private TimeOfDayAstralPreset _preset;

    private float _wrapExitY;
    private float _wrapEntryY;
    private CancellationTokenSource _cts;

    protected override void Awake()
    {
        float[] allY = {
            _preset != null ? _preset.DaySunY : 2.4f,
            _preset != null ? _preset.DayMoonY : -0.981f,
            _preset != null ? _preset.SunsetSunY : 0f,
            _preset != null ? _preset.SunsetMoonY : 0f,
            _preset != null ? _preset.TwilightSunY : 0f,
            _preset != null ? _preset.TwilightMoonY : 0f,
            _preset != null ? _preset.NightSunY : 0f,
            _preset != null ? _preset.NightMoonY : 0f
        };
        _wrapEntryY = Mathf.Min(allY);
        _wrapExitY = Mathf.Max(allY) + (_preset != null ? _preset.WrapMargin : 500f);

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
        if (_preset == null)
            return;

        if (_sun != null)
            _sun.localPosition = new Vector3(_sun.localPosition.x, _preset.DaySunY, _sun.localPosition.z);
        if (_moon != null)
            _moon.localPosition = new Vector3(_moon.localPosition.x, _preset.DayMoonY, _moon.localPosition.z);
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

    private float GetSunY(TimeOfDayPhase phase)
    {
        if (_preset == null)
            return 0f;

        return phase switch
        {
            TimeOfDayPhase.Day => _preset.DaySunY,
            TimeOfDayPhase.Sunset => _preset.SunsetSunY,
            TimeOfDayPhase.Twilight => _preset.TwilightSunY,
            TimeOfDayPhase.Night => _preset.NightSunY,
            _ => _preset.DaySunY
        };
    }

    private float GetMoonY(TimeOfDayPhase phase)
    {
        if (_preset == null)
            return 0f;

        return phase switch
        {
            TimeOfDayPhase.Day => _preset.DayMoonY,
            TimeOfDayPhase.Sunset => _preset.SunsetMoonY,
            TimeOfDayPhase.Twilight => _preset.TwilightMoonY,
            TimeOfDayPhase.Night => _preset.NightMoonY,
            _ => _preset.DayMoonY
        };
    }
}
