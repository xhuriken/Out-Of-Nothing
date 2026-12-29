// The ground and the walls of the zone are one elastic sheet. The heavy bodies pull it and the impacts on the walls make it swing.
// Everything here is sent by ElasticGround.cs. A place that is not used has a radius of 0.
#ifndef ELASTIC_GROUND_INCLUDED
#define ELASTIC_GROUND_INCLUDED

#define GROUND_PLACES 16

float4 _WeightPlaces[GROUND_PLACES]; // xy: center of the body, zw: from the ground it leaves behind to its center
float4 _WeightShapes[GROUND_PLACES]; // x: radius, y: how much it pulls the ground, z: width of the edge of its light, w: how dark the ground gets under that light
float4 _WeightLights[GROUND_PLACES]; // rgb: light on the ground, a: strength
float4 _ShockPlaces[GROUND_PLACES];  // xy: place of the impact, zw: how far the sheet is pushed there
float _ShockRadii[GROUND_PLACES];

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
}

#endif
