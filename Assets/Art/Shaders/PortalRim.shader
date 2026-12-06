Shader "ImpossibleSpaces/PortalRim"
{
    Properties
    {
        [HDR] _Color("Color", Color) = (0.2, 1.4, 2.6, 1)
        _Opening("Opening Size (m)", Vector) = (2.4, 2.8, 0, 0)
        _Width("Core Width (m)", Range(0.005, 0.2)) = 0.045
        _Halo("Halo Falloff", Range(2, 40)) = 11
        _Speed("Flow Speed", Float) = 1.2
        [HideInInspector] _PulseStart("Pulse Start", Float) = -100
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
                float4 _Opening;
                float _Width;
                float _Halo;
                float _Speed;
                float _PulseStart;
            CBUFFER_END

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float2 meters : TEXCOORD0;
                float3 positionWS : TEXCOORD1;
            };

            Varyings Vert(float3 positionOS : POSITION)
            {
                Varyings output;
                float2 scale = float2(length(UNITY_MATRIX_M._m00_m10_m20), length(UNITY_MATRIX_M._m01_m11_m21));
                output.meters = positionOS.xy * scale;
                output.positionWS = TransformObjectToWorld(positionOS);
                output.positionCS = TransformWorldToHClip(output.positionWS);
                return output;
            }

            half4 Frag(Varyings input) : SV_Target
            {
                float2 q = abs(input.meters) - _Opening.xy * 0.5;
                float d = length(max(q, 0)) + min(max(q.x, q.y), 0);
                clip(d + 0.01);

                float around = atan2(input.meters.y / _Opening.y, input.meters.x / _Opening.x);
                float flow = ValueNoise(float2(around * 7 - _Time.y * _Speed * 3, d * 22 + _Time.y * 0.6));
                float flow2 = ValueNoise(float2(around * 17 + _Time.y * _Speed * 5, d * 40));
                float core = 1 - smoothstep(_Width * 0.4, _Width, abs(d - _Width * 0.5));
                float halo = exp(-max(d, 0) * _Halo) * (0.25 + flow * 0.75);
                float age = _Time.y - _PulseStart;
                float pulse = saturate(1 - age / 0.7) * step(0, age);

                float intensity = core * (0.8 + flow2 * 0.5) + halo * 0.45;
                intensity *= 1 + pulse * 2.5;
                intensity *= ComputeFogIntensity(ViewFogFactor(input.positionWS));
                return half4(_Color.rgb * intensity, 0);
            }
            ENDHLSL
        }
    }
}
