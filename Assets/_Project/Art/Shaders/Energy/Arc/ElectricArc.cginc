// Path of the electric arcs, shared by the shaders that draw them. The mesh only says where an arc starts and ends, see ElectricArcs.cs.
// An arc strikes on a tight path with a flash, then swells and drifts away until it strikes again somewhere else.
#ifndef ELECTRIC_ARC_INCLUDED
#define ELECTRIC_ARC_INCLUDED

struct appdata
{
    float4 start : POSITION;   // xy: first end of the arc, z: seed
    fixed4 color : COLOR;
    float4 end : TEXCOORD0;    // xy: other end, z: part of the width, w: 1 if energy flows, 0 for a still arc
    float4 place : TEXCOORD1;  // x: place along the arc (0 to 1), y: half width, negative on one side, z: how far it can leave the straight line, w: thickness of the ends
};

struct ArcPoint
{
    float2 world;
    float2 normal;
    float distance; // From the first end, along the straight line
    float size;     // Length of the straight line
    float seed;     // Changes at each strike
    float age;      // Of the last strike, from 0 to 1
};

float _Drift;
float _StrikeRate;

// 0 in the normal view, 1 from far away: the small details fade on the way. Set by the CameraController
float _Simplicity;

float Random (float n)
{
    return frac(sin(n * 12.9898) * 43758.5453);
}

// Random line with sharp corners, from -1 to 1
float Zigzag (float x)
{
    float cell = floor(x);
    return lerp(Random(cell), Random(cell + 1.0), x - cell) * 2.0 - 1.0;
}

// Distance to the straight line. Three lines that slide one over the other: the path never repeats. The smallest ones go first with the distance
float Bend (float distance, float seed)
{
    float time = _Time.y * _Drift;
    float detail = 1.0 - _Simplicity;
    return Zigzag(distance * 0.9 + time * 1.7 + seed) * 0.45 * detail
        + Zigzag(distance * 2.3 - time * 3.1 + seed * 1.3) * 0.35 * detail * detail
        + Zigzag(distance * 5.1 + time * 5.3 + seed * 1.7) * 0.2 * detail * detail * detail;
}

// Finds a point of the ribbon around an arc
ArcPoint GetArcPoint (appdata v, float width)
{
    float2 span = v.end.xy - v.start.xy;
    float size = max(length(span), 0.0001);
    float2 along = span / size;
    float2 side = float2(-along.y, along.x);

    ArcPoint p;
    p.distance = v.place.x * size;
    p.size = size;

    // Each arc strikes at its own rhythm
    float rhythm = _Time.y * _StrikeRate * (0.7 + 0.6 * Random(v.start.z)) + v.start.z * 0.37;
    p.age = frac(rhythm);
    p.seed = v.start.z + Random(floor(rhythm)) * 97.0;

    // The path moves away from the straight line, less near the two ends (place.z) and on a short arc
    float reach = v.place.z * v.end.w * lerp(0.6, 1.3, p.age) * saturate(size * 0.5);
    const float Step = 0.05;
    float bend = Bend(p.distance, p.seed);
    float slope = (Bend(p.distance + Step, p.seed) - bend) / Step * reach;
    p.normal = normalize(side - along * slope);

    // Never thinner than three pixels, or it would blink from far away
    float pixel = 2.0 * unity_OrthoParams.y / _ScreenParams.y;
    float halfWidth = max(abs(v.place.y) * v.end.z * width, pixel * 1.5);
    p.world = v.start.xy + span * v.place.x + side * (bend * reach) + p.normal * (sign(v.place.y) * halfWidth);
    return p;
}

#endif
