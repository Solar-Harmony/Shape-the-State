using System;
using UnityEngine;

namespace SolarHarmony.Godrays2D
{
    /// <summary>
    /// Frame-scoped runtime state shared between the scene-side providers
    /// (<see cref="GodRaysWindowSource"/>, <see cref="GodRaysTimeOfDayEffector"/>)
    /// and the renderer side (<see cref="GodRaysRendererFeature"/>, <see cref="GodRaysPass"/>).
    ///
    /// Everything here is written on the main thread (LateUpdate / Awake) and read on the main
    /// thread during <c>RecordRenderGraph</c>, so no locking is required.
    /// </summary>
    public static class GodRaysRuntimeData
    {
        /// <summary>A sprite that blocks the rays, with a configurable strength.</summary>
        public struct Occluder
        {
            public SpriteRenderer Renderer;
            /// <summary>A particle system that blocks the rays (clouds), with a configurable strength.</summary>
            public ParticleSystem ParticleSystem;
            /// <summary>1 = fully blocks the light, 0 = fully transparent. "Leak" = 1 - Intensity.</summary>
            public float Intensity;

            public Occluder(SpriteRenderer renderer, float intensity)
            {
                Renderer = renderer;
                ParticleSystem = null;
                Intensity = intensity;
            }

            public Occluder(ParticleSystem particleSystem, float intensity)
            {
                Renderer = null;
                ParticleSystem = particleSystem;
                Intensity = intensity;
            }
        }

        public const int MaxPoints = 64;

        /// <summary>Whether a window source is present and the effect should render this frame.</summary>
        public static bool Enabled;

        /// <summary>Window hole polygon in world XY space (orthographic camera, any depth plane).</summary>
        public static readonly Vector2[] WindowPolygon = new Vector2[MaxPoints];

        /// <summary>Number of valid points in <see cref="WindowPolygon"/>.</summary>
        public static int WindowPointCount;

        /// <summary>World XY centroid of the window hole. Fallback ray origin when no celestial body is wired.</summary>
        public static Vector2 WindowCentroid;

        /// <summary>World XY position the rays emanate from (sun / moon), following its movement.</summary>
        public static Vector2 LightOrigin;

        /// <summary>Whether <see cref="LightOrigin"/> is driven by a celestial body this frame.</summary>
        public static bool HasLightOrigin;

        /// <summary>Soft edge of the polygon mask, in fraction of the screen (0..1).</summary>
        public static float EdgeSoftness = 0.02f;

        /// <summary>Sprites and particle systems that dynamically occlude the rays (throne, speaker, clouds).</summary>
        public static Occluder[] Occluders = Array.Empty<Occluder>();

        /// <summary>Time-of-day driven intensity multiplier.</summary>
        public static float Intensity = 1f;

        /// <summary>Time-of-day driven ray tint.</summary>
        public static Color RayColor = Color.white;

        public static void Clear()
        {
            Enabled = false;
            WindowPointCount = 0;
            Occluders = Array.Empty<Occluder>();
        }
    }
}
