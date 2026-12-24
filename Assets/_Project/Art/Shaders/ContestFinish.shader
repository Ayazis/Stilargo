// The look contest's last touch, after post processing: the start house's fog of war and the light colour grade of
// Tools/ThreePreview/finish.js. Two passes: a pass can't read the buffer it draws to, so the first writes display (sRGB)
// values to HDRP's custom buffer, where eight bits are enough for the darks, and the second copies them back.
Shader "Stilargo/ContestFinish"
{
    Properties
    {
        _SightMap("Sight Map (0 unseen, 1 in sight)", 2D) = "white" {}
        _SightArea("Sight Map Origin and Size (m)", Vector) = (0, 0, 1, 1)
        _IsSightLimited("Sight Limited (0-1)", Float) = 0
        _GradeStrength("Grade Strength", Range(0, 1)) = 1
    }

    HLSLINCLUDE

    #pragma vertex Vert
    #pragma target 4.5
    #pragma only_renderers d3d11 vulkan metal

    #include "Packages/com.unity.render-pipelines.high-definition/Runtime/RenderPipeline/RenderPass/CustomPass/CustomPassCommon.hlsl"

    TEXTURE2D(_SightMap);
    float4 _SightArea;
    float _IsSightLimited;
    float _GradeStrength;

    static const float3 Unseen = float3(0.012, 0.017, 0.019);

    float3 Grade(float3 rgb)
    {
        float value = dot(rgb, float3(0.2126, 0.7152, 0.0722));
        float3 tint = lerp(float3(-0.007, 0.003, 0.014), float3(0.014, 0.006, -0.012), smoothstep(0.2, 0.8, value));
        return (rgb - 0.41) * 1.045 + 0.41 + tint;
    }

    float4 Finish(Varyings varyings) : SV_Target
    {
        UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(varyings);
        // The buffer is linear here, while the reference grades display values.
        float3 rgb = LinearToSRGB(saturate(CustomPassLoadCameraColor(varyings.positionCS.xy, 0)));
        rgb = lerp(rgb, saturate(Grade(rgb)), _GradeStrength);
        if (_IsSightLimited > 0.0)
        {
            float depth = LoadCameraDepth(varyings.positionCS.xy);
            PositionInputs posInput = GetPositionInput(varyings.positionCS.xy, _ScreenSize.zw, depth, UNITY_MATRIX_I_VP, UNITY_MATRIX_V);
            float2 cell = (GetAbsolutePositionWS(posInput.positionWS).xz * float2(-1.0, 1.0) - _SightArea.xy) / _SightArea.zw;
            bool isOnMap = depth != UNITY_RAW_FAR_CLIP_VALUE && all(cell > 0.0) && all(cell < 1.0);
            float sight = isOnMap ? SAMPLE_TEXTURE2D_LOD(_SightMap, s_linear_clamp_sampler, cell, 0).r : 0.0;
            float grey = dot(rgb, float3(0.2126, 0.7152, 0.0722));
            float3 remembered = lerp(grey.xxx, rgb, smoothstep(0.35, 1.0, sight));
            rgb = lerp(Unseen, remembered, smoothstep(0.0, 1.0, sight));
        }

        return float4(rgb, 1.0);
    }

    float4 CopyBack(Varyings varyings) : SV_Target
    {
        UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(varyings);
        return float4(SRGBToLinear(CustomPassLoadCustomColor(varyings.positionCS.xy).rgb), 1.0);
    }

    ENDHLSL

    SubShader
    {
        Tags { "RenderPipeline" = "HDRenderPipeline" }
        Pass
        {
            Name "Finish"
            ZWrite Off
            ZTest Always
            Blend Off
            Cull Off

            HLSLPROGRAM
            #pragma fragment Finish
            ENDHLSL
        }

        Pass
        {
            Name "CopyBack"
            ZWrite Off
            ZTest Always
            Blend Off
            Cull Off

            HLSLPROGRAM
            #pragma fragment CopyBack
            ENDHLSL
        }
    }
    Fallback Off
}
