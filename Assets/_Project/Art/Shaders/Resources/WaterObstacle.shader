// Draws whatever stands in open water into a map of the water seen from above: only the slice round the waterline.
// Gameplay/Water/WaterObstacles draws each object a few times, leaning a little each way, so that upright posts and
// walls, which are thin lines from above, cover ground too.
Shader "Hidden/Stilargo/WaterObstacle"
{
    SubShader
    {
        Pass
        {
            Cull Off
            ZTest Always
            ZWrite Off
            BlendOp Max
            Blend One One

            HLSLPROGRAM
            #pragma target 4.5
            #pragma vertex Vert
            #pragma fragment Frag
            #include "UnityCG.cginc"

            float4 _WaterArea;    // xy: south-west corner, zw: size, in metres
            float4 _WaterSlice;   // x: water level, y: depth below it and z: height above it that count
            float2 _Lean;         // metres sideways per metre of height
            float _Solidity;      // 1: solid, little: reeds

            float4 Vert(float4 vertex : POSITION) : SV_Position
            {
                float3 world = mul(unity_ObjectToWorld, float4(vertex.xyz, 1.0)).xyz;
                float height = world.y - _WaterSlice.x;
                float2 uv = (world.xz + _Lean * height - _WaterArea.xy) / _WaterArea.zw;
                float slice = (height + _WaterSlice.y) / (_WaterSlice.y + _WaterSlice.z);
                return float4(uv.x * 2.0 - 1.0, 1.0 - uv.y * 2.0, slice, 1.0);
            }

            float4 Frag() : SV_Target
            {
                return _Solidity;
            }
            ENDHLSL
        }
    }
}
