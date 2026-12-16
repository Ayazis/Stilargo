// Full-screen fog of war. Runs after post processing, so auto exposure can't brighten the fog back up, and it covers
// every surface (ground, roofs, water, units) because it works from the depth buffer instead of projecting onto materials.
// Each pixel averages a small disc of the fog map, so cell edges blend instead of showing steps, and fades from the
// previous fog state to the newest one, so revealed ground glides between refreshes.
Shader "Stilargo/FogOfWar"
{
    Properties
    {
        _FogMap("Fog Map", 2D) = "black" {}
        _InteriorFog("Cutaway Fog", 2D) = "black" {}
        _InteriorBounds("Cutaway Origin and Size", Vector) = (0, 0, 0, 0)
        _PreviousFogMap("Previous Fog Map", 2D) = "black" {}
        _FogBlend("Blend From Previous (0-1)", Range(0, 1)) = 1
        _EdgeSoftnessMetres("Edge Softness (m)", Float) = 1
        _FogMapWorldSize("Fog Map World Size (m)", Vector) = (1, 1, 0, 0)
        _OutsideColor("Outside Map Color", Color) = (0.02, 0.02, 0.025, 1)
        _DepthScale("Depth Buffer Scale", Range(0.1, 1)) = 1
    }

    HLSLINCLUDE

    #pragma vertex Vert
    #pragma target 4.5
    #pragma only_renderers d3d11 vulkan metal

    #include "Packages/com.unity.render-pipelines.high-definition/Runtime/RenderPipeline/RenderPass/CustomPass/CustomPassCommon.hlsl"

    TEXTURE2D(_FogMap);
    TEXTURE2D(_InteriorFog);
    float4 _InteriorBounds;
    TEXTURE2D(_PreviousFogMap);
    SAMPLER(sampler_FogMap);
    float4 _FogMapWorldSize;
    float4 _OutsideColor;
    float _FogBlend;
    float _EdgeSoftnessMetres;
    float _DepthScale;

    #define SOFT_TAP_COUNT 8

    // Two rings of four, the inner one turned 45 degrees, as fractions of the softness radius.
    static const float2 SoftTaps[SOFT_TAP_COUNT] =
    {
        float2(1, 0), float2(0, 1), float2(-1, 0), float2(0, -1),
        float2(0.354, 0.354), float2(-0.354, 0.354), float2(-0.354, -0.354), float2(0.354, -0.354)
    };

    float4 SampleSoft(TEXTURE2D_PARAM(fogMap, fogSampler), float2 uv, float2 radiusUv)
    {
        float4 sum = SAMPLE_TEXTURE2D_LOD(fogMap, fogSampler, uv, 0);
        [unroll]
        for (int i = 0; i < SOFT_TAP_COUNT; i++)
        {
            sum += SAMPLE_TEXTURE2D_LOD(fogMap, fogSampler, uv + (SoftTaps[i] * radiusUv), 0);
        }

        return sum / (SOFT_TAP_COUNT + 1);
    }

    float4 FullScreenPass(Varyings varyings) : SV_Target
    {
        UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(varyings);
        // This pass runs at output resolution, but with an upscaler the depth buffer holds only the smaller render
        // resolution in its corner, so the pixel is scaled down to find its depth.
        float depth = LoadCameraDepth(uint2(varyings.positionCS.xy * _DepthScale));

        // Sky is not part of the map, so it is as dark as the land past the edge (clear while the fog is off).
        if (depth == UNITY_RAW_FAR_CLIP_VALUE)
        {
            return _OutsideColor;
        }

        PositionInputs posInput = GetPositionInput(varyings.positionCS.xy, _ScreenSize.zw, depth, UNITY_MATRIX_I_VP, UNITY_MATRIX_V);
        float3 positionWS = GetAbsolutePositionWS(posInput.positionWS);
        float2 uv = positionWS.xz / _FogMapWorldSize.xy;
        if (any(uv < 0) || any(uv > 1))
        {
            return _OutsideColor;
        }

        // The large outdoor blur would show rooms through the walls. Use the cutaway's finer cells here.
        float2 local = positionWS.xz - _InteriorBounds.xy;
        if (_InteriorBounds.z > 0 && all(local >= 0) && all(local <= _InteriorBounds.zw))
        {
            return SAMPLE_TEXTURE2D_LOD(_InteriorFog, sampler_FogMap, local / _InteriorBounds.zw, 0);
        }

        float2 radiusUv = _EdgeSoftnessMetres / _FogMapWorldSize.xy;
        float4 previous = SampleSoft(TEXTURE2D_ARGS(_PreviousFogMap, sampler_FogMap), uv, radiusUv);
        float4 current = SampleSoft(TEXTURE2D_ARGS(_FogMap, sampler_FogMap), uv, radiusUv);
        return lerp(previous, current, _FogBlend);
    }

    ENDHLSL

    SubShader
    {
        Tags { "RenderPipeline" = "HDRenderPipeline" }
        Pass
        {
            Name "Custom Pass 0"
            ZWrite Off
            ZTest Always
            Blend SrcAlpha OneMinusSrcAlpha
            Cull Off

            HLSLPROGRAM
            #pragma fragment FullScreenPass
            ENDHLSL
        }
    }
    Fallback Off
}
