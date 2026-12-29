// The ground and the walls of the zone are one elastic sheet. The heavy bodies pull it and the impacts on the walls make it swing.
// ElasticGround.cs draws every body in the ground map (GroundMap.shader), then the background reads the map: it costs the same for
// one body and for a thousand. The impacts are sent as they are: a place that is not used has a radius of 0.
#ifndef ELASTIC_GROUND_INCLUDED
#define ELASTIC_GROUND_INCLUDED

#define SHOCK_PLACES 16

float4 _ShockPlaces[SHOCK_PLACES];  // xy: place of the impact, zw: how far the sheet is pushed there
float _ShockRadii[SHOCK_PLACES];

float4 _GroundArea; // Part of the world in the ground map. xy: its corner, zw: 1 / its size, 0 when there is no body to see
Texture2D _GroundBend;  // Sums of FeelBody, times how much each body is felt. w: sum of that
Texture2D _GroundLight; // The same for the light

float4 _GroundShadow;     // A ring of shadow that swims under the ground. xy: its center, z: its radius, w: its width, 0 when there is none
float _GroundShadowDepth; // How dark it is, up to 1

struct GroundBody
{
    float4 place; // xy: center of the body, zw: from the ground it leaves behind to its center
    float4 shape; // x: radius, y: how much it pulls the ground, z: width of the edge of its light, w: how dark the ground gets under that light
    float4 light; // rgb: light on the ground, a: strength
};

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
    for (int i = 0; i < SHOCK_PLACES; i++)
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

// What one body does to the ground at a place.
// Bend: xy: from the place to the part of the ground that shows there, z: how dark the ground gets, w: how much the place feels the body.
// Light: rgb times its strength, a: strength
void FeelBody (float2 world, GroundBody body, out float4 bend, out float4 light)
{
    float radius = body.shape.x;
    float2 trail = body.place.zw;
    float2 fromBody = world - body.place.xy;
    float3 way = GetWayOffset(fromBody, trail, radius);
    float felt = GroundFalloff(way.xy, radius) * way.z * way.z;

    // The body pulls the ground to itself, and drags it along its way. Under a half, or the ground would fold on itself
    float2 offset = fromBody * (body.shape.y * GroundFalloff(fromBody, radius)) - trail * (0.4 * felt);

    // The light ends in a point behind a fast body
    float near = smoothstep(radius, radius - body.shape.z, length(way.xy) / max(sqrt(way.z), 0.01)) * way.z;
    bend = float4(offset, near * body.shape.w, felt);
    light = float4(body.light.rgb, 1) * (near * body.light.a);
}

// Darkens and lights the ground. It is the same ground: the light only catches its hills
float3 LightHills (float3 color, float hills, float darkness, float4 light)
{
    float relief = smoothstep(0.3, 0.59, hills);
    return lerp(color * (1 - darkness), light.rgb / max(light.a, 0.0001), saturate(relief * light.a));
}

// How much of the light of the ground the shadow lets through. It has no edge
float GetShadowLight (float2 world)
{
    if (_GroundShadow.w <= 0) return 1;
    float side = (length(world - _GroundShadow.xy) - _GroundShadow.z) / _GroundShadow.w;
    return 1 - _GroundShadowDepth * exp(-side * side);
}

// Reads a map of the ground at a place. Where several bodies are felt, the ground does the average of what they ask. A lone body gets exactly
// what it asks, and a pile of them bends the ground like one: a sum would fold it.
// Each pixel makes its average first, then the 4 around the place are blended: the other way round, a small body shows the squares of the map
float4 ReadGroundMap (Texture2D map, float2 world)
{
    float2 uv = (world - _GroundArea.xy) * _GroundArea.zw;
    if (_GroundArea.z <= 0 || any(uv != saturate(uv))) return 0;

    float2 size;
    _GroundBend.GetDimensions(size.x, size.y);
    float2 place = uv * size - 0.5;
    float2 corner = floor(place);
    float2 part = place - corner;

    float4 blend = 0;
    for (int i = 0; i < 4; i++)
    {
        int2 side = int2(i % 2, i / 2);
        int3 pixel = int3(int2(corner) + side, 0);
        float2 weight = lerp(1 - part, part, side);
        blend += map.Load(pixel) / max(_GroundBend.Load(pixel).w, 0.0001) * weight.x * weight.y;
    }
    return blend;
}

// Finds what part of the ground shows at a place. World to UV: the ground is Size units wide around the center of the world
void BendGround_float (float3 World, float Size, out float2 UV)
{
    float2 place = World.xy - GetShockOffset(World.xy) + ReadGroundMap(_GroundBend, World.xy).xy;
    UV = place / Size + 0.5;
}

// Lights the ground around the bodies
void LightGround_float (float3 World, float Hills, float3 Color, out float3 Out)
{
    float darkness = ReadGroundMap(_GroundBend, World.xy).z;
    Out = LightHills(Color, Hills, darkness, ReadGroundMap(_GroundLight, World.xy)) * GetShadowLight(World.xy);
}

#endif
