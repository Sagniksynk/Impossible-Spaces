Shader "ImpossibleSpaces/LightShaft"
{
    Properties
    {
        [HDR] _Color("Color", Color) = (0.5, 0.7, 1.0, 1)
        _Intensity("Intensity", Range(0, 1)) = 0.07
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
                float _Intensity;
            CBUFFER_END

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float2 uv : TEXCOORD0;
                float3 positionWS : TEXCOORD1;
                float3 normalWS : TEXCOORD2;
            };

            Varyings Vert(float3 positionOS : POSITION, float3 normalOS : NORMAL, float2 uv : TEXCOORD0)
            {
                Varyings output;
                output.positionWS = TransformObjectToWorld(positionOS);
                output.positionCS = TransformWorldToHClip(output.positionWS);
                output.normalWS = TransformObjectToWorldNormal(normalOS);
                output.uv = uv;
                return output;
            }

            // Fake volumetrics: a soft card that fades at its sides, towards the floor, edge-on and up close.
            half4 Frag(Varyings input) : SV_Target
            {
                float across = 1 - abs(input.uv.x - 0.5) * 2;
                float down = input.uv.y * input.uv.y;
                float3 toEye = GetCameraPositionWS() - input.positionWS;
                float facing = abs(dot(normalize(toEye), normalize(input.normalWS)));
                float near = saturate((length(toEye) - 0.4) / 2.5);
                float dust = 0.75 + 0.25 * ValueNoise(float2(input.uv.x * 9, input.uv.y * 3 - _Time.y * 0.12));
                float intensity = across * across * down * facing * near * dust * _Intensity;
                intensity *= ComputeFogIntensity(ViewFogFactor(input.positionWS));
                return half4(_Color.rgb * intensity, 0);
            }
            ENDHLSL
        }
    }
}
