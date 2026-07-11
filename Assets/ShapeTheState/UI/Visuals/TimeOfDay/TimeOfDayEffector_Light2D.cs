using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace ShapeTheState.UI.Visuals;

[AddComponentMenu("Time of Day Influence (Light 2D)")]
public class TimeOfDayEffector_Light2D : TimeOfDayEffector
{
    [SerializeField] private Light2D _target;
    [SerializeField] private AnimationCurve _intensityCurve = AnimationCurve.Linear(0, 0, 1, 1);
    [SerializeField] private Gradient _colorGradient;

    protected override void OnTimeChanged(float normalizedTime)
    {
        _target.intensity = _intensityCurve.Evaluate(normalizedTime);
        _target.color = _colorGradient.Evaluate(normalizedTime);
    }
}
