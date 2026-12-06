Shader "ImpossibleSpaces/PortalSlice"
{
    Properties
    {
        [MainColor] _BaseColor("Color", Color) = (1, 0.68, 0.26, 1)
        [HDR] _GlowColor("Glow Band", Color) = (0, 0, 0, 1)
        [HideInInspector] _PortalSlicePlane("Slice Plane", Vector) = (0, 0, 0, 0)
        [HideInInspector] _PortalSliceEnabled("Slice Enabled", Float) = 0
    }

    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "RenderType" = "Opaque" }

        Pass
        {
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _BaseColor;
                half4 _GlowColor;
                float4 _PortalSlicePlane;
                float _PortalSliceEnabled;
            CBUFFER_END

            float _PortalDebugView; // global, set by the F4 clip view

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
                half3 normalWS : TEXCOORD1;
                float3 positionOS : TEXCOORD2;
            };

            Varyings Vert(float3 positionOS : POSITION, float3 normalOS : NORMAL)
            {
                Varyings output;
                output.positionOS = positionOS;
                output.positionWS = TransformObjectToWorld(positionOS);
                output.positionCS = TransformWorldToHClip(output.positionWS);
                output.normalWS = TransformObjectToWorldNormal(normalOS);
                return output;
            }

            half4 Frag(Varyings input) : SV_Target
            {
                float distance = dot(float4(input.positionWS, 1), _PortalSlicePlane);
                clip(lerp(1.0, distance, _PortalSliceEnabled));
                half3 towardEye = GetWorldSpaceNormalizeViewDir(input.positionWS);
                half shade = 0.55h + 0.45h * saturate(dot(normalize(input.normalWS), towardEye));
                half3 normal = normalize(input.normalWS);
                half3 color = _BaseColor.rgb * shade * 1.15h;
                // Cheap gloss: a highlight from above-front and a coloured rim, so it reads as polished metal.
                half3 halfway = normalize(towardEye + half3(0.25h, 0.9h, -0.3h));
                color += pow(saturate(dot(normal, halfway)), 60) * 1.4h;
                color += _GlowColor.rgb * pow(1 - saturate(dot(normal, towardEye)), 3) * 0.5h;
                // Equator band and, on cubes, lit edges.
                float3 limit = step(0.43, abs(input.positionOS));
                float glow = max(step(abs(input.positionOS.y), 0.035), step(1.5, limit.x + limit.y + limit.z));
                color = lerp(color, _GlowColor.rgb, glow * step(0.01, dot(_GlowColor.rgb, 1)));
                if (_PortalDebugView > 0.5 && _PortalSliceEnabled > 0.5)
                {
                    // Each side of the split is tinted by its clip plane; the cut itself is drawn in white.
                    half3 side = frac(dot(_PortalSlicePlane.xyz, float3(0.37, 0.61, 0.23))) > 0.5 ? half3(1, 0.1, 0.8) : half3(0.1, 1, 0.3);
                    color = lerp(color, side, 0.7h);
                    color = distance < 0.02 ? half3(3, 3, 3) : color;
                }
                return half4(color, 1);
            }
            ENDHLSL
        }
    }
}
