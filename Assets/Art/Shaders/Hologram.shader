Shader "ImpossibleSpaces/Hologram"
{
    Properties
    {
        [HDR] _Color("Color", Color) = (0.2, 1.2, 1.8, 1)
        _Scanlines("Scanline Density", Float) = 55
        _Flicker("Flicker", Range(0, 1)) = 0.12
        _Dash("Dashes per unit U (0 = solid)", Float) = 0
        _Speed("Dash Speed", Float) = 3
    }

    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "RenderType" = "Transparent" "Queue" = "Transparent" }

        Pass
        {
            Blend One One
            ZWrite Off
            Cull Off

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include_with_pragmas "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Fog.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "LabCommon.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _Color;
                float _Scanlines;
                float _Flicker;
                float _Dash;
                float _Speed;
            CBUFFER_END

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float2 uv : TEXCOORD0;
                float3 positionWS : TEXCOORD1;
            };

            Varyings Vert(float3 positionOS : POSITION, float2 uv : TEXCOORD0)
            {
                Varyings output;
                output.positionWS = TransformObjectToWorld(positionOS);
                output.positionCS = TransformWorldToHClip(output.positionWS);
                output.uv = uv;
                return output;
            }

            half4 Frag(Varyings input) : SV_Target
            {
                float scan = 0.7 + 0.3 * sin(input.positionWS.y * _Scanlines - _Time.y * 4);
                float flicker = 1 - _Flicker * step(0.82, Hash21(float2(floor(_Time.y * 18), 3.1)));
                float dash = _Dash > 0 ? step(0.45, frac(input.uv.x * _Dash - _Time.y * _Speed)) : 1;
                float intensity = scan * flicker * dash * ComputeFogIntensity(ViewFogFactor(input.positionWS));
                return half4(_Color.rgb * intensity, 0);
            }
            ENDHLSL
        }
    }
}
