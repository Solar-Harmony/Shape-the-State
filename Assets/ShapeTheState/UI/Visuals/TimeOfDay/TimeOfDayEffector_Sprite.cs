using UnityEngine;

namespace ShapeTheState.UI.Visuals;

[AddComponentMenu("Time of Day Influence (Sprite Renderer)")]
public class TimeOfDayEffector_Sprite : TimeOfDayEffector
{
    [SerializeField] private SpriteRenderer _target;
    [SerializeField] private Gradient _colorGradient;

    protected override void OnTimeChanged(float normalizedTime)
    {
        if (_target == null || _colorGradient == null)
            return;

        _target.color = _colorGradient.Evaluate(normalizedTime);
    }
}
