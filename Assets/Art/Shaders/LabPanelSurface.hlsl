#ifndef IMPOSSIBLE_SPACES_PANEL_INCLUDED
#define IMPOSSIBLE_SPACES_PANEL_INCLUDED

#include "LabCommon.hlsl"

CBUFFER_START(UnityPerMaterial)
    half4 _BaseColor;
    half4 _SeamColor;
    half4 _AccentColor;
    float4 _PanelSize;
    float _SeamWidth;
    float _Bevel;
    float _Smoothness;
    float _Metallic;
    float _Variation;
    float _AccentHeight;
    float _Bolts;
CBUFFER_END

struct PanelSample
{
    half3 albedo;
    half3 emission;
    float3 normalWS;
    half smoothness;
    half metallic;
    half occlusion;
};

// World-space panelling: one material skins every stretched cube with no UVs and no textures.
PanelSample SamplePanel(float3 positionWS, float3 normalWS)
{
    float3 n = normalize(normalWS);
    float3 a = abs(n);
    float2 p;
    float3 tangent, bitangent;
    if (a.y >= a.x && a.y >= a.z)
    {
        p = positionWS.xz;
        tangent = float3(1, 0, 0);
        bitangent = float3(0, 0, 1);
    }
    else if (a.x >= a.z)
    {
        p = positionWS.zy;
        tangent = float3(0, 0, 1);
        bitangent = float3(0, 1, 0);
    }
    else
    {
        p = positionWS.xy;
        tangent = float3(1, 0, 0);
        bitangent = float3(0, 1, 0);
    }

    float2 size = max(_PanelSize.xy, 0.05);
    float2 cell = floor(p / size);
    float2 offset = (frac(p / size - 0.5) - 0.5) * size; // signed metres to the nearest seam
    float2 distanceToSeam = abs(offset);
    float2 aa = max(fwidth(p), 1e-4);
    float2 seam2 = 1 - smoothstep(_SeamWidth * 0.5, _SeamWidth * 0.5 + aa, distanceToSeam);
    float seam = max(seam2.x, seam2.y);

    // Bevelled groove: tilt the normal into the seam, fading out when it becomes sub-pixel.
    float2 groove = saturate(1 - distanceToSeam / (_SeamWidth * 0.5 + _Bevel));
    float2 slope = -sign(offset) * groove * saturate(1 - aa / (_Bevel * 2 + 1e-4));

    float id = Hash21(cell + 17.3);
    float grime = ValueNoise(p * 1.7) * 0.6 + ValueNoise(p * 7.3) * 0.4;

    float2 inCell = (frac(p / size) * size);
    float2 corner = min(inCell, size - inCell) - 0.09;
    float bolt = _Bolts * (1 - smoothstep(0.014, 0.014 + max(aa.x, aa.y), length(corner)));

    PanelSample s;
    s.albedo = _BaseColor.rgb * (1 + (id - 0.5) * _Variation) * (0.95 + grime * 0.1);
    s.albedo = lerp(s.albedo, _SeamColor.rgb, saturate(seam + bolt * 0.7));
    s.normalWS = normalize(n + (tangent * slope.x + bitangent * slope.y) * 0.6);
    s.smoothness = saturate(_Smoothness + (id - 0.5) * 0.12 - grime * 0.08 - seam * 0.3);
    s.metallic = _Metallic;
    s.occlusion = 1 - max(groove.x, groove.y) * 0.25;

    // A single light line at a chosen height on walls.
    float wall = step(a.y, 0.5);
    float lineMask = 1 - smoothstep(0.012, 0.012 + aa.y, abs(positionWS.y - _AccentHeight));
    s.emission = _AccentColor.rgb * lineMask * wall;
    return s;
}

#endif
