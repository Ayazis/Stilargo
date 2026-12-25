// What the simulation (Resources/WaterWaves.compute) says about the water at a place. Set per sheet by
// Gameplay/Water/WaveField; without waves (basic water) everything is flat.
#ifndef STILARGO_SIMULATED_WAVES_INCLUDED
#define STILARGO_SIMULATED_WAVES_INCLUDED

#include "Packages/com.unity.render-pipelines.core/ShaderLibrary/Filtering.hlsl"

TEXTURE2D(_WaveSurface);    // x: height, yz: slope along x and z, w: foam
TEXTURE2D(_WaveDrift);      // xy: how far the surface has been carried, z: hole in the duckweed
SAMPLER(sampler_WaveSurface);
float4 _WaveSurface_TexelSize;
float4 _WavePlace;          // xy: south-west corner of the water, zw: 1 / metres after which the cells repeat
float4 _WaveWindow;         // x: west end and y: length of the simulated stretch, z: 1 when there are waves, w: slope strength

struct Waves
{
    float height;
    float2 slope;
    float foam;
    float2 drift;
};

// The waves have died down before the ends of the simulated stretch; this only guards against what wraps round.
float WavesReach(float2 ground)
{
    float toEnd = min(ground.x - _WaveWindow.x, _WaveWindow.x + _WaveWindow.y - ground.x);
    return _WaveWindow.z * step(0.0, toEnd);
}

float WaveHeight(float2 ground)
{
    float2 uv = (ground - _WavePlace.xy) * _WavePlace.zw;
    return SAMPLE_TEXTURE2D_LOD(_WaveSurface, sampler_WaveSurface, uv, 0).x * WavesReach(ground);
}

// How far the duckweed is torn open (0-1).
float ClearingAt(float2 ground)
{
    float2 uv = (ground - _WavePlace.xy) * _WavePlace.zw;
    return SAMPLE_TEXTURE2D_LOD(_WaveDrift, sampler_WaveSurface, uv, 0).z * WavesReach(ground);
}

Waves WavesAt(float2 ground)
{
    Waves waves = (Waves)0;
    float reach = WavesReach(ground);
    if (reach <= 0.0)
    {
        return waves;
    }

    // Smooth over the cells, or the light would show them.
    float2 uv = (ground - _WavePlace.xy) * _WavePlace.zw;
    float4 surface = SampleTexture2DBicubic(TEXTURE2D_ARGS(_WaveSurface, sampler_WaveSurface), uv, _WaveSurface_TexelSize.zwxy, float2(1e6, 1.0), 0);
    float4 drift = SAMPLE_TEXTURE2D_LOD(_WaveDrift, sampler_WaveSurface, uv, 0);
    waves.height = surface.x;
    waves.slope = surface.yz * _WaveWindow.w;
    waves.foam = surface.w;
    waves.drift = drift.xy;
    return waves;
}

#endif
