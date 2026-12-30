// The ground and the walls of the zone are one elastic sheet. The heavy bodies pull it and the impacts on the walls make it swing.
// Everything here is sent by ElasticGround.cs. A place that is not used has a radius of 0.
#ifndef ELASTIC_GROUND_INCLUDED
#define ELASTIC_GROUND_INCLUDED

#define GROUND_PLACES 16
#define GROUND_BEAMS 16

float4 _WeightPlaces[GROUND_PLACES]; // xy: center of the body, zw: from the ground it leaves behind to its center
float4 _WeightShapes[GROUND_PLACES]; // x: radius, y: how much it pulls the ground, z: width of the edge of its light, w: how dark the ground gets under that light
float4 _WeightLights[GROUND_PLACES]; // rgb: light on the ground, a: strength
float4 _ShockPlaces[GROUND_PLACES];  // xy: place of the impact, zw: how far the sheet is pushed there
float _ShockRadii[GROUND_PLACES];
float4 _GroundBeamPlaces[GROUND_BEAMS]; // xy: start, zw: end
float4 _GroundBeamShapes[GROUND_BEAMS]; // x: half width (0 when not used), y: strength from 0 to 1, z: phase of the waves from 0 to 1, w: length of the beam before this part
float4 _GroundBeamLights[GROUND_BEAMS]; // rgb: light on the ground, a: strength
float4 _GroundBeamCuts[GROUND_BEAMS];   // Mirrors at the ends, from the glass to the side of the beam. xy: at the start, zw: at the end, 0 without a mirror

// A beam goes this far past its middle line to reach the corners of a tilted mirror. A bit more than half of the glass
#define BEAM_CORNER 1.9

// 1 in the center, 0 from the radius on, with no visible edge
float GroundFalloff (float2 offset, float radius)
{
    float falloff = saturate(1 - dot(offset, offset) / (radius * radius));
    return falloff * falloff;
}

// How far the impacts push a place of the sheet
float2 GetShockOffset (float2 world)
{
    float2 offset = 0;
    for (int i = 0; i < GROUND_PLACES; i++)
    {
        if (_ShockRadii[i] > 0) offset += _ShockPlaces[i].zw * GroundFalloff(world - _ShockPlaces[i].xy, _ShockRadii[i]);
    }
    return offset;
}

// Offset of a place from the way a body just made: x and y, then how much of the body is left there (1: at the body, 0: at the end).
// A way shorter than the radius does not go down to 0, or a slow body would cut the ground in two
float3 GetWayOffset (float2 fromBody, float2 trail, float radius)
{
    float back = saturate(-dot(fromBody, trail) / max(dot(trail, trail), 0.0001));
    return float3(fromBody + trail * back, 1 - back * saturate(length(trail) / radius));
}

// Fades an end of a beam, or cuts it along the glass of a mirror. Along: distance from that end, positive inside the beam
float GetBeamEnd (float2 fromEnd, float along, float2 cut, float fade)
{
    if (dot(cut, cut) < 0.5) return smoothstep(0, fade, along);
    return smoothstep(0, 0.2, dot(fromEnd, cut)) * smoothstep(-BEAM_CORNER, -BEAM_CORNER * 0.6, along);
}

// Place in a beam. x: distance from its start, y: distance from its middle line, z: 1 on that line, 0 on the sides and at both ends
float3 GetBeamPlace (float2 world, float4 beam, float4 shape, float4 cuts, out float2 forward)
{
    float2 path = beam.zw - beam.xy;
    float size = max(length(path), 0.0001);
    forward = path / size;
    float2 offset = world - beam.xy;
    float2 place = float2(dot(offset, forward), dot(offset, float2(-forward.y, forward.x)));
    float ends = GetBeamEnd(offset, place.x, cuts.xy, 2.5) * GetBeamEnd(world - beam.zw, size - place.x, cuts.zw, 0.4);
    return float3(place, GroundFalloff(float2(0, place.y), shape.x) * ends * shape.y);
}

// Finds what part of the ground shows at a place. World to UV: the ground is Size units wide around the center of the world
void BendGround_float (float3 World, float Size, out float2 UV)
{
    float2 place = World.xy - GetShockOffset(World.xy);
    for (int i = 0; i < GROUND_PLACES; i++)
    {
        float4 shape = _WeightShapes[i];
        if (shape.x <= 0) continue;

        // The body pulls the ground to itself
        float2 trail = _WeightPlaces[i].zw;
        float2 fromBody = World.xy - _WeightPlaces[i].xy;
        float falloff = GroundFalloff(fromBody, shape.x);
        place += fromBody * (shape.y * falloff);

        // It drags the ground along its way. Under a half, or the ground would fold on itself
        float3 way = GetWayOffset(fromBody, trail, shape.x);
        place -= trail * (0.4 * GroundFalloff(way.xy, shape.x) * way.z * way.z);
    }

    // A beam makes small waves that run to its start, and pinches the ground to its middle line
    for (int j = 0; j < GROUND_BEAMS; j++)
    {
        if (_GroundBeamShapes[j].x <= 0) continue;

        float2 forward;
        float3 beam = GetBeamPlace(World.xy, _GroundBeamPlaces[j], _GroundBeamShapes[j], _GroundBeamCuts[j], forward);
        float wave = 0.28 * sin(6.2831853 * ((beam.x + _GroundBeamShapes[j].w) / 3 + _GroundBeamShapes[j].z));
        place += (forward * wave + float2(-forward.y, forward.x) * (0.5 * beam.y)) * beam.z;
    }
    UV = place / Size + 0.5;
}

// Lights the ground around the bodies. It is the same ground: the light only catches its hills
void LightGround_float (float3 World, float Hills, float3 Color, out float3 Out)
{
    Out = Color;
    float relief = smoothstep(0.3, 0.59, Hills);
    for (int i = 0; i < GROUND_PLACES; i++)
    {
        float4 shape = _WeightShapes[i];
        if (shape.x <= 0) continue;

        // It ends in a point behind a fast body
        float3 way = GetWayOffset(World.xy - _WeightPlaces[i].xy, _WeightPlaces[i].zw, shape.x);
        float near = smoothstep(shape.x, shape.x - shape.z, length(way.xy) / max(sqrt(way.z), 0.01)) * way.z;
        Out *= 1 - near * shape.w;
        Out = lerp(Out, _WeightLights[i].rgb, saturate(near * relief * _WeightLights[i].a));
    }

    // A beam only lights the sides of the hills, like the lines of a map. The light runs to its start
    float sides = smoothstep(0.24, 0.34, Hills) * (1 - smoothstep(0.34, 0.5, Hills));
    for (int j = 0; j < GROUND_BEAMS; j++)
    {
        if (_GroundBeamShapes[j].x <= 0) continue;

        float2 forward;
        float3 beam = GetBeamPlace(World.xy, _GroundBeamPlaces[j], _GroundBeamShapes[j], _GroundBeamCuts[j], forward);
        float pulse = 0.5 + 0.5 * sin(6.2831853 * ((beam.x + _GroundBeamShapes[j].w) / 12 + _GroundBeamShapes[j].z));
        float light = (sides + 0.05 * relief) * lerp(0.15, 1, pulse * pulse);
        Out = lerp(Out, _GroundBeamLights[j].rgb, saturate(light * beam.z * _GroundBeamLights[j].a));
    }
}

#endif
