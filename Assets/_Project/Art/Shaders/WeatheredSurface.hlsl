// HDRP's own surface, then wear by world position on top. Included by Weathered.shader in place of LitData.hlsl, whose
// surface function is renamed so ours can call it. The patterns follow Tools/ThreePreview/materials.js and canal.js.
#ifndef STILARGO_WEATHERED_SURFACE_INCLUDED
#define STILARGO_WEATHERED_SURFACE_INCLUDED

#define GetSurfaceAndBuiltinData GetPlainSurfaceAndBuiltinData
#include "Packages/com.unity.render-pipelines.high-definition/Runtime/Material/Lit/LitData.hlsl"
#undef GetSurfaceAndBuiltinData

#include "WearNoise.hlsl"
#if defined(_WEAR_WATER)
#include "SimulatedWaves.hlsl"
#endif

// Light the scene's lighting sets, in nits; black by day (Gameplay/Rendering/EveningVolume).
float4 _LampGlow;
float4 _WindowGlow;    // a lit window at its brightest

// A stretch of water (Gameplay/Rendering/WaterMirror).
float4 _CanalBand;     // x: middle, y: half its width, z: reach of the shallows, all across the water in metres; w: duckweed (0-1)
float2 _WaterEnds;     // x: west and y: east end in metres
float _SkyContrast;    // how much brighter the sky is low down than overhead
float _MirrorShare;    // how much of the mirrored light comes back
float _RippleShare;    // how far ripples bend it
float _WearTime;       // seconds
TEXTURE2D(_MirrorMap);
TEXTURE2D(_DuckweedMap);   // rafts with holes in alpha (Gameplay/Composition/Overgrowth)

// Silt and weed show through where the canal is shallow.
static const float3 ShallowWater = float3(0.13, 0.165, 0.07);

// Slope of one travelling wave; waves finer than a pixel fade out instead of shimmering.
float2 WaveSlope(float2 p, float2 direction, float k, float t)
{
    float phase = k * dot(p, direction) + t * sqrt(k * 9.81);
    return direction * (cos(phase) + 0.19 * cos(2.0 * phase)) * (1.0 - smoothstep(1.6, 6.2, fwidth(phase)));
}

// Five taps, spread by blur (screen heights); lamps are capped so that single pixels don't sparkle.
// Takes the red out of the paving scan, which lamplight brings up.
static const float3 StreetTint = float3(0.9, 1.0, 1.1);

float3 Reflected(float2 screenUv, float2 blur)
{
    const float2 taps[5] = { float2(0, 0), float2(1, 1), float2(-1, -1), float2(-1, 1), float2(1, -1) };
    float3 sum = 0;
    for (int i = 0; i < 5; i++)
    {
        float2 uv = clamp(float2(screenUv.x, 1.0 - screenUv.y) + taps[i] * blur, 0.001, 0.999);
        sum += min(SAMPLE_TEXTURE2D_LOD(_MirrorMap, s_linear_clamp_sampler, uv, 0).rgb, 60000.0) * (i == 0 ? 0.4 : 0.15);
    }

    return sum * _MirrorShare;
}

// The sky is darkest overhead and brightest low down. The mirror's picture ends at the edge of the screen, so what a
// tilted patch of water catches from beyond it is estimated: the light from where it reflects, against calm water's.
// This is what makes waves show from above.
float SkyAt(float3 direction)
{
    float low = 1.0 - saturate(direction.y);
    return 1.0 + _SkyContrast * low * low;
}

float SkyCaughtBy(float3 normal, float3 V)
{
    float3 calm = float3(-V.x, V.y, -V.z);
    return clamp(SkyAt(reflect(-V, normal)) / SkyAt(calm), 0.35, 4.0);
}

void ApplyWear(FragInputs input, float3 V, float2 screenUv, float3 site, inout SurfaceData surface, inout BuiltinData builtin)
{
    float2 p = site.xz + site.y * float2(0.78, 0.97);
    float variation = WearVariation(p);
    float streak = ValueNoise(p * 0.22 + float2(site.x + site.z, 0.0) * 4.0);
    float3 albedo = surface.baseColor * lerp(0.74, 1.21, variation);

#if defined(_WEAR_FOOT)
    float damp = 1.0 - smoothstep(-0.2, 1.12, site.y + variation * 1.3 - 0.76);
    albedo *= lerp(1.0, float3(0.39, 0.42, 0.3), damp * (0.6 + 0.4 * streak) * _WearAmounts.x);
    albedo *= 0.93 + 0.12 * streak;
#elif defined(_WEAR_QUAY)
    float waterline = 1.0 - smoothstep(-1.11, -0.5, site.y + 0.54 * variation - 0.32);
    float lichen = smoothstep(0.57, 0.74, variation * 0.57 + streak * 0.32 + 0.14 * ValueNoise(p * 30.0));
    albedo *= lerp(1.0, float3(0.28, 0.39, 0.27), waterline * _WearAmounts.x);
    albedo *= lerp(1.0, float3(0.44, 0.55, 0.31), lichen * _WearAmounts.x);
    albedo *= 0.89 + 0.18 * ValueNoise(p * 51.0);
    surface.perceptualSmoothness = lerp(surface.perceptualSmoothness, 0.76, waterline);
    // The wet band faces the opposite wall, not the open sky HDRP would mirror in it.
    surface.specularOcclusion *= lerp(1.0, 0.1, waterline);
#elif defined(_WEAR_STREET)
    float pool = Puddle(variation, surface.ambientOcclusion);
    albedo *= lerp(0.74, 1.19, ValueNoise(p * 33.0)) * _WearAmounts.w * StreetTint;
    albedo *= lerp(1.0, 0.62, pool);
    surface.perceptualSmoothness = lerp(0.3, _WearAmounts.z, pool);
    surface.normalWS = normalize(lerp(surface.normalWS, input.tangentToWorld[2], pool * 0.9));
    // Puddles show the drawn mirror instead of HDRP's guess at the sky.
    surface.specularOcclusion *= lerp(0.3, 0.0, pool);
    float grazing = 0.16 + 0.7 * pow(1.0 - saturate(V.y), 3.0);
    builtin.emissiveColor += Reflected(screenUv, float2(0.0008, 0.0014)) * grazing * pool * (abs(site.y) < 0.06 ? 1.0 : 0.0);
#elif defined(_WEAR_WATER)
    // What the simulation adds to the wind's ripples below; site.x runs west, the simulation east.
    float2 ground = float2(-site.x, site.z);
    Waves waves = WavesAt(ground);
    float2 w = site.xz;
    float t = _WearTime * 0.34;
    float2 swell = WaveSlope(w, float2(0.89, 0.46), 4.3, t) * 0.016 + WaveSlope(w, float2(0.65, -0.76), 6.2, t) * 0.013;
    w += 2.8 * swell;
    float2 ripples = WaveSlope(w, float2(0.31, 0.95), 13.1, t) * 0.021 + WaveSlope(w, float2(-0.61, 0.79), 17.3, t) * 0.017
        + WaveSlope(w, float2(0.87, 0.49), 28.9, t) * 0.015 + WaveSlope(w, float2(0.27, -0.96), 43.4, t) * 0.013
        + WaveSlope(w, float2(0.86, -0.51), 64.6, t) * 0.011;
    float2 drift = float2(_WearTime * 0.25, _WearTime * 0.08);
    // Wind reaches the water in broad patches: ruffled ones look dull, calm ones between them mirror.
    float ruffle = smoothstep(0.38, 0.62, ValueNoise(site.xz * float2(0.045, 0.09) + drift * 0.12) * 0.65
        + ValueNoise(site.xz * float2(0.13, 0.27) - drift * 0.2) * 0.35);
    float2 slope = (swell + 0.78 * ripples) * _RippleShare * lerp(0.45, 1.35, ruffle);
    float toBank = min(_CanalBand.y - abs(site.z - _CanalBand.x), min(ground.x - _WaterEnds.x, _WaterEnds.y - ground.x));
    float shade = lerp(0.6, 1.0, smoothstep(0.0, 2.8, toBank));
    float shallow = 1.0 - smoothstep(0.0, _CanalBand.z, toBank + (ValueNoise(site.xz * 0.3) - 0.5) * _CanalBand.z);
    albedo = lerp(surface.baseColor, ShallowWater, shallow);
    float3 normal = normalize(float3(-slope.x - waves.slope.x, 1.0, slope.y - waves.slope.y));
    surface.normalWS = normal;
    surface.specularOcclusion = 0.0;
    // Ripples shift the reflection sideways and, seen from low down, mostly up and down.
    float distanceToEye = LinearEyeDepth(input.positionSS.z, _ZBufferParams);
    float3 tilt = mul((float3x3)UNITY_MATRIX_V, float3(normal.x, 0.0, normal.z));
    float2 shift = float2(tilt.x, tilt.y + normal.z * 0.45 - normal.x * 0.3) * 0.24 * min(1.0, 18.0 / distanceToEye);
    float3 mirrored = Reflected(screenUv + float2(shift.x, -shift.y), float2(0.0006, 0.0012));
    float fresnel = 0.17 + 0.79 * pow(1.0 - saturate(dot(V, normal)), 2.7);
    // What is not mirrored is the water's own colour, lit like any surface.
    // From high up an even sky reflects as one flat colour, so drifting breaths of wind lighten and darken it a little.
    // Noise, not the waves above: their few directions add up to a woven pattern when shaded.
    float breath = ValueNoise(site.xz * float2(0.16, 0.34) + drift * 0.3) * 0.45
        + ValueNoise(site.xz * float2(0.9, 2.1) + drift) * 0.3 + ValueNoise(site.xz * float2(3.1, 6.7) - drift) * 0.25;
    // The fixed ripples count for little here: strongly lit, their few directions show as stripes.
    float2 facet = 0.3 * slope;
    float caught = SkyCaughtBy(normalize(float3(-facet.x - waves.slope.x, 1.0, facet.y - waves.slope.y)), V);
    float light = lerp(0.72, 1.3, breath) * lerp(1.15, 0.8, ruffle) * caught;
    albedo *= shade * (1.0 - fresnel) * light;
    // An old canal is murky: it gives the evening sky back greyer than it is, and less of it over the shallows.
    // Low down the sky is greyer than the blue overhead, so the brightest facets are the greyest.
    float blue = lerp(0.68, 0.3, saturate((caught - 1.0) * 0.6));
    mirrored = lerp(dot(mirrored, float3(0.2126, 0.7152, 0.0722)), mirrored, blue);
    builtin.emissiveColor = mirrored * float3(0.82, 0.95, 0.9) * fresnel * light * lerp(1.0, 0.55, shallow);

    // Duckweed: rafts that lie along the banks and drift in the open, too slow to see. Noise frays their edges and tears
    // the holes; the photo only gives colour, from two layers turned against each other, or its repeat shows from above.
    // Passing waves carry them to and fro, and what drops in or sails through tears a hole that slowly closes.
    float2 weed = site.xz + float2(waves.drift.x, -waves.drift.y);
    float raft = ValueNoise(weed * 0.11 + drift * 0.01) * 0.5 + ValueNoise(weed * 0.43) * 0.24
        + ValueNoise(weed * 1.7) * 0.15 + ValueNoise(weed * 5.3) * 0.11 + shallow * 0.2;
    // The hole is looked up a little to the side, by noise, so it frays instead of showing the shape of what tore it.
    float2 fray = float2(ValueNoise(weed * 1.9), ValueNoise(weed * 1.9 + 31.0)) + 0.5 * float2(ValueNoise(weed * 6.1), ValueNoise(weed * 6.1 + 17.0)) - 0.75;
    // Steep water pulls the mat apart.
    raft -= ClearingAt(ground + fray * 0.55) * 0.6 + saturate(length(waves.slope) - 0.06) * 0.35;
    float cover = smoothstep(0.94 - _CanalBand.w, 0.99 - _CanalBand.w, raft);
    float2 turned = float2(dot(weed, float2(0.8, 0.6)), dot(weed, float2(-0.6, 0.8)));
    float3 fronds = lerp(SAMPLE_TEXTURE2D(_DuckweedMap, s_trilinear_repeat_sampler, weed / 1.7).rgb,
        SAMPLE_TEXTURE2D(_DuckweedMap, s_trilinear_repeat_sampler, turned / 2.9).rgb, ValueNoise(weed * 0.9));
    // Yellower and brighter than the photo, which was taken in the shade.
    // Wet leaves catch the sky like the water does, only softer, so waves run on through them.
    float3 matNormal = normalize(float3(-waves.slope.x, 1.0, -waves.slope.y));
    float sheen = lerp(1.0, SkyCaughtBy(matNormal, V), 0.75);
    albedo = lerp(albedo, fronds * float3(2.1, 1.75, 0.9) * lerp(0.8, 1.25, ValueNoise(site.xz * 0.8)) * sheen, cover);
    builtin.emissiveColor *= 1.0 - cover;
    surface.normalWS = normalize(lerp(normal, matNormal, cover));
    surface.perceptualSmoothness = lerp(surface.perceptualSmoothness, 0.35, cover);

    // Foam: bubbles that thin out from their edges, so it breaks up instead of fading like paint.
    float bubbles = ValueNoise(weed * 9.0) * 0.5 + ValueNoise(weed * 23.0) * 0.3 + ValueNoise(weed * 51.0) * 0.2;
    float foam = smoothstep(0.0, 0.35, waves.foam - bubbles * 0.85) * 0.85;
    albedo = lerp(albedo, float3(0.62, 0.66, 0.64), foam);
    builtin.emissiveColor *= 1.0 - foam;
    surface.perceptualSmoothness = lerp(surface.perceptualSmoothness, 0.3, foam);
#elif defined(_WEAR_WINDOW)
    albedo = surface.baseColor;
    float2 room = float2(floor((site.x + 1.0) / 2.0), floor(site.y / 3.0) + sign(site.z) * 12.0);
    float lit = smoothstep(0.54, 0.77, Hash21(room)) * (0.4 + 0.6 * ValueNoise(site.xy * 6.0));
    builtin.emissiveColor = _WindowGlow.rgb * lit;
#elif defined(_WEAR_LAMP)
    albedo = surface.baseColor;
    builtin.emissiveColor = _LampGlow.rgb;
#elif defined(_WEAR_GRASS)
    albedo = input.color.rgb;
#endif

    surface.baseColor = saturate(albedo);
}

#if defined(_WEAR_WATER)
// Lifts the sheet onto the waves. Its mesh lies flat and unscaled, so its own y is up.
AttributesMesh ApplyMeshModification(AttributesMesh input, float3 timeParameters)
{
    input.positionOS.y += WaveHeight(GetAbsolutePositionWS(TransformObjectToWorld(input.positionOS)).xz);
    return input;
}
#endif

void GetSurfaceAndBuiltinData(FragInputs input, float3 V, inout PositionInputs posInput, out SurfaceData surfaceData, out BuiltinData builtinData RAY_TRACING_OPTIONAL_PARAMETERS)
{
    GetPlainSurfaceAndBuiltinData(input, V, posInput, surfaceData, builtinData);
    // Three.js space, so the patterns fall where the reference has them.
    float3 site = GetAbsolutePositionWS(input.positionRWS) * float3(-1.0, 1.0, 1.0);
    ApplyWear(input, V, posInput.positionNDC, site, surfaceData, builtinData);
}

#endif
