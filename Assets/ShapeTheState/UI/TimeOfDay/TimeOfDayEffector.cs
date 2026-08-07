using ShapeTheState.Gameplay.GameplayLoop;
using UnityEngine;
using Zenject;

namespace ShapeTheState.UI.Visuals;

public abstract class TimeOfDayEffector : MonoBehaviour
{
    [Inject] private TimeOfDayService _timeOfDay;
    [Inject] protected TimeOfDayTweenService TweenService;

    protected virtual void Awake()
    {
        _timeOfDay.OnPhaseChanged += OnPhaseChanged;
        ApplyImmediate(_timeOfDay.CurrentPhase);
    }

    protected virtual void OnDestroy()
    {
        _timeOfDay.OnPhaseChanged -= OnPhaseChanged;
    }

    protected virtual void ApplyImmediate(TimeOfDayPhase phase) { }
    protected abstract void OnPhaseChanged(TimeOfDayPhase phase);
}
