using System.Collections.Generic;
using ShapeTheState.Gameplay.GameplayLoop;
using UnityEngine;
using UnityEngine.U2D;
using Zenject;

namespace ShapeTheState.UI.Visuals;

public class VisualTimeOfDayController : MonoBehaviour
{
    [SerializeField] private Light2DBase _throneRoomAmbientLight;
    [SerializeField] private List<Light2DBase> _throneRoomLights;
    [SerializeField] private Light2DBase _exteriorAmbientLight;
    [SerializeField] private AnimationCurve _intensityCurve;
    [SerializeField] private Gradient _colorCurve;
    
    [Inject] private DayNightCycleController _dayNightCycle;
     
    public void Awake()
    {
        _dayNightCycle.OnTimePassed += HandleTimePassed; 
    }

    private void HandleTimePassed(int hour)
    {
        float intensity = _intensityCurve.Evaluate(_dayNightCycle.CurrentTime01);
        Color color = _colorCurve.Evaluate(_dayNightCycle.CurrentTime01);
        
    }
}