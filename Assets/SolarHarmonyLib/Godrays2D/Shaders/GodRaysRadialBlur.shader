Shader "ShapeTheState/GodRays/RadialBlur"
{
    SubShader
    {
        Tags { "RenderType" = "Opaque" "RenderPipeline" = "UniversalPipeline" }
        ZWrite Off
        Cull Off
        Pass
        {
            Name "GodRaysRadialBlur"

            HLSLPROGRAM
            #pragma vertex GodRaysRadialBlurVert
            #pragma fragment GodRaysRadialBlurFrag

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            TEXTURE2D(_BlitTexture);
            TEXTURE2D(_OcclusionTexture);

            float4 _LightOrigin;
            float4 _ViewportOrigin;
            float4 _ViewportSize;
            int _SampleCount;
            float _Density;
            float _JitterStrength;
            float _LightHaloIntensity;
            float _LightHaloRadius;

            struct Attributes
            {
                uint vertexID : SV_VertexID;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float2 texcoord : TEXCOORD0;
            };

            Varyings GodRaysRadialBlurVert(Attributes input)
            {
                Varyings output;
                output.positionCS = GetFullScreenTriangleVertexPosition(input.vertexID);
                output.texcoord = GetFullScreenTriangleTexCoord(input.vertexID);
                return output;
            }

            float Hash(float2 p)
            {
                p = frac(p * float2(123.34, 456.21));
                p += dot(p, p + 45.32);
                return frac(p.x * p.y);
            }

            half4 GodRaysRadialBlurFrag(Varyings input) : SV_Target
            {
                float2 uv = input.texcoord.xy;
                float2 worldXY = _ViewportOrigin.xy + uv * _ViewportSize.xy;

                float2 toLight = _LightOrigin.xy - worldXY;
                float distanceToLight = length(toLight);
                float2 direction = distanceToLight > 0.0001 ? toLight / distanceToLight : float2(0.0, 1.0);

                float3 accumulated = 0.0;
                float weightSum = 0.0;
                // Transmittance from the light source toward this pixel. Each cloud the light passes
                // through removes a fraction of it, so a pixel whose view to the light is blocked lands
                // in a real shadow while the gaps stay bright - that is what reads as sunbeams instead
                // of a uniform brightening of the whole window.
                float transmittance = 1.0;

                int steps = max(_SampleCount, 1);
                for (int i = 0; i < steps; i++)
                {
                    // Per-sample jitter turns the discrete step banding into soft, filtered noise:
                    // each sample is offset within its step cell and the bilinear fetch integrates it.
                    float jitter = (Hash(uv * 31.7 + float(i) * 1.3) - 0.5) * _JitterStrength;
                    // March from the light (t = 1) back toward the pixel (t = 0) so transmittance
                    // accumulates the clouds that sit between each sample and the source.
                    float t = 1.0 - saturate((i + 0.5 + jitter) / steps);

                    float2 sampleWorld = worldXY + direction * distanceToLight * t;
                    float2 sampleUV = (sampleWorld - _ViewportOrigin.xy) / _ViewportSize.xy;

                    float3 lightMask = SAMPLE_TEXTURE2D(_BlitTexture, sampler_LinearClamp, sampleUV).rgb;

                    // Clouds only block where they overlap the window light. Outside the aperture the
                    // occlusion is culled, so drifting clouds never cast shadows on the rest of the screen.
                    float occlusion = SAMPLE_TEXTURE2D(_OcclusionTexture, sampler_LinearClamp, sampleUV).r
                        * lightMask.r;
                    float stepTransmission = 1.0 - saturate(occlusion);

                    float weight = pow(1.0 - t, _Density);
                    accumulated += lightMask * transmittance * weight;
                    weightSum += weight;

                    transmittance *= stepTransmission;
                }

                float3 rays = accumulated / max(weightSum, 1e-4);

                // Gaussian halo around the celestial body: boosts the rays near it without removing
                // them anywhere else (multiplies by >= 1).
                float dist2 = distanceToLight * distanceToLight;
                float halo = 1.0 + _LightHaloIntensity * exp(-dist2 / (2.0 * _LightHaloRadius * _LightHaloRadius));
                rays *= halo;

                return half4(rays, 1.0);
            }
            ENDHLSL
        }
    }
}
