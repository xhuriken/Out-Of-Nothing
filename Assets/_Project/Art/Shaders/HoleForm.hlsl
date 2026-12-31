// The hole can close like an eye and lean. Its threads must follow its edge.
#ifndef HOLE_FORM_INCLUDED
#define HOLE_FORM_INCLUDED

// Same as form in GroundBody (ElasticGround.hlsl). HolePose.cs sends it to the threads, 0 for a round hole
float4 _HoleForm;

// Distance from the middle of the hole, as if it was round
void HoleDistance_float (float3 World, float3 Center, out float Out)
{
    float3 offset = World - Center;
    offset.xy += float2(dot(_HoleForm.xy, offset.xy), dot(_HoleForm.zw, offset.xy));
    Out = length(offset);
}

void HoleDistance_half (half3 World, half3 Center, out half Out)
{
    float distance;
    HoleDistance_float(World, Center, distance);
    Out = distance;
}

#endif
