Shader "ShapeTheState/GodRays/Occluder"
{
    Properties
    {
        _MainTex ("Main Texture", 2D) = "white" {}
    }

    SubShader
    {
        Tags { "RenderType" = "Opaque" "RenderPipeline" = "UniversalPipeline" }
        ZWrite Off
        ZTest Always
        Cull Off
        Blend One One
        Pass
        {
            Name "GodRaysOccluder"

            HLSLPROGRAM
            #pragma vertex GodRaysOccluderVert
            #pragma fragment GodRaysOccluderFrag

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            TEXTURE2D(_MainTex);
            float _OccluderAlphaThreshold;
            float _OcclusionIntensity;

            struct Attributes
            {
                float4 positionOS : POSITION;
                float2 uv : TEXCOORD0;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float2 uv : TEXCOORD0;
            };

            Varyings GodRaysOccluderVert(Attributes input)
            {
                Varyings output;
                output.positionCS = TransformObjectToHClip(input.positionOS);
                output.uv = input.uv;
                return output;
            }

            half4 GodRaysOccluderFrag(Varyings input) : SV_Target
            {
                float alpha = SAMPLE_TEXTURE2D(_MainTex, sampler_LinearClamp, input.uv).a;
                clip(alpha - _OccluderAlphaThreshold);
                return half4(alpha * _OcclusionIntensity, alpha * _OcclusionIntensity, alpha * _OcclusionIntensity, alpha);
            }
            ENDHLSL
        }
    }
}
