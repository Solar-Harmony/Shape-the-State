using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace ShapeTheState.UI.Visuals;

[AddComponentMenu("Time of Day Influence (Color Grading)")]
public class TimeOfDayEffector_ColorGrading : TimeOfDayEffector
{
    [SerializeField] private Volume _volume;
    [SerializeField] private Gradient _gradient;

    private ColorAdjustments _colorAdjustments;

    protected override void Awake()
    {
        if (!_volume.profile.TryGet(out _colorAdjustments))
            _colorAdjustments = _volume.profile.Add<ColorAdjustments>(true);

        base.Awake();
    }

    protected override void OnTimeChanged(float normalizedTime)
    {
        _colorAdjustments.colorFilter.value = _gradient.Evaluate(normalizedTime);
    }
}
