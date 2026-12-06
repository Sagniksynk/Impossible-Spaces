#ifndef IMPOSSIBLE_SPACES_COMMON_INCLUDED
#define IMPOSSIBLE_SPACES_COMMON_INCLUDED

// Fog from view depth, not clip z: portal cameras use an oblique projection that distorts clip z.
float ViewFogFactor(float3 positionWS)
{
    float viewZ = -TransformWorldToView(positionWS).z;
    return ComputeFogFactorZ0ToFar(max(viewZ - _ProjectionParams.y, 0));
}

float Hash21(float2 p)
{
    p = frac(p * float2(123.34, 456.21));
    p += dot(p, p + 45.32);
    return frac(p.x * p.y);
}

float ValueNoise(float2 p)
{
    float2 i = floor(p);
    float2 f = frac(p);
    f = f * f * (3 - 2 * f);
    return lerp(lerp(Hash21(i), Hash21(i + float2(1, 0)), f.x),
                lerp(Hash21(i + float2(0, 1)), Hash21(i + 1), f.x), f.y);
}

#endif
