// What a mutant can see, drawn faintly on the floor by SightConePass before the fog of war. The mesh is a flat fan around
// the mutant, already cut off by walls. It is stronger up to where the mutant would notice the nearest soldier, and
// fainter from there on.
Shader "Hidden/Stilargo/SightCone"
{
    HLSLINCLUDE

    #pragma target 4.5
    #pragma only_renderers d3d11 vulkan metal

    #include "Packages/com.unity.render-pipelines.high-definition/Runtime/RenderPipeline/RenderPass/CustomPass/CustomPassCommon.hlsl"

    // Set per cone with a property block.
    float4 _ConeColor;
    float _RangeMetres;
    float _NoticedMetres;

    // The same for every cone.
    float _UnnoticedShare;

    #define NOTICED_EDGE_METRES 0.25
    #define FAR_STRENGTH 0.55
    #define FEET_CLEAR_METRES 0.5

    // Things standing on the floor hide the cone; the slack keeps kerbs and rugs from doing so.
    #define DEPTH_SLACK_METRES 0.2
    #define DEPTH_FADE_METRES 0.15

    // Where the floor ends (a stairwell, or outside a window upstairs) the cone would hang in the air.
    #define HOVER_SLACK_METRES 0.6
    #define HOVER_FADE_METRES 0.4

    struct ConeAttributes
    {
        float3 positionWS : POSITION;
        float2 offset : TEXCOORD0;   // from the mutant, x and z
    };

    struct ConeVaryings
    {
        float4 positionCS : SV_POSITION;
        float3 ground : TEXCOORD0;   // offset from the mutant x, z and the depth
    };

    ConeVaryings ConeVert(ConeAttributes input)
    {
        ConeVaryings output;
        float3 positionRWS = GetCameraRelativePositionWS(input.positionWS);
        // Temporal anti-aliasing has already run, so its jitter would only make the edges shiver.
        output.positionCS = mul(UNITY_MATRIX_UNJITTERED_VP, float4(positionRWS, 1.0));
        output.ground = float3(input.offset, output.positionCS.w);
        return output;
    }

    float OnTheFloor(ConeVaryings input)
    {
        float depth = CustomPassLoadCameraDepth(uint2(input.positionCS.xy));
        float behindSurface = input.ground.z - LinearEyeDepth(depth, _ZBufferParams);
        float hidden = saturate((behindSurface - DEPTH_SLACK_METRES) / DEPTH_FADE_METRES);
        float hovering = saturate((-behindSurface - HOVER_SLACK_METRES) / HOVER_FADE_METRES);
        return (1.0 - hidden) * (1.0 - hovering);
    }

    float4 ConeFrag(ConeVaryings input) : SV_Target
    {
        float metres = length(input.ground.xy);
        float unnoticed = smoothstep(_NoticedMetres, _NoticedMetres + NOTICED_EDGE_METRES, metres);
        float strength = lerp(1.0, _UnnoticedShare, unnoticed);
        strength *= lerp(1.0, FAR_STRENGTH, saturate(metres / _RangeMetres));
        strength *= smoothstep(0.0, FEET_CLEAR_METRES, metres);
        return float4(_ConeColor.rgb, saturate(strength * _ConeColor.a * OnTheFloor(input)));
    }

    ENDHLSL

    SubShader
    {
        Tags { "RenderPipeline" = "HDRenderPipeline" }

        Pass
        {
            Name "Sight Cone"
            ZWrite Off
            ZTest Always
            Cull Off
            Blend SrcAlpha OneMinusSrcAlpha

            HLSLPROGRAM
            #pragma vertex ConeVert
            #pragma fragment ConeFrag
            ENDHLSL
        }
    }
    Fallback Off
}
