using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.RenderGraphModule;
using UnityEngine.Rendering.Universal;

namespace SolarHarmony.Godrays2D
{
    /// <summary>
    /// Screen-space god rays, recorded on the render graph API.
    ///
    /// Four passes run before post-processing:
    ///   1. Light mask  : the throne room window hole (world-space polygon sampled from the
    ///                    "Portal Culling Spline"), rasterized as a soft-edged mask.
    ///   2. Occlusion   : the occluder sprites (Player Throne, Speaker) and particle systems (the
    ///                    drifting clouds) rendered into their own texture so they can cut the rays.
    ///   3. Radial blur : accumulates the light mask along rays pointing at the active light source
    ///                    (sun / moon, falling back to the window centroid), jittered to hide banding.
    ///   4. Composite   : adds the tinted rays onto the camera color, multiplied by (1 - occlusion).
    ///
    /// The mask is purely the window shape, so ray strength and tint are fully owned by the per-phase
    /// intensity/color settings and are not gated by how bright the sky happens to be.
    ///
    /// The window geometry and light origin are expressed in world XY and reconstructed from the
    /// fullscreen UV inside the shaders, which keeps everything consistent across platform Y-flip
    /// differences.
    /// </summary>
    public class GodRaysPass : ScriptableRenderPass
    {
        private static readonly ProfilingSampler MaskSampler = new("GodRays Light Mask");
        private static readonly ProfilingSampler OcclusionSampler = new("GodRays Occlusion");
        private static readonly ProfilingSampler RadialBlurSampler = new("GodRays Radial Blur");
        private static readonly ProfilingSampler CompositeSampler = new("GodRays Composite");

        private static readonly int BlitTextureId = Shader.PropertyToID("_BlitTexture");
        private static readonly int GodRaysTextureId = Shader.PropertyToID("_GodRaysTexture");
        private static readonly int OcclusionTextureId = Shader.PropertyToID("_OcclusionTexture");
        private static readonly int LightMaskTextureId = Shader.PropertyToID("_LightMaskTexture");

        private static readonly int WindowPointsId = Shader.PropertyToID("_WindowPoints");
        private static readonly int WindowCountId = Shader.PropertyToID("_WindowCount");
        private static readonly int LightOriginId = Shader.PropertyToID("_LightOrigin");
        private static readonly int ViewportOriginId = Shader.PropertyToID("_ViewportOrigin");
        private static readonly int ViewportSizeId = Shader.PropertyToID("_ViewportSize");

        private static readonly int EdgeSoftnessId = Shader.PropertyToID("_EdgeSoftness");

        private static readonly int SampleCountId = Shader.PropertyToID("_SampleCount");
        private static readonly int DensityId = Shader.PropertyToID("_Density");
        private static readonly int JitterStrengthId = Shader.PropertyToID("_JitterStrength");
        private static readonly int LightHaloIntensityId = Shader.PropertyToID("_LightHaloIntensity");
        private static readonly int LightHaloRadiusId = Shader.PropertyToID("_LightHaloRadius");

        private static readonly int RayColorId = Shader.PropertyToID("_RayColor");
        private static readonly int RayPowerId = Shader.PropertyToID("_RayPower");
        private static readonly int OccluderAlphaThresholdId = Shader.PropertyToID("_OccluderAlphaThreshold");
        private static readonly int OcclusionIntensityId = Shader.PropertyToID("_OcclusionIntensity");

        private static readonly MaterialPropertyBlock SharedPropertyBlock = new();

        private readonly GodRaysRendererFeature.Settings _settings;
        private readonly Material _lightMaskMaterial;
        private readonly Material _radialBlurMaterial;
        private readonly Material _compositeMaterial;
        private readonly Material _occluderShaderMaterial;
        private readonly Material _particleOccluderShaderMaterial;

        private readonly Vector4[] _polygonPoints = new Vector4[GodRaysRuntimeData.MaxPoints];
        private readonly Dictionary<SpriteRenderer, Material> _occluderMaterials = new();
        private readonly Dictionary<ParticleSystem, Material> _particleOccluderMaterials = new();

        public GodRaysPass(GodRaysRendererFeature.Settings settings, RenderPassEvent injectionPoint, string featureName)
        {
            _settings = settings;
            renderPassEvent = injectionPoint;
            requiresIntermediateTexture = true;
            profilingSampler = new ProfilingSampler($"{featureName} (God Rays)");

            if (settings.LightMaskShader != null)
                _lightMaskMaterial = CoreUtils.CreateEngineMaterial(settings.LightMaskShader);
            if (settings.RadialBlurShader != null)
                _radialBlurMaterial = CoreUtils.CreateEngineMaterial(settings.RadialBlurShader);
            if (settings.CompositeShader != null)
                _compositeMaterial = CoreUtils.CreateEngineMaterial(settings.CompositeShader);
            if (settings.OccluderShader != null)
                _occluderShaderMaterial = CoreUtils.CreateEngineMaterial(settings.OccluderShader);
            if (settings.ParticleOccluderShader != null)
                _particleOccluderShaderMaterial = CoreUtils.CreateEngineMaterial(settings.ParticleOccluderShader);
        }

        public void DisposeMaterials()
        {
            CoreUtils.Destroy(_lightMaskMaterial);
            CoreUtils.Destroy(_radialBlurMaterial);
            CoreUtils.Destroy(_compositeMaterial);
            CoreUtils.Destroy(_occluderShaderMaterial);
            CoreUtils.Destroy(_particleOccluderShaderMaterial);

            foreach (var material in _occluderMaterials.Values)
                CoreUtils.Destroy(material);
            _occluderMaterials.Clear();

            foreach (var material in _particleOccluderMaterials.Values)
                CoreUtils.Destroy(material);
            _particleOccluderMaterials.Clear();
        }

        public override void RecordRenderGraph(RenderGraph renderGraph, ContextContainer frameData)
        {
            if (_lightMaskMaterial == null || _radialBlurMaterial == null
                || _compositeMaterial == null || _occluderShaderMaterial == null)
                return;

            if (!GodRaysRuntimeData.Enabled || GodRaysRuntimeData.WindowPointCount < 3)
                return;

            UniversalResourceData resourceData = frameData.Get<UniversalResourceData>();
            UniversalCameraData cameraData = frameData.Get<UniversalCameraData>();

            if (!resourceData.activeColorTexture.IsValid() || resourceData.isActiveTargetBackBuffer)
                return;

            Camera camera = cameraData.camera;
            if (camera == null)
                return;

            int count = Mathf.Min(GodRaysRuntimeData.WindowPointCount, GodRaysRuntimeData.MaxPoints);
            Vector2 centroid = GodRaysRuntimeData.WindowCentroid;
            GetViewportWorldFrame(camera, out Vector2 origin, out Vector2 size);

            for (int i = 0; i < count; i++)
            {
                Vector2 point = GodRaysRuntimeData.WindowPolygon[i];
                _polygonPoints[i] = new Vector4(point.x, point.y, 0f, 0f);
            }

            _lightMaskMaterial.SetVectorArray(WindowPointsId, _polygonPoints);
            _lightMaskMaterial.SetInt(WindowCountId, count);
            _lightMaskMaterial.SetVector(ViewportOriginId, origin);
            _lightMaskMaterial.SetVector(ViewportSizeId, size);
            _lightMaskMaterial.SetFloat(EdgeSoftnessId, GodRaysRuntimeData.EdgeSoftness);

            // The rays converge toward the sun/moon when one is wired; otherwise fall back to the
            // window hole centroid. When clamped, the convergence point stays inside the window's
            // screen bounds so the light always streams down through the aperture.
            Vector2 rayOrigin = ResolveRayOrigin(_settings.RayOrigin,
                GodRaysRuntimeData.HasLightOrigin ? GodRaysRuntimeData.LightOrigin : centroid,
                GodRaysRuntimeData.HasLightOrigin,
                centroid, origin, size, _polygonPoints, count);

            _radialBlurMaterial.SetVector(LightOriginId, rayOrigin);
            _radialBlurMaterial.SetVector(ViewportOriginId, origin);
            _radialBlurMaterial.SetVector(ViewportSizeId, size);
            _radialBlurMaterial.SetFloat(SampleCountId, _settings.SampleCount);
            _radialBlurMaterial.SetFloat(DensityId, _settings.Density);
            _radialBlurMaterial.SetFloat(JitterStrengthId, _settings.JitterStrength);
            _radialBlurMaterial.SetFloat(LightHaloIntensityId, _settings.LightHaloIntensity);
            _radialBlurMaterial.SetFloat(LightHaloRadiusId, _settings.LightHaloRadius);

            Color rayColor = GodRaysRuntimeData.RayColor
                * (GodRaysRuntimeData.Intensity * _settings.Intensity * _settings.RayVisibility);
            _compositeMaterial.SetVector(RayColorId, rayColor);
            _compositeMaterial.SetFloat(RayPowerId, _settings.RayPower);

            GodRaysRuntimeData.Occluder[] occluders = GodRaysRuntimeData.Occluders;
            Material[] occluderMaterials = PrepareOccluderMaterials(occluders,
                out SpriteRenderer[] occluderRenderers,
                out ParticleSystemRenderer[] particleOccluderRenderers,
                out Material[] particleOccluderMaterials);

            TextureDesc baseDesc = renderGraph.GetTextureDesc(resourceData.activeColorTexture);
            baseDesc.msaaSamples = MSAASamples.None;
            baseDesc.depthBufferBits = DepthBits.None;
            baseDesc.wrapMode = TextureWrapMode.Clamp;
            baseDesc.filterMode = FilterMode.Bilinear;

            baseDesc.name = "_GodRaysMask";
            baseDesc.clearBuffer = false;
            TextureHandle maskTex = renderGraph.CreateTexture(baseDesc);

            baseDesc.name = "_GodRaysRays";
            baseDesc.clearBuffer = false;
            TextureHandle raysTex = renderGraph.CreateTexture(baseDesc);

            baseDesc.name = "_GodRaysOcclusion";
            baseDesc.clearBuffer = true;
            baseDesc.clearColor = Color.clear;
            TextureHandle occlusionTex = renderGraph.CreateTexture(baseDesc);

            Matrix4x4 view = cameraData.GetViewMatrix();
            Matrix4x4 projection = cameraData.GetProjectionMatrix();

            RenderLightMaskPass(renderGraph, maskTex, _lightMaskMaterial);
            RenderOccludersPass(renderGraph, occlusionTex, occluderRenderers, occluderMaterials, particleOccluderRenderers, particleOccluderMaterials, view, projection, OcclusionSampler);
            RenderRadialBlurPass(renderGraph, maskTex, occlusionTex, raysTex, _radialBlurMaterial);
            RenderCompositePass(renderGraph, raysTex, occlusionTex, maskTex, resourceData.activeColorTexture, _compositeMaterial);
        }

        private static Vector2 ResolveRayOrigin(GodRaysRendererFeature.RayOriginMode mode, Vector2 lightOrigin, bool hasLightOrigin, Vector2 windowCentroid, Vector2 viewportOrigin, Vector2 viewportSize, Vector4[] polygonPoints, int count)
        {
            switch (mode)
            {
                case GodRaysRendererFeature.RayOriginMode.WindowCentroid:
                    return windowCentroid;

                case GodRaysRendererFeature.RayOriginMode.SunMoon:
                    return hasLightOrigin ? lightOrigin : windowCentroid;

                default:
                {
                    if (!hasLightOrigin)
                        return windowCentroid;

                    // Clamp the light into the window's screen (UV) bounds.
                    Vector2 uvMin = new(float.MaxValue, float.MaxValue);
                    Vector2 uvMax = new(float.MinValue, float.MinValue);
                    for (int i = 0; i < count; i++)
                    {
                        Vector2 uv = new(
                            (polygonPoints[i].x - viewportOrigin.x) / viewportSize.x,
                            (polygonPoints[i].y - viewportOrigin.y) / viewportSize.y);
                        uvMin = Vector2.Min(uvMin, uv);
                        uvMax = Vector2.Max(uvMax, uv);
                    }

                    Vector2 lightUV = new(
                        (lightOrigin.x - viewportOrigin.x) / viewportSize.x,
                        (lightOrigin.y - viewportOrigin.y) / viewportSize.y);
                    lightUV.x = Mathf.Clamp(lightUV.x, uvMin.x, uvMax.x);
                    lightUV.y = Mathf.Clamp(lightUV.y, uvMin.y, uvMax.y);

                    return viewportOrigin + lightUV * viewportSize;
                }
            }
        }

        private static void GetViewportWorldFrame(Camera camera, out Vector2 origin, out Vector2 size)
        {
            // Orthographic camera: the world XY is identical for any depth plane, so the fullscreen
            // UV can be mapped to world XY with a simple affine transform.
            //
            // Render-graph internal textures are normalized to a BOTTOM UV origin on every platform,
            // so the fullscreen-triangle texcoord always has uv.y = 0 at the bottom of the screen
            // (using SystemInfo.graphicsUVStartsAtTop here produced a vertically inverted mask on D3D).
            const float depth = 10f;
            Vector3 bottomLeft = camera.ViewportToWorldPoint(new Vector3(0f, 0f, depth));
            Vector3 topRight = camera.ViewportToWorldPoint(new Vector3(1f, 1f, depth));

            origin = new Vector2(bottomLeft.x, bottomLeft.y);
            size = new Vector2(topRight.x - bottomLeft.x, topRight.y - bottomLeft.y);
        }

        private Material GetOrCreateOccluderMaterial(SpriteRenderer occluder)
        {
            if (!_occluderMaterials.TryGetValue(occluder, out Material material) || material == null)
            {
                material = CoreUtils.CreateEngineMaterial(_occluderShaderMaterial.shader);
                _occluderMaterials[occluder] = material;
            }

            // The avatar can swap (talking / reaction sprites) while keeping the same renderer.
            if (material.mainTexture != occluder.sprite.texture)
                material.mainTexture = occluder.sprite.texture;

            material.SetFloat(OccluderAlphaThresholdId, _settings.OccluderAlphaThreshold);
            return material;
        }

        private Material GetOrCreateParticleOccluderMaterial(ParticleSystem system)
        {
            if (!_particleOccluderMaterials.TryGetValue(system, out Material material) || material == null)
            {
                material = CoreUtils.CreateEngineMaterial(_particleOccluderShaderMaterial.shader);
                _particleOccluderMaterials[system] = material;
            }

            // The particle renderer's material owns the sprite sheet the flipbook animates over; the
            // occluder material must sample that same texture so the mask matches what is on screen.
            if (system.TryGetComponent(out ParticleSystemRenderer renderer) && renderer.sharedMaterial != null)
            {
                Texture texture = renderer.sharedMaterial.mainTexture;
                if (texture != null && material.mainTexture != texture)
                    material.mainTexture = texture;
            }

            material.SetFloat(OccluderAlphaThresholdId, _settings.OccluderAlphaThreshold);
            return material;
        }

        private Material[] PrepareOccluderMaterials(GodRaysRuntimeData.Occluder[] occluders,
            out SpriteRenderer[] spriteRenderers,
            out ParticleSystemRenderer[] particleRenderers,
            out Material[] particleMaterials)
        {
            spriteRenderers = null;
            particleRenderers = null;
            particleMaterials = null;

            if (occluders == null || occluders.Length == 0)
                return null;

            var renderers = new List<SpriteRenderer>();
            var materials = new List<Material>();
            var particleRendererList = new List<ParticleSystemRenderer>();
            var particleMaterialList = new List<Material>();

            for (int i = 0; i < occluders.Length; i++)
            {
                SpriteRenderer occluder = occluders[i].Renderer;
                if (occluder != null && occluder.sprite != null)
                {
                    Material material = GetOrCreateOccluderMaterial(occluder);
                    material.SetFloat(OcclusionIntensityId, occluders[i].Intensity);
                    renderers.Add(occluder);
                    materials.Add(material);
                    continue;
                }

                ParticleSystem particleSystem = occluders[i].ParticleSystem;
                if (particleSystem != null && _particleOccluderShaderMaterial != null
                    && particleSystem.TryGetComponent(out ParticleSystemRenderer particleRenderer))
                {
                    Material material = GetOrCreateParticleOccluderMaterial(particleSystem);
                    material.SetFloat(OcclusionIntensityId, occluders[i].Intensity);
                    particleRendererList.Add(particleRenderer);
                    particleMaterialList.Add(material);
                }
            }

            spriteRenderers = renderers.Count > 0 ? renderers.ToArray() : null;
            particleRenderers = particleRendererList.Count > 0 ? particleRendererList.ToArray() : null;
            particleMaterials = particleMaterialList.Count > 0 ? particleMaterialList.ToArray() : null;
            return materials.Count > 0 ? materials.ToArray() : null;
        }

        private static void RenderLightMaskPass(RenderGraph renderGraph, TextureHandle destination, Material material)
        {
            using var builder = renderGraph.AddRasterRenderPass<MaskPassData>(MaskSampler.name, out var passData, MaskSampler);
            passData.material = material;
            builder.SetRenderAttachment(destination, 0, AccessFlags.WriteAll);
            builder.SetRenderFunc(static (MaskPassData data, RasterGraphContext ctx) => ExecuteMask(ctx, data.material));
        }

        private static void RenderOccludersPass(RenderGraph renderGraph, TextureHandle destination, SpriteRenderer[] occluders, Material[] materials, ParticleSystemRenderer[] particleOccluders, Material[] particleOccluderMaterials, Matrix4x4 view, Matrix4x4 projection, ProfilingSampler sampler)
        {
            using var builder = renderGraph.AddRasterRenderPass<OcclusionPassData>(sampler.name, out var passData, sampler);
            passData.occluders = occluders;
            passData.occluderMaterials = materials;
            passData.particleOccluders = particleOccluders;
            passData.particleOccluderMaterials = particleOccluderMaterials;
            passData.view = view;
            passData.projection = projection;
            builder.SetRenderAttachment(destination, 0, AccessFlags.Write);
            builder.AllowPassCulling(false);
            builder.SetRenderFunc(static (OcclusionPassData data, RasterGraphContext ctx) => ExecuteOcclusion(ctx, data));
        }

        private static void RenderRadialBlurPass(RenderGraph renderGraph, TextureHandle mask, TextureHandle occlusion, TextureHandle destination, Material material)
        {
            using var builder = renderGraph.AddRasterRenderPass<RadialBlurPassData>(RadialBlurSampler.name, out var passData, RadialBlurSampler);
            passData.mask = mask;
            passData.occlusion = occlusion;
            passData.material = material;
            builder.UseTexture(passData.mask, AccessFlags.Read);
            builder.UseTexture(passData.occlusion, AccessFlags.Read);
            builder.SetRenderAttachment(destination, 0, AccessFlags.WriteAll);
            builder.SetRenderFunc(static (RadialBlurPassData data, RasterGraphContext ctx) => ExecuteRadialBlur(ctx, data));
        }

        private static void RenderCompositePass(RenderGraph renderGraph, TextureHandle rays, TextureHandle occlusion, TextureHandle lightMask, TextureHandle destination, Material material)
        {
            using var builder = renderGraph.AddRasterRenderPass<CompositePassData>(CompositeSampler.name, out var passData, CompositeSampler);
            passData.rays = rays;
            passData.occlusion = occlusion;
            passData.lightMask = lightMask;
            passData.material = material;
            builder.UseTexture(passData.rays, AccessFlags.Read);
            builder.UseTexture(passData.occlusion, AccessFlags.Read);
            builder.UseTexture(passData.lightMask, AccessFlags.Read);
            // Partial write: the existing camera color is loaded so the rays are blended additively on top.
            builder.SetRenderAttachment(destination, 0, AccessFlags.Write);
            builder.SetRenderFunc(static (CompositePassData data, RasterGraphContext ctx) => ExecuteComposite(ctx, data));
        }

        private static void ExecuteMask(RasterGraphContext ctx, Material material)
        {
            SharedPropertyBlock.Clear();
            ctx.cmd.DrawProcedural(Matrix4x4.identity, material, 0, MeshTopology.Triangles, 3, 1, SharedPropertyBlock);
        }

        private static void ExecuteRadialBlur(RasterGraphContext ctx, RadialBlurPassData data)
        {
            SharedPropertyBlock.Clear();
            SharedPropertyBlock.SetTexture(BlitTextureId, data.mask);
            SharedPropertyBlock.SetTexture(OcclusionTextureId, data.occlusion);
            ctx.cmd.DrawProcedural(Matrix4x4.identity, data.material, 0, MeshTopology.Triangles, 3, 1, SharedPropertyBlock);
        }

        private static void ExecuteComposite(RasterGraphContext ctx, CompositePassData data)
        {
            SharedPropertyBlock.Clear();
            SharedPropertyBlock.SetTexture(GodRaysTextureId, data.rays);
            SharedPropertyBlock.SetTexture(OcclusionTextureId, data.occlusion);
            SharedPropertyBlock.SetTexture(LightMaskTextureId, data.lightMask);
            ctx.cmd.DrawProcedural(Matrix4x4.identity, data.material, 0, MeshTopology.Triangles, 3, 1, SharedPropertyBlock);
        }

        private static void ExecuteOcclusion(RasterGraphContext ctx, OcclusionPassData data)
        {
            ctx.cmd.SetViewProjectionMatrices(data.view, data.projection);

            if (data.occluders != null && data.occluderMaterials != null)
            {
                for (int i = 0; i < data.occluders.Length; i++)
                {
                    SpriteRenderer occluder = data.occluders[i];
                    Material material = data.occluderMaterials[i];
                    if (occluder == null || material == null)
                        continue;

                    ctx.cmd.DrawRenderer(occluder, material, 0, 0);
                }
            }

            if (data.particleOccluders != null && data.particleOccluderMaterials != null)
            {
                for (int i = 0; i < data.particleOccluders.Length; i++)
                {
                    ParticleSystemRenderer occluder = data.particleOccluders[i];
                    Material material = data.particleOccluderMaterials[i];
                    if (occluder == null || material == null)
                        continue;

                    ctx.cmd.DrawRenderer(occluder, material, 0, 0);
                }
            }
        }

        private class MaskPassData
        {
            public Material material;
        }

        private class OcclusionPassData
        {
            public SpriteRenderer[] occluders;
            public Material[] occluderMaterials;
            public ParticleSystemRenderer[] particleOccluders;
            public Material[] particleOccluderMaterials;
            public Matrix4x4 view;
            public Matrix4x4 projection;
        }

        private class RadialBlurPassData
        {
            public TextureHandle mask;
            public TextureHandle occlusion;
            public Material material;
        }

        private class CompositePassData
        {
            public TextureHandle rays;
            public TextureHandle occlusion;
            public TextureHandle lightMask;
            public Material material;
        }
    }
}
