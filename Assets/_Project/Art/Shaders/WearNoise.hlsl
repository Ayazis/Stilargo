// Blotches by world position, shared by the wear shaders (WeatheredSurface.hlsl, WeatheredGround.hlsl).
#ifndef STILARGO_WEAR_NOISE_INCLUDED
#define STILARGO_WEAR_NOISE_INCLUDED

// Set from SurfaceWear.json (Gameplay/Rendering/SurfaceWearView); zero, so no wear, until then.
float4 _WearAmounts;   // x: damp and moss, y: puddle share, z: puddle smoothness, w: paving brightness

float Hash21(float2 p)
{
    float3 a = frac(p.xyx * float3(0.1031, 0.1030, 0.0973));
    a += dot(a, a.yzx + 33.33);
    return frac((a.x + a.y) * a.z);
}

float ValueNoise(float2 p)
{
    float2 i = floor(p);
    float2 f = frac(p);
    f = f * f * (3.0 - 2.0 * f);
    return lerp(lerp(Hash21(i), Hash21(i + float2(1, 0)), f.x), lerp(Hash21(i + float2(0, 1)), Hash21(i + 1.0), f.x), f.y);
}

// Broad patches with finer ones in them, 0 to 1.
float WearVariation(float2 p)
{
    return ValueNoise(p * 0.35) * 0.52 + ValueNoise(p * 1.6) * 0.32 + ValueNoise(p * 6.6) * 0.16;
}

// Where water stands: the low patches, and first in the joints, which the scan's occlusion marks.
float Puddle(float variation, float occlusion)
{
    return smoothstep(0.565, 0.641, variation + (0.92 - occlusion) * 0.12 + _WearAmounts.y);
}

#endif
