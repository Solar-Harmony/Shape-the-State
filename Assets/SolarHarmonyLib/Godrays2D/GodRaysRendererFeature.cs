using System;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace SolarHarmony.Godrays2D
{
    /// <summary>
    /// Screen-space god rays renderer feature. Add it to the active renderer data (Renderer2D) and
    /// assign the four shaders. The effect only renders while a <see cref="GodRaysWindowSource"/> is
    /// active in the scene.
    /// </summary>
    [DisallowMultipleRendererFeature]
    public class GodRaysRendererFeature : ScriptableRendererFeature
    {
        /// <summary>Where the rays converge, controlling their direction.</summary>
        public enum RayOriginMode
        {
            /// <summary>Rays radiate from the window hole centroid.</summary>
            WindowCentroid,

            /// <summary>Rays converge at the raw sun/moon world position (may point off-window).</summary>
            SunMoon,

            /// <summary>Rays converge at the sun/moon projected into the window's screen bounds, so light
            /// always streams down through the aperture.</summary>
            SunMoonClamped
        }

        [Serializable]
        public class Settings
        {
            [Header("Shaders")]
            public Shader LightMaskShader;
            public Shader RadialBlurShader;
            public Shader CompositeShader;
            public Shader OccluderShader;
            [Tooltip("Particle-compatible variant of the occluder shader, used to draw particle systems "
                     + "(e.g. clouds) into the occlusion mask so they cast sunbeam shadows.")]
            public Shader ParticleOccluderShader;

            [Header("Ray Origin")]
            [Tooltip("Where the rays converge. SunMoonClamped follows the celestial body but keeps the "
                     + "convergence point inside the window so the light always streams down through it.")]
            public RayOriginMode RayOrigin = RayOriginMode.SunMoonClamped;

            [Header("Radial Blur")]
            [Tooltip("Number of steps marched along each ray. Higher = smoother, more expensive.")]
            [Range(4, 96)] public int SampleCount = 32;
            [Tooltip("Higher values fade rays faster away from the light source, giving crisper beams.")]
            [Range(1f, 8f)] public float Density = 4f;
            [Tooltip("0 disables the per-sample jitter (can band), 1 fully smooths the steps.")]
            [Range(0f, 1f)] public float JitterStrength = 1f;
            [Tooltip("How much the rays brighten around the sun/moon (gaussian halo, 0 = none).")]
            [Range(0f, 5f)] public float LightHaloIntensity = 2f;
            [Tooltip("Gaussian sigma of the halo in world units; larger = wider glow around the celestial body.")]
            [Range(0.5f, 30f)] public float LightHaloRadius = 5f;

            [Header("Occlusion")]
            [Tooltip("Sprite alpha below this is discarded from the occlusion mask (edge cutoff).")]
            [Range(0f, 1f)] public float OccluderAlphaThreshold = 0.0039f;

            [Header("Composite")]
            [Tooltip("Global intensity multiplier on top of the time-of-day intensity.")]
            [Range(0f, 4f)] public float Intensity = 1f;
            [Tooltip("How strongly the rays show up (e.g. over the clouds). Raise to make them pop.")]
            [Range(0f, 4f)] public float RayVisibility = 1f;
            [Tooltip("Gamma applied to the rays before tinting: <1 brightens faint rays, >1 adds contrast.")]
            [Range(0.2f, 4f)] public float RayPower = 1f;
        }

        [SerializeField] private Settings m_Settings = new();

        [SerializeField] private RenderPassEvent m_InjectionPoint = RenderPassEvent.BeforeRenderingPostProcessing;

        private GodRaysPass _pass;

        public Settings Configuration => m_Settings;

        public override void Create()
        {
            _pass = new GodRaysPass(m_Settings, m_InjectionPoint, name);
        }

        public override void AddRenderPasses(ScriptableRenderer renderer, ref RenderingData renderingData)
        {
            if (renderingData.cameraData.cameraType is CameraType.Preview or CameraType.Reflection)
                return;

            renderer.EnqueuePass(_pass);
        }
    }
}
