Shader "ImpossibleSpaces/Glass"
{
    Properties
    {
        [MainColor] _BaseColor("Tint", Color) = (0.3, 0.75, 0.95, 0.12)
        [HDR] _RimColor("Rim", Color) = (0.4, 1.1, 1.5, 1)
        _RimPower("Rim Power", Range(0.5, 8)) = 3
    }

    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "RenderType" = "Transparent" "Queue" = "Transparent" }

        Pass
        {
            Blend One OneMinusSrcAlpha
            ZWrite Off

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include_with_pragmas "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Fog.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "LabCommon.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _BaseColor;
                half4 _RimColor;
                float _RimPower;
            CBUFFER_END

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
                float3 normalWS : TEXCOORD1;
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
                float3 view = GetWorldSpaceNormalizeViewDir(input.positionWS);
                float fresnel = pow(1 - saturate(abs(dot(normalize(input.normalWS), view))), _RimPower);
                // Bright cube edges: two of the three object-space coordinates sit at the face limit.
                float3 near = step(0.465, abs(input.positionOS));
                float edge = step(1.5, near.x + near.y + near.z);
                float fog = ComputeFogIntensity(ViewFogFactor(input.positionWS));
                float alpha = saturate(_BaseColor.a + fresnel * 0.35) * fog;
                float3 color = _BaseColor.rgb * alpha + _RimColor.rgb * (fresnel * 0.5 + edge * 0.6) * fog;
                return half4(color, alpha);
            }
            ENDHLSL
        }
    }
}
