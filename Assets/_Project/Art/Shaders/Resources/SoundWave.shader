// A sound running over the floor, drawn by SoundWavePass over the fog of war. The source sends out thin wave lines for as
// long as it is heard, each as strong as the sound was at that moment. Every cell of the mesh knows the point the sound
// spread from there: its source, the last corner or door, or for an echo the source mirrored in the wall. So the lines
// are true arcs round that point, and they show which way the sound goes.
Shader "Hidden/Stilargo/SoundWave"
{
    HLSLINCLUDE

    #pragma target 4.5
    #pragma only_renderers d3d11 vulkan metal

    #include "Packages/com.unity.render-pipelines.high-definition/Runtime/RenderPipeline/RenderPass/CustomPass/CustomPassCommon.hlsl"

    // As many as LoudnessTrack.StepCount.
    #define LOUDNESS_STEPS 64

    // Set per wave with a property block.
    float4 _WaveColor;
    float _AgeSeconds;
    float _WaveSpeed;
    float _RadiusMetres;
    float _Loudness[LOUDNESS_STEPS];

    // The same for every wave.
    float _WavesPerSecond;
    float _LoudnessStepSeconds;
    float _DepthScale;

    // Each wave is a soft line; it never gets thinner than a pixel or so.
    #define LINE_SHARE 0.08
    #define LINE_PIXELS 1.2

    // The lines fade in and out along their length, staggered from one wave to the next, so they read as arcs. Past a
    // corner they stay whole: there the point they turn round changes from cell to cell, which would cut them up.
    #define ARC_COUNT 5.0
    #define ARC_STAGGER 0.38
    #define ARC_GAP_STRENGTH 0.35

    // Past a corner or door the sound is strongest straight on.
    #define SIDEWAYS_STRENGTH 0.35

    #define FADE_IN_RANGE_METRES 0.8
    #define SOURCE_CLEAR_METRES 0.35

    // Things standing on the floor hide the wave; the slack keeps kerbs and rugs from doing so.
    #define DEPTH_SLACK_METRES 0.2
    #define DEPTH_FADE_METRES 0.15

    struct WaveAttributes
    {
        float3 positionWS : POSITION;
        float4 origin : TEXCOORD0;   // x, z, metres travelled to get there, range left here
        float3 heading : TEXCOORD1;  // x, z, strength
    };

    struct WaveVaryings
    {
        float4 positionCS : SV_POSITION;
        float4 origin : TEXCOORD0;
        float3 heading : TEXCOORD1;
        float3 ground : TEXCOORD2;   // offset from the origin x, z and the depth
    };

    WaveVaryings WaveVert(WaveAttributes input)
    {
        WaveVaryings output;
        float3 positionRWS = GetCameraRelativePositionWS(input.positionWS);
        // Temporal anti-aliasing has already run, so its jitter would only make the lines shiver.
        output.positionCS = mul(UNITY_MATRIX_UNJITTERED_VP, float4(positionRWS, 1.0));
        output.origin = input.origin;
        output.heading = input.heading;
        output.ground = float3(input.positionWS.xz - input.origin.xy, output.positionCS.w);
        return output;
    }

    float Unhidden(WaveVaryings input)
    {
        float depth = LoadCameraDepth(uint2(input.positionCS.xy * _DepthScale));
        float inFront = input.ground.z - LinearEyeDepth(depth, _ZBufferParams);
        return 1.0 - saturate((inFront - DEPTH_SLACK_METRES) / DEPTH_FADE_METRES);
    }

    float LoudnessAt(float seconds)
    {
        float at = max(0.0, seconds) / _LoudnessStepSeconds;
        int index = (int)at;
        float now = index < LOUDNESS_STEPS ? _Loudness[index] : 0.0;
        float next = index + 1 < LOUDNESS_STEPS ? _Loudness[index + 1] : 0.0;
        return lerp(now, next, frac(at));
    }

    float4 WaveFrag(WaveVaryings input) : SV_Target
    {
        float metres = length(input.ground.xy);
        float travelled = input.origin.z + metres;
        float left = input.origin.w;

        // When the sound that is here now left the source, and which wave it is part of.
        float sentAt = _AgeSeconds - travelled / _WaveSpeed;
        clip(min(sentAt, left));
        float phase = sentAt * _WavesPerSecond;
        float wave = floor(phase);

        float offLine = abs(frac(phase) - 0.5);
        float pixel = LINE_PIXELS * _WavesPerSecond / _WaveSpeed * length(fwidth(input.ground.xy)) * 0.7;
        float thickness = max(LINE_SHARE, pixel);
        float crest = 1.0 - smoothstep(0.0, thickness, offLine);
        // A line drawn wider than it is gets fainter instead, so far-off waves don't turn into a solid patch.
        crest *= LINE_SHARE / thickness;

        float2 way = input.ground.xy / max(metres, 0.001);
        float turn = atan2(way.y, way.x) / TWO_PI;
        float arc = 0.5 + 0.5 * cos(TWO_PI * (turn * ARC_COUNT + wave * ARC_STAGGER));
        bool spreadsAllRound = dot(input.heading.xy, input.heading.xy) < 0.25;
        crest *= spreadsAllRound ? lerp(ARC_GAP_STRENGTH, 1.0, arc) : 1.0;

        float ahead = spreadsAllRound ? 1.0 : saturate(dot(way, input.heading.xy));
        float strength = lerp(SIDEWAYS_STRENGTH, 1.0, ahead) * input.heading.z;
        strength *= sqrt(saturate(left / _RadiusMetres)) * smoothstep(0.0, FADE_IN_RANGE_METRES, left);
        strength *= smoothstep(0.0, SOURCE_CLEAR_METRES, travelled);

        float alpha = crest * strength * LoudnessAt((wave + 0.5) / _WavesPerSecond);
        return float4(_WaveColor.rgb, saturate(alpha * _WaveColor.a * Unhidden(input)));
    }

    ENDHLSL

    SubShader
    {
        Tags { "RenderPipeline" = "HDRenderPipeline" }

        Pass
        {
            Name "Sound Wave"
            ZWrite Off
            ZTest Always
            Cull Off
            Blend SrcAlpha OneMinusSrcAlpha

            HLSLPROGRAM
            #pragma vertex WaveVert
            #pragma fragment WaveFrag
            ENDHLSL
        }
    }
    Fallback Off
}
