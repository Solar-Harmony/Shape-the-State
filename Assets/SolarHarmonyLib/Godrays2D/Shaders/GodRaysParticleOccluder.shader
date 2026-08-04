Shader "ShapeTheState/GodRays/ParticleOccluder"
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
            Name "GodRaysParticleOccluder"

            HLSLPROGRAM
            #pragma target 2.0
            #pragma vertex GodRaysParticleOccluderVert
            #pragma fragment GodRaysParticleOccluderFrag

            // Declared before Particles.hlsl: InitParticleParams() references it (unused by this pass).
            half4 _BaseColor;

            #include "Packages/com.unity.render-pipelines.universal/Shaders/Particles/ParticlesInput.hlsl"
            #include_with_pragmas "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Particles.hlsl"

            // Particle rendering relies on procedural instancing (per-particle position, size,
            // rotation, color and anim frame) driven by the ParticleSystemRenderer.
            #pragma multi_compile_instancing
            #pragma instancing_options procedural:ParticleInstancingSetup

            TEXTURE2D(_MainTex);
            float _OccluderAlphaThreshold;
            float _OcclusionIntensity;

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float2 uv : TEXCOORD0;
                half4 color : COLOR;
                UNITY_VERTEX_INPUT_INSTANCE_ID
                UNITY_VERTEX_OUTPUT_STEREO
            };

            Varyings GodRaysParticleOccluderVert(AttributesParticle input)
            {
                Varyings output = (Varyings)0;

                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_TRANSFER_INSTANCE_ID(input, output);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(output);

                VertexPositionInputs vertexInput = GetVertexPositionInputs(input.positionOS.xyz);
                output.positionCS = vertexInput.positionCS;
                output.color = GetParticleColor(input.color);
                GetParticleTexcoords(output.uv, input.texcoords.xy);

                return output;
            }

            half4 GodRaysParticleOccluderFrag(Varyings input) : SV_Target
            {
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(input);

                float alpha = SAMPLE_TEXTURE2D(_MainTex, sampler_LinearClamp, input.uv).a;
                alpha *= input.color.a;
                clip(alpha - _OccluderAlphaThreshold);

                float occlusion = alpha * _OcclusionIntensity;
                return half4(occlusion, occlusion, occlusion, alpha);
            }
            ENDHLSL
        }
    }
}
