Shader "ImpossibleSpaces/PortalSurface"
{
    Properties
    {
        [MainTexture] _BaseMap("Portal View", 2D) = "black" {}
        [HDR] _EdgeColor("Edge Glow", Color) = (0.1, 0.6, 1.0, 1)
        _EdgeWidth("Edge Width", Range(0, 0.2)) = 0.045
        _Seamless("Seamless (no edge or ripple)", Range(0, 1)) = 0
        [HideInInspector] _PulseStart("Pulse Start", Float) = -100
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
            #include "Assets/Art/Shaders/LabCommon.hlsl"

            TEXTURE2D(_BaseMap);
            SAMPLER(sampler_BaseMap);

            CBUFFER_START(UnityPerMaterial)
                half4 _EdgeColor;
                float _EdgeWidth;
                float _Seamless;
                float _PulseStart;
            CBUFFER_END

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float4 positionNDC : TEXCOORD0;
                float2 uv : TEXCOORD1;
            };

            Varyings Vert(float3 positionOS : POSITION, float2 uv : TEXCOORD0)
            {
                VertexPositionInputs positions = GetVertexPositionInputs(positionOS);
                Varyings output;
                output.positionCS = positions.positionCS;
                output.positionNDC = positions.positionNDC;
                output.uv = uv;
                return output;
            }

            half4 Frag(Varyings input) : SV_Target
            {
                float2 screen = input.positionNDC.xy / input.positionNDC.w;

                // A short ring ripple after something crosses. Silent otherwise, so the view stays pixel exact.
                float age = _Time.y - _PulseStart;
                float strength = saturate(1 - age / 0.6) * step(0, age) * (1 - _Seamless);
                float2 centred = input.uv - 0.5;
                float radius = length(centred);
                float ring = sin((radius - age * 1.4) * 42) * exp(-abs(radius - age * 1.1) * 9);
                screen += normalize(centred + 1e-5) * ring * strength * 0.012;

                half3 color = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, screen).rgb;

                float2 border = min(input.uv, 1 - input.uv);
                float edge = min(border.x, border.y);
                float shimmer = 0.65 + 0.35 * ValueNoise(input.uv * 14 + _Time.y * float2(0.7, -1.1));
                float glow = pow(saturate(1 - edge / max(_EdgeWidth, 1e-4)), 2) * shimmer * (1 - _Seamless);
                color += _EdgeColor.rgb * (glow + max(ring, 0) * strength * 0.35);
                return half4(color, 1);
            }
            ENDHLSL
        }
    }
}
