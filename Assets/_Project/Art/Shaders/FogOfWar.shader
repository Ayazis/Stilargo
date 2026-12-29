// Full-screen fog of war. Runs after post processing, so auto exposure can't brighten the fog back up, and it covers
// every surface (ground, roofs, water, units) because it works from the depth buffer instead of projecting onto materials.
// The second pass softens the fog cells once per refresh (SoftFogMap.cs): a tent-weighted average over the softness radius, so cell edges blend instead
// of showing steps. Each pixel fades from the previous fog state to the newest one, so revealed ground glides between refreshes.
Shader "Stilargo/FogOfWar"
{
    Properties
    {
        _FogMap("Fog Map", 2D) = "black" {}
        _InteriorFog("Cutaway Fog", 2D) = "black" {}
        _PreviousInteriorFog("Previous Cutaway Fog", 2D) = "black" {}
        _InteriorBounds("Cutaway Origin and Size", Vector) = (0, 0, 0, 0)
        _InteriorFog2("Second Cutaway Fog", 2D) = "black" {}
        _PreviousInteriorFog2("Previous Second Cutaway Fog", 2D) = "black" {}
        _InteriorBounds2("Second Cutaway Origin and Size", Vector) = (0, 0, 0, 0)
        _PreviousFogMap("Previous Fog Map", 2D) = "black" {}
        _FogBlend("Blend From Previous (0-1)", Range(0, 1)) = 1
        _EdgeSoftnessMetres("Edge Softness (m)", Float) = 1.5
        _FogMapWorldSize("Fog Map World Size (m)", Vector) = (1, 1, 0, 0)
        _OutsideColor("Outside Map Color", Color) = (0.02, 0.02, 0.025, 1)
        _SkyColor("Sky Cover Color", Color) = (0.02, 0.02, 0.025, 1)
    }

    HLSLINCLUDE

    #pragma vertex Vert
    #pragma target 4.5
    #pragma only_renderers d3d11 vulkan metal

    #include "Packages/com.unity.render-pipelines.high-definition/Runtime/RenderPipeline/RenderPass/CustomPass/CustomPassCommon.hlsl"

    TEXTURE2D(_FogCells);
    TEXTURE2D(_FogMap);
    TEXTURE2D(_InteriorFog);
    TEXTURE2D(_PreviousInteriorFog);
    float4 _InteriorBounds;
    TEXTURE2D(_InteriorFog2);
    TEXTURE2D(_PreviousInteriorFog2);
    float4 _InteriorBounds2;
    TEXTURE2D(_PreviousFogMap);
    SAMPLER(sampler_FogMap);
    float4 _FogMapWorldSize;
    float4 _OutsideColor;
    float4 _SkyColor;
    float _FogBlend;
    float _EdgeSoftnessMetres;

    // How far above the horizon the sky comes out of the dark, as the height of the line of sight (about 3 degrees).
    #define SKY_FADE_HEIGHT 0.05

    // As in SoftFogMap.cs.
    #define SOFT_TEXELS_PER_CELL 2.0

    #define SOFT_TAPS_PER_AXIS 5
    #define SOFT_WEIGHT_SUM 81.0

    // Tent weights across one axis; the 2D weight is their product, so the blur has no visible rings or direction.
    static const float SoftWeights[SOFT_TAPS_PER_AXIS] = { 1, 2, 3, 2, 1 };

    // The taps cover the full softness radius in both directions, spaced a half radius apart. Each tap is bilinear, so
    // the kernel spans several fog cells and the stair steps of the mask average out.
    float4 SampleSoft(TEXTURE2D_PARAM(fogMap, fogSampler), float2 uv, float2 radiusUv)
    {
        float4 sum = 0;
        float2 stepUv = radiusUv / ((SOFT_TAPS_PER_AXIS - 1) / 2);
        [unroll]
        for (int y = 0; y < SOFT_TAPS_PER_AXIS; y++)
        {
            [unroll]
            for (int x = 0; x < SOFT_TAPS_PER_AXIS; x++)
            {
                float2 offset = float2(x - 2, y - 2) * stepUv;
                sum += SAMPLE_TEXTURE2D_LOD(fogMap, fogSampler, uv + offset, 0) * (SoftWeights[x] * SoftWeights[y]);
            }
        }

        return sum / SOFT_WEIGHT_SUM;
    }

    // Bounds are a house's south-west corner and its size; a house shown whole has none.
    bool IsInsideCutaway(float2 positionXZ, float4 bounds)
    {
        float2 local = positionXZ - bounds.xy;
        return bounds.z > 0 && all(local >= 0) && all(local <= bounds.zw);
    }

    // The cutaway uploads a prefiltered mask for the current floor.
    float4 SampleCutaway(TEXTURE2D_PARAM(fogMap, fogSampler), TEXTURE2D(previousFogMap), float2 uv)
    {
        float4 interior = SAMPLE_TEXTURE2D_LOD(fogMap, fogSampler, uv, 0);
        if (_FogBlend < 1)
        {
            float4 previousInterior = SAMPLE_TEXTURE2D_LOD(previousFogMap, fogSampler, uv, 0);
            interior = lerp(previousInterior, interior, _FogBlend);
        }

        return interior;
    }

    float4 FullScreenPass(Varyings varyings) : SV_Target
    {
        UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(varyings);
        // This pass runs at output resolution, but with an upscaler the depth buffer holds only the smaller render
        // resolution in its corner. HDRP's own lookup scales the pixel down with the scale of the frame being drawn; a
        // script can't pass that in, because outside rendering no camera is selected and the scale always reads 1.
        float depth = CustomPassLoadCameraDepth(uint2(varyings.positionCS.xy));

        PositionInputs posInput = GetPositionInput(varyings.positionCS.xy, _ScreenSize.zw, depth, UNITY_MATRIX_I_VP, UNITY_MATRIX_V);

        // HDRP draws the sky on below the horizon too, as a pale plain; there it is land past the edge.
        if (depth == UNITY_RAW_FAR_CLIP_VALUE)
        {
            float height = normalize(posInput.positionWS).y;
            return lerp(_OutsideColor, _SkyColor, saturate(height / SKY_FADE_HEIGHT));
        }

        float3 positionWS = GetAbsolutePositionWS(posInput.positionWS);
        float2 uv = positionWS.xz / _FogMapWorldSize.xy;
        if (any(uv < 0) || any(uv > 1))
        {
            return _OutsideColor;
        }

        if (IsInsideCutaway(positionWS.xz, _InteriorBounds))
        {
            float2 interiorUv = (positionWS.xz - _InteriorBounds.xy) / _InteriorBounds.zw;
            return SampleCutaway(TEXTURE2D_ARGS(_InteriorFog, sampler_FogMap), _PreviousInteriorFog, interiorUv);
        }

        if (IsInsideCutaway(positionWS.xz, _InteriorBounds2))
        {
            float2 interiorUv = (positionWS.xz - _InteriorBounds2.xy) / _InteriorBounds2.zw;
            return SampleCutaway(TEXTURE2D_ARGS(_InteriorFog2, sampler_FogMap), _PreviousInteriorFog2, interiorUv);
        }

        float4 current = SAMPLE_TEXTURE2D_LOD(_FogMap, sampler_FogMap, uv, 0);
        float4 previous = SAMPLE_TEXTURE2D_LOD(_PreviousFogMap, sampler_FogMap, uv, 0);
        float4 fog = lerp(previous, current, saturate(_FogBlend));

        // The land sinks into the dark over its last stretch; cut off at the edge it would show steps.
        float2 toEdge = min(positionWS.xz, _FogMapWorldSize.xy - positionWS.xz);
        return lerp(_OutsideColor, fog, saturate(min(toEdge.x, toEdge.y) / max(_EdgeSoftnessMetres, 0.01)));
    }

    // The target covers the map corner to corner; its size comes from the cells it is made of.
    float4 SoftenCells(Varyings varyings) : SV_Target
    {
        float2 cells;
        _FogCells.GetDimensions(cells.x, cells.y);
        float2 uv = varyings.positionCS.xy / (cells * SOFT_TEXELS_PER_CELL);
        return SampleSoft(TEXTURE2D_ARGS(_FogCells, s_linear_clamp_sampler), uv, _EdgeSoftnessMetres / _FogMapWorldSize.xy);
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

        Pass
        {
            Name "Soften"
            ZWrite Off
            ZTest Always
            Blend Off
            Cull Off

            HLSLPROGRAM
            #pragma fragment SoftenCells
            ENDHLSL
        }
    }
    Fallback Off
}
