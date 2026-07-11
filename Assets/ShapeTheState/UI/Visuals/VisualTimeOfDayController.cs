using System.Collections.Generic;
using System.Threading;
using Cysharp.Threading.Tasks;
using ShapeTheState.Gameplay.GameplayLoop;
using ShapeTheState.Utils;
using UnityEngine;
using UnityEngine.Rendering.Universal;
using UnityEngine.U2D;
using Zenject;

namespace ShapeTheState.UI.Visuals;

public class VisualTimeOfDayController : MonoBehaviour
{
    [SerializeField] private Light2D _exteriorAmbientLight;
    [SerializeField] private Light2D _throneRoomWindowLight;
    [SerializeField] private float _throneRoomWindowLightBaseIntensity = 0.5f;
    [SerializeField] private List<Light2D> _throneRoomAltWindowLights;
    [SerializeField] private AnimationCurve _intensityCurve;
    [SerializeField] private Gradient _colorCurve;
    [SerializeField] private float _transitionDuration = 0.5f;

    [Inject] private DayNightCycleController _dayNightCycle;

    private float _currentIntensity;
    private Color _currentColor;
    private CancellationTokenSource _tweenCts;

    public void Awake()
    {
        InitializeCurves();
        SampleCurrentValues();
        _dayNightCycle.OnTimePassed += HandleTimePassed;
    }

    private void OnDestroy()
    {
        _tweenCts?.Cancel();
        _tweenCts?.Dispose();
    }

    private void InitializeCurves()
    {
        _intensityCurve = new AnimationCurve(
            new Keyframe(0.0f, 0.0f, 0f, 0f),
            new Keyframe(0.25f, 0.0f, 0f, 3f),
            new Keyframe(0.333f, 0.5f, 3f, 1.5f),
            new Keyframe(0.5f, 1.0f, 1.5f, 0f),
            new Keyframe(0.667f, 1.0f, 0f, -0.4f),
            new Keyframe(0.75f, 0.8f, -0.4f, -3.6f),
            new Keyframe(0.833f, 0.2f, -3.6f, -0.6f),
            new Keyframe(0.917f, 0.05f, -0.6f, 0f),
            new Keyframe(1.0f, 0.0f, 0f, 0f)
        );
        _intensityCurve.preWrapMode = WrapMode.Clamp;
        _intensityCurve.postWrapMode = WrapMode.Clamp;

        _colorCurve = new Gradient();
        _colorCurve.SetKeys(
            new GradientColorKey[]
            {
                new GradientColorKey(new Color(0.05f, 0.08f, 0.18f), 0.0f),
                new GradientColorKey(new Color(0.05f, 0.08f, 0.18f), 0.25f),
                new GradientColorKey(new Color(0.95f, 0.85f, 0.75f), 0.333f),
                new GradientColorKey(new Color(1.0f, 1.0f, 1.0f), 0.5f),
                new GradientColorKey(new Color(1.0f, 0.95f, 0.85f), 0.667f),
                new GradientColorKey(new Color(1.0f, 0.65f, 0.4f), 0.833f),
                new GradientColorKey(new Color(0.08f, 0.05f, 0.15f), 0.917f),
            },
            new GradientAlphaKey[]
            {
                new GradientAlphaKey(1.0f, 0.0f),
                new GradientAlphaKey(1.0f, 1.0f)
            }
        );
    }

    private void SampleCurrentValues()
    {
        float time01 = _dayNightCycle.CurrentTime01;
        _currentIntensity = _intensityCurve.Evaluate(time01);
        _currentColor = _colorCurve.Evaluate(time01);
        _exteriorAmbientLight.intensity = _currentIntensity;
        _exteriorAmbientLight.color = _currentColor;
        _throneRoomWindowLight.intensity = _throneRoomWindowLightBaseIntensity + _currentIntensity;
        _throneRoomWindowLight.color = _currentColor;
        foreach (var lite in _throneRoomAltWindowLights)
        {
            lite.color = _currentColor;
        } 
    }

    private void HandleTimePassed(int hour)
    {
        _tweenCts?.Cancel();
        _tweenCts?.Dispose();
        _tweenCts = new CancellationTokenSource();

        float targetIntensity = _intensityCurve.Evaluate(_dayNightCycle.CurrentTime01);
        Color targetColor = _colorCurve.Evaluate(_dayNightCycle.CurrentTime01);

        TweenToValues(targetIntensity, targetColor, _tweenCts.Token).Forget();
    }

    private async UniTask TweenToValues(float targetIntensity, Color targetColor, CancellationToken ct)
    {
        float startIntensity = _currentIntensity;
        Color startColor = _currentColor;

        await TweenUtils.TweenAsync(_transitionDuration, t =>
        {
            _exteriorAmbientLight.intensity = Mathf.Lerp(startIntensity, targetIntensity, t);
            _exteriorAmbientLight.color = Color.Lerp(startColor, targetColor, t);
            _throneRoomWindowLight.color = Color.Lerp(startColor, targetColor, t);
            _throneRoomWindowLight.intensity = Mathf.Lerp(_throneRoomWindowLightBaseIntensity + _currentIntensity, _throneRoomWindowLightBaseIntensity + targetIntensity, t);

            foreach (var lite in _throneRoomAltWindowLights)
            {
                lite.color = Color.Lerp(startColor, targetColor, t);
            }
        }, ct);

        _currentIntensity = targetIntensity;
        _currentColor = targetColor;
    }
}
