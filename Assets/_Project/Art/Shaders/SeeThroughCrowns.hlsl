// Dissolves leaves that hang between the camera and a unit the player can see, so nobody is lost under a tree. Shadows
// stay whole. Wraps HDRP's surface function: define GetSurfaceAndBuiltinData as LitSurfaceAndBuiltinData before
// LitData.hlsl is included, and include this file after it.
#ifndef STILARGO_SEE_THROUGH_CROWNS_INCLUDED
#define STILARGO_SEE_THROUGH_CROWNS_INCLUDED

#undef GetSurfaceAndBuiltinData

#include "Packages/com.unity.render-pipelines.core/ShaderLibrary/Random.hlsl"

// As in Gameplay/Rendering/SeeThroughCrowns.
#define MAX_SEEN_UNITS 32

// xyz: the unit's chest in the world, w: radius of the hole round it in metres. Set every frame.
float4 _SeenUnits[MAX_SEEN_UNITS];
float _SeenUnitCount;

// Leaves this close to the unit, as a share of the way from the camera, are beside it and not in front of it.
#define BESIDE_UNIT_SHARE 0.98
// The hole is empty up to this share of its radius and fades to full leaves at its edge.
#define HOLE_CORE_SHARE 0.55

float LeafShareKept(float3 positionRWS)
{
    float kept = 1.0;
    for (int index = 0; index < (int)_SeenUnitCount; index++)
    {
        // Camera-relative: the camera is the origin, so a unit is also the line of sight to it.
        float3 sight = GetCameraRelativePositionWS(_SeenUnits[index].xyz);
        float along = dot(positionRWS, sight) / dot(sight, sight);
        if (along > 0.0 && along < BESIDE_UNIT_SHARE)
        {
            float offSight = length(positionRWS - sight * along) / (_SeenUnits[index].w * along);
            kept = min(kept, smoothstep(HOLE_CORE_SHARE, 1.0, offSight));
        }
    }

    return kept;
}

void GetSurfaceAndBuiltinData(FragInputs input, float3 V, inout PositionInputs posInput, out SurfaceData surfaceData, out BuiltinData builtinData)
{
#if SHADERPASS != SHADERPASS_SHADOWS
    // The noise moves each frame, so temporal anti-aliasing blends it into a soft fade.
    clip(LeafShareKept(input.positionRWS) - InterleavedGradientNoise(input.positionSS.xy, (int)_TaaFrameInfo.z) - 0.001);
#endif
    LitSurfaceAndBuiltinData(input, V, posInput, surfaceData, builtinData);
}

#endif
