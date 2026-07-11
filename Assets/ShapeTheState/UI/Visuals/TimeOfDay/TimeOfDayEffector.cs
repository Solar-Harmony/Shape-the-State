using ShapeTheState.Gameplay.GameplayLoop;
using UnityEngine;
using Zenject;

namespace ShapeTheState.UI.Visuals;

public abstract class TimeOfDayEffector : MonoBehaviour
{
    [Inject] private TimeOfDayService _timeOfDay;

    protected virtual void Awake()
    {
        _timeOfDay.OnTimeChanged += OnTimeChanged;
        OnTimeChanged(_timeOfDay.NormalizedTime);
    }

    protected virtual void OnDestroy()
    {
        _timeOfDay.OnTimeChanged -= OnTimeChanged;
    }

    protected abstract void OnTimeChanged(float normalizedTime);
}
