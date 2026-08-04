using System.Threading;
using Cysharp.Threading.Tasks;
using ShapeTheState.Gameplay.GameplayLoop;
using ShapeTheState.UI.Visuals;
using ShapeTheState.Utils;
using UnityEngine;

namespace SolarHarmony.Godrays2D
{
    /// <summary>
    /// Drives <see cref="GodRaysRuntimeData.Intensity"/>, <see cref="GodRaysRuntimeData.RayColor"/>
    /// and <see cref="GodRaysRuntimeData.LightOrigin"/> from the <see cref="TimeOfDayService"/>, tweening
    /// between per-phase presets the same way the other time-of-day effectors do.
    ///
    /// The ray origin follows the active celestial body: the sun during Day/Sunset, the moon during
    /// Twilight/Night, so the rays emanate from the light source that is actually up.
    /// </summary>
    [AddComponentMenu("Time of Day Influence (God Rays)")]
    public class GodRaysTimeOfDayEffector : TimeOfDayEffector
    {
        [Header("Light Source")]
        [SerializeField] private Transform _sun;
        [SerializeField] private Transform _moon;

        [Header("Day")]
        [SerializeField] private float _dayIntensity = 0.25f;
        [SerializeField] private Color _dayColor = new(1f, 0.96f, 0.82f);

        [Header("Sunset")]
        [SerializeField] private float _sunsetIntensity = 0.18f;
        [SerializeField] private Color _sunsetColor = new(1f, 0.55f, 0.25f);

        [Header("Twilight")]
        [SerializeField] private float _twilightIntensity = 0.08f;
        [SerializeField] private Color _twilightColor = new(0.58f, 0.52f, 0.88f);

        [Header("Night")]
        [SerializeField] private float _nightIntensity = 0f;
        [SerializeField] private Color _nightColor = new(0.28f, 0.32f, 0.6f);

        private CancellationTokenSource _cts;
        private TimeOfDayPhase _currentPhase = TimeOfDayPhase.Day;

        protected override void Awake()
        {
            AutoFillCelestialReferences();
            base.Awake();
        }

        protected override void OnDestroy()
        {
            base.OnDestroy();
            _cts?.Cancel();
            _cts?.Dispose();
        }

        private void OnDisable()
        {
            GodRaysRuntimeData.HasLightOrigin = false;
        }

        private void LateUpdate()
        {
            Transform body = GetActiveBody(_currentPhase);
            if (body == null)
            {
                GodRaysRuntimeData.HasLightOrigin = false;
                return;
            }

            GodRaysRuntimeData.LightOrigin = body.position;
            GodRaysRuntimeData.HasLightOrigin = true;
        }

        private void AutoFillCelestialReferences()
        {
            if (_sun == null)
            {
                GameObject go = GameObject.Find("Sky/Sun");
                if (go != null) _sun = go.transform;
            }
            if (_moon == null)
            {
                GameObject go = GameObject.Find("Sky/Moon");
                if (go != null) _moon = go.transform;
            }
        }

        private Transform GetActiveBody(TimeOfDayPhase phase) => phase switch
        {
            TimeOfDayPhase.Day => _sun,
            TimeOfDayPhase.Sunset => _sun,
            TimeOfDayPhase.Twilight => _moon,
            TimeOfDayPhase.Night => _moon,
            _ => _sun
        };

        protected override void ApplyImmediate(TimeOfDayPhase phase)
        {
            _currentPhase = phase;
            GodRaysRuntimeData.Intensity = GetIntensity(phase);
            GodRaysRuntimeData.RayColor = GetColor(phase);
        }

        protected override void OnPhaseChanged(TimeOfDayPhase phase)
        {
            _currentPhase = phase;
            TweenToPhase(phase).Forget();
        }

        private async UniTaskVoid TweenToPhase(TimeOfDayPhase phase)
        {
            CancellationToken ct = TweenService.CancelAndRenew(ref _cts).Token;

            float startIntensity = GodRaysRuntimeData.Intensity;
            Color startColor = GodRaysRuntimeData.RayColor;
            float targetIntensity = GetIntensity(phase);
            Color targetColor = GetColor(phase);

            await TweenUtils.TweenAsync(TweenService.Settings.TransitionDuration, t =>
            {
                GodRaysRuntimeData.Intensity = Mathf.Lerp(startIntensity, targetIntensity, t);
                GodRaysRuntimeData.RayColor = Color.Lerp(startColor, targetColor, t);
            }, ct);

            GodRaysRuntimeData.Intensity = targetIntensity;
            GodRaysRuntimeData.RayColor = targetColor;
        }

        private float GetIntensity(TimeOfDayPhase phase) => phase switch
        {
            TimeOfDayPhase.Day => _dayIntensity,
            TimeOfDayPhase.Sunset => _sunsetIntensity,
            TimeOfDayPhase.Twilight => _twilightIntensity,
            TimeOfDayPhase.Night => _nightIntensity,
            _ => _dayIntensity
        };

        private Color GetColor(TimeOfDayPhase phase) => phase switch
        {
            TimeOfDayPhase.Day => _dayColor,
            TimeOfDayPhase.Sunset => _sunsetColor,
            TimeOfDayPhase.Twilight => _twilightColor,
            TimeOfDayPhase.Night => _nightColor,
            _ => _dayColor
        };
    }
}
