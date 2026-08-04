Shader "ShapeTheState/GodRays/LightMask"
{
    SubShader
    {
        Tags { "RenderType" = "Opaque" "RenderPipeline" = "UniversalPipeline" }
        ZWrite Off
        Cull Off
        Pass
        {
            Name "GodRaysLightMask"

            HLSLPROGRAM
            #pragma vertex GodRaysMaskVert
            #pragma fragment GodRaysMaskFrag

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            float4 _WindowPoints[64];
            int _WindowCount;
            float4 _ViewportOrigin;
            float4 _ViewportSize;
            float _EdgeSoftness;

            struct Attributes
            {
                uint vertexID : SV_VertexID;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float2 texcoord : TEXCOORD0;
            };

            Varyings GodRaysMaskVert(Attributes input)
            {
                Varyings output;
                output.positionCS = GetFullScreenTriangleVertexPosition(input.vertexID);
                output.texcoord = GetFullScreenTriangleTexCoord(input.vertexID);
                return output;
            }

            float DistanceToSegment(float2 p, float2 a, float2 b)
            {
                float2 ab = b - a;
                float lenSq = dot(ab, ab);
                float t = lenSq > 0.0 ? saturate(dot(p - a, ab) / lenSq) : 0.0;
                return length(p - (a + ab * t));
            }

            // Positive distance inside the polygon, negative outside, soft across the boundary.
            float SignedDistanceToPolygon(float2 p)
            {
                float dist = 1e9;
                bool inside = false;
                for (int i = 0, j = _WindowCount - 1; i < _WindowCount; j = i++)
                {
                    float2 a = _WindowPoints[j].xy;
                    float2 b = _WindowPoints[i].xy;
                    if ((a.y > p.y) != (b.y > p.y))
                    {
                        float denom = b.y - a.y;
                        denom = abs(denom) < 1e-6 ? 1e-6 : denom;
                        float xIntersection = a.x + (p.y - a.y) * (b.x - a.x) / denom;
                        if (p.x < xIntersection)
                            inside = !inside;
                    }
                    dist = min(dist, DistanceToSegment(p, a, b));
                }
                return inside ? dist : -dist;
            }

            half4 GodRaysMaskFrag(Varyings input) : SV_Target
            {
                float2 uv = input.texcoord.xy;
                float2 worldXY = _ViewportOrigin.xy + uv * _ViewportSize.xy;

                float edgeWorld = _EdgeSoftness * abs(_ViewportSize.y);
                float polygonMask = smoothstep(-edgeWorld, edgeWorld, SignedDistanceToPolygon(worldXY));

                return half4(polygonMask, polygonMask, polygonMask, 1.0);
            }
            ENDHLSL
        }
    }
}
