// The ground and the walls of the zone are one elastic sheet. The heavy bodies pull it and the impacts on the walls make it swing.
// ElasticGround.cs draws every body in the ground map (GroundMap.shader), then the background reads the map: it costs the same for
// one body and for a thousand. The impacts are sent as they are: a place that is not used has a radius of 0.
#ifndef ELASTIC_GROUND_INCLUDED
#define ELASTIC_GROUND_INCLUDED

#define SHOCK_PLACES 16
#define GROUND_BEAMS 16

float4 _ShockPlaces[SHOCK_PLACES];  // xy: place of the impact, zw: how far the sheet is pushed there
float _ShockRadii[SHOCK_PLACES];

float4 _GroundArea; // Part of the world in the ground map. xy: its corner, zw: 1 / its size, 0 when there is no body to see
Texture2D _GroundBend;  // Sums of FeelBody, times how much each body is felt. w: sum of that
Texture2D _GroundLight; // The same for the light

float4 _GroundShadow;     // A ring of shadow that swims under the ground. xy: its center, z: its radius, w: its width, 0 when there is none
float _GroundShadowDepth; // How dark it is, up to 1

float4 _ZoneWave;      // The wave of a white ball (ZoneWave.cs). xy: where it starts, z: its speed, 0 when there is none, w: seconds since it started
float4 _ZoneWaveSizes; // Half of the size of the zone. xy: before the wave, zw: after it
float4 _GroundHeat;    // A white ball with clicks warms the ground. xy: its place, z: part of its clicks
float _GroundKick;     // The last of these clicks, goes back to 0

float4 _GroundReveal; // The ground comes back from the dark. xy: from where, z: how far, w: 1 while it does

struct GroundBody
{
    float4 place; // xy: center of the body, zw: from the ground it leaves behind to its center
    float4 shape; // x: radius, y: how much it pulls the ground, z: width of the edge of its light, w: how dark the ground gets under that light
    float4 light; // rgb: light on the ground, a: strength
    float4 form;  // What to add to a place around a body that is not round, to put it back on a circle. A 2 x 2 matrix by rows, 0 for a round one
};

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
    float2 fromCenter = fromBody + float2(dot(body.form.xy, fromBody), dot(body.form.zw, fromBody)); // As if the body was round
    float3 way = GetWayOffset(fromCenter, trail, radius);
    float felt = GroundFalloff(way.xy, radius) * way.z * way.z;

    // The body pulls the ground to itself, and drags it along its way. Under a half, or the ground would fold on itself
    float2 offset = fromBody * (body.shape.y * GroundFalloff(fromCenter, radius)) - trail * (0.4 * felt);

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

// After the end of a world, the ground comes out of the dark around the First Ball. Its hills come first, and their sides burn at the front
float3 RevealGround (float3 color, float2 world, float hills)
{
    if (_GroundReveal.w <= 0) return color;

    float ahead = _GroundReveal.z - length(world - _GroundReveal.xy) + (hills - 0.45) * 7;
    float shown = smoothstep(0, 9, ahead);
    float front = smoothstep(-1.5, 1.5, ahead) * (1 - smoothstep(1.5, 9, ahead));
    float sides = smoothstep(0.24, 0.34, hills) * (1 - smoothstep(0.34, 0.5, hills));
    return color * shown + float3(0.35, 0.012, 0.012) * (front * (0.1 + 0.9 * sides));
}

// Seconds since the wave of a white ball reached a place. It is negative before
float GetWaveDelay (float2 world)
{
    return _ZoneWave.w - length(world - _ZoneWave.xy) / max(_ZoneWave.z, 0.0001);
}

// The ground catches the light of a white ball: around it while it gets its clicks, then where its wave runs
float3 LightWave (float3 color, float2 world, float hills)
{
    if (_ZoneWave.z <= 0 && _GroundHeat.z <= 0) return color;

    // Thin lines at a few heights of the hills, like on the map outside of the zone, and barely any light between them
    float height = hills * 4 + 0.5;
    float slope = max(fwidth(height), 0.002);
    float lines = (1 - smoothstep(0.5, 1.7, abs(height - round(height)) / slope)) * saturate(1.6 - slope * 2);
    float glow = lines + 0.03 * smoothstep(0.3, 0.59, hills);
    float light = 0;
    if (_ZoneWave.z > 0)
    {
        float delay = GetWaveDelay(world);
        light += 0.6 * glow * smoothstep(-0.02, 0.085, delay) * exp(-max(delay, 0) * 8 - _ZoneWave.w * 0.8);
    }
    float reach = 1.2 + 6.3 * _GroundHeat.z;
    light += 0.6 * glow * _GroundHeat.z * smoothstep(reach, 0, length(world - _GroundHeat.xy)) * (0.7 + _GroundKick);
    return color + float3(0.95, 0.97, 1) * light;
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

// The ghosts of the balls to come (GhostBalls.cs). Nothing is drawn on the ground: its patches move to make a ball.
// GhostMap.cs draws the ways and the balls in two small textures: it costs the same for one trip and for a hundred
float _GhostOn;        // 0 when there is none
float4 _GhostArea;     // Part of the world in the textures. xy: its corner, zw: 1 / its size
float _GhostScale;     // Above 1 from far: the balls get larger
Texture2D _GhostMap;   // r: how much the ground remembers a way, g: how close a ball is, b: strength of this ball
Texture2D _GhostTints; // rgb: color of the ball times a, a: how much the ground takes this color

float GhostRandom (float2 p)
{
    float3 q = frac(p.xyx * float3(0.1031, 0.1030, 0.0973));
    q += dot(q, q.yzx + 33.33);
    return frac((q.x + q.y) * q.z);
}

float GhostNoise (float2 p)
{
    float2 cell = floor(p);
    float2 t = frac(p);
    t = t * t * (3 - 2 * t);
    return lerp(
        lerp(GhostRandom(cell), GhostRandom(cell + float2(1, 0)), t.x),
        lerp(GhostRandom(cell + float2(0, 1)), GhostRandom(cell + float2(1, 1)), t.x), t.y);
}

// Blends the 4 pixels around a place
float4 ReadGhosts (Texture2D map, float2 world)
{
    float2 uv = (world - _GhostArea.xy) * _GhostArea.zw;
    if (any(uv != saturate(uv))) return 0;

    float2 size;
    map.GetDimensions(size.x, size.y);
    float2 place = uv * size - 0.5;
    float2 corner = floor(place);
    float2 part = place - corner;
    int2 pixel = int2(corner);
    return lerp(
        lerp(map.Load(int3(pixel, 0)), map.Load(int3(pixel + int2(1, 0), 0)), part.x),
        lerp(map.Load(int3(pixel + int2(0, 1), 0)), map.Load(int3(pixel + int2(1, 1), 0)), part.x), part.y);
}

// Distance to the closest ball. Farther than 1.2, it is not known
float GetGhostDistance (float4 ghost) { return (1 - ghost.g) * 1.2; }

// The patches are pushed aside by the ball
float2 BendAroundGhosts (float2 world)
{
    float4 ghost = ReadGhosts(_GhostMap, world);
    if (ghost.g <= 0) return 0;

    float2 slope = float2(ddx(ghost.g) / max(abs(ddx(world.x)), 0.00001), ddy(ghost.g) / (ddy(world.y) == 0 ? 0.00001 : ddy(world.y)));
    float edge = (GetGhostDistance(ghost) - 0.42) / 0.34;
    return slope / max(length(slope), 0.001) * (0.55 * ghost.b * exp(-edge * edge) * min(_GhostScale, 3));
}

float3 ShowGhosts (float3 color, float2 world)
{
    float4 ghost = ReadGhosts(_GhostMap, world);
    float4 tints = ReadGhosts(_GhostTints, world);
    float3 tint = lerp(float3(0.62, 0.66, 0.8), tints.rgb / max(tints.a, 0.0001), 0.7 * saturate(tints.a * 2));

    // Where it went, the patches of the ground stay together for a moment
    float2 fine = world / _GhostScale;
    float grain = GhostNoise(fine * 2.6 + 3) * 0.6 + GhostNoise(fine * 5.5) * 0.4;
    float patches = smoothstep(0.46, 0.58, ghost.r * 0.8 + (grain - 0.5) * 0.95 + 0.1) * smoothstep(0.03, 0.16, ghost.r);
    color += lerp(float3(0.07, 0.074, 0.092), tint * 0.12, 0.5) * (patches * (0.45 + ghost.r * 0.75));
    if (ghost.g <= 0) return color;

    // The edge of the ball is as rough as the ground
    float away = GetGhostDistance(ghost) + (GhostNoise(fine * 4.5 + _Time.y * 0.35) - 0.5) * 0.15;
    float edge = (away - 0.36) / 0.085;
    color *= 1 - 0.85 * ghost.b * smoothstep(0.34, 0.2, away);
    return color + tint * (0.42 * ghost.b * exp(-edge * edge));
}

// Finds what part of the ground shows at a place. World to UV: the ground is Size units wide around the center of the world
void BendGround_float (float3 World, float Size, out float2 UV)
{
    float2 place = World.xy - GetShockOffset(World.xy) + ReadGroundMap(_GroundBend, World.xy).xy;

    // A beam makes small waves that run to its start, and pinches the ground to its middle line
    for (int j = 0; j < GROUND_BEAMS; j++)
    {
        if (_GroundBeamShapes[j].x <= 0) continue;

        float2 forward;
        float3 beam = GetBeamPlace(World.xy, _GroundBeamPlaces[j], _GroundBeamShapes[j], _GroundBeamCuts[j], forward);
        float wave = 0.28 * sin(6.2831853 * ((beam.x + _GroundBeamShapes[j].w) / 3 + _GroundBeamShapes[j].z));
        place += (forward * wave + float2(-forward.y, forward.x) * (0.5 * beam.y)) * beam.z;
    }
    if (_GhostOn > 0) place += BendAroundGhosts(World.xy);
    UV = place / Size + 0.5;
}

// Lights the ground around the bodies
void LightGround_float (float3 World, float Hills, float3 Color, out float3 Out)
{
    float darkness = ReadGroundMap(_GroundBend, World.xy).z;
    Out = LightHills(Color, Hills, darkness, ReadGroundMap(_GroundLight, World.xy));

    // A beam only lights the sides of the hills, like the lines of a map. The light runs to its start
    float relief = smoothstep(0.3, 0.59, Hills);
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
    if (_GhostOn > 0) Out = ShowGhosts(Out, World.xy);
    Out = LightWave(Out, World.xy, Hills);
    Out = RevealGround(Out * GetShadowLight(World.xy), World.xy, Hills);
}

#endif
