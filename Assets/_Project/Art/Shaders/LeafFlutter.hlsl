// The flutter of leaf cards, called by HDRP's vertex shaders for this frame and, for motion vectors, for the last one.
// Vertex colours (Tools/Art/build_trees.py): red = how far a corner moves (0 where the card joins its branch, 1 at the
// tip), green = the card's own phase.
#ifndef STILARGO_LEAF_FLUTTER_INCLUDED
#define STILARGO_LEAF_FLUTTER_INCLUDED

// Set once by Gameplay/Rendering/LeafFlutter from Wind.json; zero (leaves hang still) until then.
// x: furthest a tip moves in metres, y: flutter speed and z: gust speed in radians per second, w: share from gusts (0-1).
float4 _LeafFlutter;

// Unrelated speeds and phases per axis, so a tip wanders instead of running up and down one line.
#define FLUTTER_AXIS_SPEEDS float3(0.83, 1.0, 1.31)
#define FLUTTER_AXIS_PHASES float3(1.7, 1.0, 2.3)
// Leaves mostly bob up and down.
#define FLUTTER_AXIS_REACH float3(0.5, 0.75, 0.43)
// Radians of gust phase per metre, so a gust travels down a street instead of hitting every tree at once.
#define GUST_PHASE_PER_METRE float2(0.11, 0.07)

AttributesMesh ApplyMeshModification(AttributesMesh input, float3 timeParameters)
{
    float time = timeParameters.x;
    float cardPhase = input.color.g * TWO_PI;
    float2 foot = GetAbsolutePositionWS(TransformObjectToWorld(float3(0.0, 0.0, 0.0))).xz;

    float gust = 0.5 + 0.5 * sin(time * _LeafFlutter.z - dot(foot, GUST_PHASE_PER_METRE));
    float strength = _LeafFlutter.x * input.color.r * lerp(1.0, gust, _LeafFlutter.w);
    float3 wave = sin(time * _LeafFlutter.y * FLUTTER_AXIS_SPEEDS + cardPhase * FLUTTER_AXIS_PHASES);
    float3 offsetWS = strength * FLUTTER_AXIS_REACH * wave;

    // Through the inverse matrix, so the reach stays in metres whatever the tree's scale.
    input.positionOS += mul((float3x3)GetWorldToObjectMatrix(), offsetWS);
    return input;
}

#endif
