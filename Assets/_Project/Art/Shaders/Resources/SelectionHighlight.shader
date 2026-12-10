// Pointer and selection highlight, drawn by SelectionHighlightPass before post processing.
// Pass 0 draws each highlighted object into the custom buffer: red = may get an outline (hovered), green = how white its
// flash is. It tests against the camera depth, so only the parts the camera sees are marked.
// Pass 1 runs full screen: pixels next to a red mark get the white outline, marked pixels get their flash.
Shader "Hidden/Stilargo/SelectionHighlight"
{
    HLSLINCLUDE

    #pragma target 4.5
    #pragma only_renderers d3d11 vulkan metal

    #include "Packages/com.unity.render-pipelines.high-definition/Runtime/RenderPipeline/RenderPass/CustomPass/CustomPassCommon.hlsl"

    // Set per object with the command buffer, so they must not be material properties.
    float _HighlightOutline;
    float _HighlightFill;

    TEXTURE2D_X(_HighlightMask);
    float _OutlineWidthPixels;
    float _OutlineOpacity;
    float _HighlightBrightness;

    #define RING_TAPS 12

    struct MaskAttributes
    {
        float3 positionOS : POSITION;
    };

    struct MaskVaryings
    {
        float4 positionCS : SV_POSITION;
    };

    MaskVaryings MaskVert(MaskAttributes input)
    {
        MaskVaryings output;
        float3 positionRWS = TransformObjectToWorld(input.positionOS);
        output.positionCS = TransformWorldToHClip(positionRWS);
        return output;
    }

    float4 MaskFrag(MaskVaryings input) : SV_Target
    {
        return float4(_HighlightOutline, _HighlightFill, 0, 1);
    }

    float4 LoadMask(int2 pixel)
    {
        int2 clamped = clamp(pixel, int2(0, 0), int2(_ScreenSize.xy) - 1);
        return LOAD_TEXTURE2D_X(_HighlightMask, clamped);
    }

    // The strongest outline mark on two rings around the pixel: the outer one at the full width, the inner at half.
    float OutlineAround(int2 pixel)
    {
        float edge = 0;
        [unroll]
        for (int i = 0; i < RING_TAPS; i++)
        {
            float angle = (TWO_PI * i) / RING_TAPS;
            float2 direction = float2(cos(angle), sin(angle));
            edge = max(edge, LoadMask(pixel + int2(round(direction * _OutlineWidthPixels))).r);
            edge = max(edge, LoadMask(pixel + int2(round(direction * _OutlineWidthPixels * 0.5))).r);
        }

        return edge;
    }

    float4 OutlineFrag(Varyings varyings) : SV_Target
    {
        UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(varyings);
        int2 pixel = int2(varyings.positionCS.xy);
        float3 white = _HighlightBrightness.xxx;
        float4 mask = LoadMask(pixel);
        if (mask.a > 0)
        {
            return float4(white, mask.g);
        }

        return float4(white, OutlineAround(pixel) * _OutlineOpacity);
    }

    ENDHLSL

    SubShader
    {
        Tags { "RenderPipeline" = "HDRenderPipeline" }

        Pass
        {
            Name "Highlight Mask"
            ZWrite Off
            ZTest LEqual
            Offset -1, -1
            Cull Back
            BlendOp Max
            Blend One One

            HLSLPROGRAM
            #pragma vertex MaskVert
            #pragma fragment MaskFrag
            ENDHLSL
        }

        Pass
        {
            Name "Highlight Outline"
            ZWrite Off
            ZTest Always
            Cull Off
            Blend SrcAlpha OneMinusSrcAlpha

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment OutlineFrag
            ENDHLSL
        }
    }
    Fallback Off
}
