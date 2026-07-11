using ShapeTheState.Gameplay.GameplayLoop;
using UnityEngine;
using Zenject;

namespace ShapeTheState.UI.Visuals;

public abstract class TimeOfDayEffector : MonoBehaviour
{
    protected const float TwilightToNightEnd = 0.18f;
    protected const float NightHoldEnd = 0.55f;
    protected const float NightToSunriseEnd = 0.78f;

    [Inject] private TimeOfDayService _timeOfDay;

    protected virtual void Awake()
    {
        _timeOfDay.OnPhaseChanged += OnPhaseChanged;
        _timeOfDay.OnCycleToDayProgress += OnCycleToDayProgress;
        ApplyImmediate(_timeOfDay.CurrentPhase);
    }

    protected virtual void OnDestroy()
    {
        _timeOfDay.OnPhaseChanged -= OnPhaseChanged;
        _timeOfDay.OnCycleToDayProgress -= OnCycleToDayProgress;
    }

    protected virtual void ApplyImmediate(TimeOfDayPhase phase) { }
    protected abstract void OnPhaseChanged(TimeOfDayPhase phase);
    protected abstract void OnCycleToDayProgress(float progress);
}
