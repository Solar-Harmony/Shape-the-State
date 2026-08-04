Shader "ShapeTheState/GodRays/Composite"
{
    SubShader
    {
        Tags { "RenderType" = "Opaque" "RenderPipeline" = "UniversalPipeline" }
        ZWrite Off
        ZTest Always
        Cull Off
        Blend One One
        Pass
        {
            Name "GodRaysComposite"

            HLSLPROGRAM
            #pragma vertex GodRaysCompositeVert
            #pragma fragment GodRaysCompositeFrag

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            TEXTURE2D(_GodRaysTexture);
            TEXTURE2D(_OcclusionTexture);
            TEXTURE2D(_LightMaskTexture);

            float4 _RayColor;
            float _RayPower;

            struct Attributes
            {
                uint vertexID : SV_VertexID;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float2 texcoord : TEXCOORD0;
            };

            Varyings GodRaysCompositeVert(Attributes input)
            {
                Varyings output;
                output.positionCS = GetFullScreenTriangleVertexPosition(input.vertexID);
                output.texcoord = GetFullScreenTriangleTexCoord(input.vertexID);
                return output;
            }

            half4 GodRaysCompositeFrag(Varyings input) : SV_Target
            {
                float2 uv = input.texcoord.xy;

                float3 rays = SAMPLE_TEXTURE2D(_GodRaysTexture, sampler_LinearClamp, uv).rgb;
                rays = pow(max(rays, 0.0), _RayPower);

                // Occlusion only ever cuts the rays where the window light is present: outside the
                // portal the mask is zero, so clouds can't darken the rest of the screen.
                float occlusion = SAMPLE_TEXTURE2D(_OcclusionTexture, sampler_LinearClamp, uv).r
                    * SAMPLE_TEXTURE2D(_LightMaskTexture, sampler_LinearClamp, uv).r;

                float3 contribution = rays * _RayColor.rgb * (1.0 - saturate(occlusion));
                return half4(contribution, 1.0);
            }
            ENDHLSL
        }
    }
}
