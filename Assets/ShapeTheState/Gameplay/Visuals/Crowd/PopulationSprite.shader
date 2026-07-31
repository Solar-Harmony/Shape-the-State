Shader "ShapeTheState/PopulationSprite"
{
    Properties
    {
        _MainTex ("Sprite", 2D) = "white" {}
        _Color ("Tint", Color) = (1,1,1,1)
        _Cutoff ("Alpha Cutoff", Range(0,1)) = 0.01
        _ShadowColor ("Shadow Color", Color) = (0,0,0,0.35)
        _NightGlowColor ("Night Glow", Color) = (1, 0.85, 0.5, 1)
        _NightGlowAmount ("Night Glow Amount", Range(0,1)) = 0
        _NightGlowRadius ("Night Glow Radius", Range(0.1, 4.0)) = 0.45
    }

    SubShader
    {
        Tags
        {
            "RenderType" = "Transparent"
            "Queue" = "Transparent"
            "RenderPipeline" = "UniversalPipeline"
            "IgnoreProjector" = "True"
        }

        Blend SrcAlpha OneMinusSrcAlpha
        ZWrite Off
        Cull Off

        Pass
        {
            Name "ShapeLit"
            Tags { "LightMode" = "Universal2D" }

            HLSLPROGRAM
            #include "Packages/com.unity.render-pipelines.universal/Shaders/2D/Include/Core2D.hlsl"

            #pragma vertex ShapeLitVertex
            #pragma fragment ShapeLitFragment

            #include_with_pragmas "Packages/com.unity.render-pipelines.universal/Shaders/2D/Include/ShapeLightShared.hlsl"

            #pragma multi_compile_instancing

            TEXTURE2D(_MainTex);
            SAMPLER(sampler_MainTex);

            #include "Packages/com.unity.render-pipelines.universal/Shaders/2D/Include/CombinedShapeLightShared.hlsl"

            struct Attributes
            {
                float3 positionOS : POSITION;
                float2 uv : TEXCOORD0;
                // .x carries the quad type: 0 = lit sprite, 1 = shadow blob, 2 = torch glow.
                // .y carries the night-light flag for sprite quads (ignored by shadow/glow).
                float2 data : TEXCOORD1;
                float2 localUV : TEXCOORD2;
                float4 color : COLOR;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float2 uv : TEXCOORD0;
                half2 lightingUV : TEXCOORD1;
                half shadowFlag : TEXCOORD2;
                half nightLightFlag : TEXCOORD3;
                half2 localUV : TEXCOORD4;
                half fade : TEXCOORD5;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            CBUFFER_START(UnityPerMaterial)
                float4 _MainTex_ST;
                half4 _Color;
                half _Cutoff;
                half4 _ShadowColor;
                half4 _NightGlowColor;
                half _NightGlowAmount;
                half _NightGlowRadius;
            CBUFFER_END

            Varyings ShapeLitVertex(Attributes input)
            {
                Varyings output = (Varyings)0;
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_TRANSFER_INSTANCE_ID(input, output);

                output.positionCS = TransformObjectToHClip(input.positionOS);
                output.uv = TRANSFORM_TEX(input.uv, _MainTex);
                output.lightingUV = half2(ComputeScreenPos(output.positionCS / output.positionCS.w).xy);
                output.shadowFlag = input.data.x;
                output.nightLightFlag = input.data.y;
                output.localUV = input.localUV;
                output.fade = input.color.a;
                return output;
            }

            half4 ShapeLitFragment(Varyings input) : SV_Target
            {
                UNITY_SETUP_INSTANCE_ID(input);

                if (input.shadowFlag > 1.5)
                {
                    float2 d = input.localUV * 2.0 - 1.0;
                    float dist = length(d);
                    float distSq = dist * dist;
                    float rSq = _NightGlowRadius * _NightGlowRadius;
                    float falloff = exp(-distSq / max(0.0001, rSq));
                    half4 glow = _NightGlowColor;
                    glow.a *= falloff * _NightGlowAmount * input.fade;
                    clip(glow.a - 0.002);
                    return glow;
                }

                if (input.shadowFlag > 0.5)
                {
                    float2 d = input.localUV * 2.0 - 1.0;
                    half falloff = saturate(1.0 - dot(d, d));
                    half4 shadow = _ShadowColor;
                    shadow.a *= falloff * input.fade;
                    clip(shadow.a - 0.002);
                    return shadow;
                }

                half4 tex = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, input.uv);
                half4 color = tex * _Color;
                color.a *= input.fade;
                clip(color.a - _Cutoff);

                SurfaceData2D surfaceData;
                InitializeSurfaceData(color.rgb, color.a, surfaceData);

                InputData2D inputData;
                InitializeInputData(input.uv, input.lightingUV, inputData);

                return CombinedShapeLightShared(surfaceData, inputData);
            }
            ENDHLSL
        }
    }

    Fallback Off
}
