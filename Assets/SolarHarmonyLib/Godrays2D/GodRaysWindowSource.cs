using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Splines;

namespace SolarHarmony.Godrays2D
{
    /// <summary>
    /// Scene-side provider for the god rays system. Samples the throne room window hole spline
    /// (the same "Portal Culling Spline" used by the crowd system) into a world-space polygon every
    /// frame and pushes it to <see cref="GodRaysRuntimeData"/>, together with the sprites and the
    /// cloud particle system that must occlude the rays.
    ///
    /// The window hole is expressed in world space on purpose: the render pass reconstructs world XY
    /// from the fullscreen UV in the shader, which is immune to platform Y-flip differences.
    ///
    /// References are auto-discovered in <c>Awake</c> when the serialized fields are empty, so the
    /// component works even when dropped into a scene that follows the kingdom naming conventions.
    /// </summary>
    public class GodRaysWindowSource : MonoBehaviour
    {
        [SerializeField] private SplineContainer _windowSpline;
        [SerializeField] private SpriteRenderer[] _occluders;

        [Header("Cloud Occluders")]
        [Tooltip("Particle systems whose sprites block the rays (the drifting clouds), so the light "
                 + "splits into sunbeams. Auto-fills to the Kingdom 'Clouds' particle system.")]
        [SerializeField] private ParticleSystem[] _cloudOccluders;
        [Tooltip("How strongly the clouds block the rays (1 = fully blocked, 0 = no occlusion).")]
        [Range(0f, 1f)] private float _cloudOccluderIntensity = 0.75f;

        [Header("Mask")]
        [SerializeField, Range(0f, 0.1f)] private float _edgeSoftness = 0.02f;
        [SerializeField, Min(8)] private int _sampleCount = 32;

        private void Awake()
        {
            AutoFillReferences();
        }

        private void OnEnable()
        {
            UpdateRuntimeData();
        }

        private void LateUpdate()
        {
            UpdateRuntimeData();
        }

        private void OnDisable()
        {
            GodRaysRuntimeData.Clear();
        }

        private void AutoFillReferences()
        {
            if (_windowSpline == null)
                _windowSpline = FindObjectOfType<SplineContainer>();

            if (_occluders == null || _occluders.Length == 0)
            {
                _occluders = new[]
                {
                    FindSpriteRenderer("Player Throne"),
                    FindSpriteRenderer("Speaker")
                };
            }

            if (_cloudOccluders == null || _cloudOccluders.Length == 0)
            {
                GameObject go = GameObject.Find("Clouds");
                if (go != null)
                {
                    ParticleSystem cloudSystem = go.GetComponentInChildren<ParticleSystem>(true);
                    if (cloudSystem != null)
                        _cloudOccluders = new[] { cloudSystem };
                }
            }
        }

        private static SpriteRenderer FindSpriteRenderer(string name)
        {
            GameObject go = GameObject.Find(name);
            return go != null ? go.GetComponentInChildren<SpriteRenderer>(true) : null;
        }

        private void UpdateRuntimeData()
        {
            if (!isActiveAndEnabled)
            {
                GodRaysRuntimeData.Clear();
                return;
            }

            if (_windowSpline == null || _windowSpline.Spline == null)
            {
                GodRaysRuntimeData.Clear();
                return;
            }

            int count = Mathf.Min(_sampleCount, GodRaysRuntimeData.MaxPoints);
            Vector2 sum = Vector2.zero;
            for (int i = 0; i < count; i++)
            {
                float t = i / (float)count;
                Vector3 world = _windowSpline.EvaluatePosition(t);
                GodRaysRuntimeData.WindowPolygon[i] = new Vector2(world.x, world.y);
                sum += GodRaysRuntimeData.WindowPolygon[i];
            }

            GodRaysRuntimeData.WindowPointCount = count;
            GodRaysRuntimeData.WindowCentroid = sum / count;
            GodRaysRuntimeData.EdgeSoftness = _edgeSoftness;
            GodRaysRuntimeData.Occluders = BuildOccluders();
            GodRaysRuntimeData.Enabled = true;
        }

        private GodRaysRuntimeData.Occluder[] BuildOccluders()
        {
            var occluders = new List<GodRaysRuntimeData.Occluder>();

            if (_occluders != null)
            {
                foreach (SpriteRenderer occluder in _occluders)
                {
                    if (occluder != null)
                        occluders.Add(new GodRaysRuntimeData.Occluder(occluder, 1f));
                }
            }

            // The drifting clouds cut the rays into sunbeams. The same clouds are the last opaque
            // layer before the sky, so their soft sprite alpha translates directly into the mask.
            if (_cloudOccluders != null)
            {
                foreach (ParticleSystem cloudSystem in _cloudOccluders)
                {
                    if (cloudSystem != null)
                        occluders.Add(new GodRaysRuntimeData.Occluder(cloudSystem, _cloudOccluderIntensity));
                }
            }

            return occluders.ToArray();
        }
    }
}
