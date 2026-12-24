// HDRP's layered ground, then puddles and grit by world position on top. Included by WeatheredGround.shader in place of
// LayeredLitData.hlsl, whose surface function is renamed so ours can call it.
#ifndef STILARGO_WEATHERED_GROUND_INCLUDED
#define STILARGO_WEATHERED_GROUND_INCLUDED

#define GetSurfaceAndBuiltinData GetPlainSurfaceAndBuiltinData
#include "Packages/com.unity.render-pipelines.high-definition/Runtime/Material/LayeredLit/LayeredLitData.hlsl"
#undef GetSurfaceAndBuiltinData
#include "WearNoise.hlsl"

void GetSurfaceAndBuiltinData(FragInputs input, float3 V, inout PositionInputs posInput, out SurfaceData surfaceData, out BuiltinData builtinData RAY_TRACING_OPTIONAL_PARAMETERS)
{
    GetPlainSurfaceAndBuiltinData(input, V, posInput, surfaceData, builtinData);
    float2 p = GetAbsolutePositionWS(input.positionRWS).xz;
    // Red, green and blue weigh paving, soil and grass over the cobbles (Gameplay/City/WornGround). Grass drinks the water.
    float grass = SAMPLE_TEXTURE2D(_LayerMaskMap, sampler_LayerMaskMap, input.texCoord0.xy).b;
    float pool = Puddle(WearVariation(p), surfaceData.ambientOcclusion) * saturate(1.0 - 2.0 * grass);
    float grit = lerp(0.82, 1.12, ValueNoise(p * 33.0));
    surfaceData.baseColor = saturate(surfaceData.baseColor * lerp(grit * _WearAmounts.w, grit, grass) * lerp(1.0, 0.62, pool));
    surfaceData.perceptualSmoothness = lerp(surfaceData.perceptualSmoothness, _WearAmounts.z, pool);
    surfaceData.normalWS = normalize(lerp(surfaceData.normalWS, input.tangentToWorld[2], pool * 0.9));
    surfaceData.specularOcclusion = lerp(surfaceData.specularOcclusion, 1.0, pool);
}

#endif
