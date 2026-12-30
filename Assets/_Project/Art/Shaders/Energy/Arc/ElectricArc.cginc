// Path of the electric arcs, shared by the shaders that draw them. The mesh only says where an arc starts and ends, see ElectricArcs.cs.
// A lit arc strikes on a tight path with a flash, then swells and drifts away until it strikes again somewhere else.
// The arc of a link waits in the dark, almost still, for the sparks that run along it. Without any spark for a while it is gray and straight.
#ifndef ELECTRIC_ARC_INCLUDED
#define ELECTRIC_ARC_INCLUDED

struct appdata
{
    float4 start : POSITION;   // xy: first end of the arc, z: seed
    fixed4 color : COLOR;
    float3 end : TEXCOORD0;    // xy: other end, z: part of the width
    float4 place : TEXCOORD1;  // x: place along the arc (0 to 1), y: half width, negative on one side, z: how far it can leave the straight line, w: thickness of the ends
    float4 sparks : TEXCOORD2; // Its last two sparks. xz: beats on which they leave, yw: beats they take, negative from the second end to the first
    float2 energy : TEXCOORD3; // The energy before them, like a spark. y is 0 if it came everywhere at once, and x is ahead of the clock for a lit arc
};

struct ArcPoint
{
    float2 world;
    float2 normal;
    float distance; // From the first end, along the straight line
    float size;     // Length of the straight line
    float seed;     // Changes at each strike
    float age;      // Of the last strike, from 0 to 1
    float lit;      // 1 for a lit arc, 0 for one that waits for its sparks
};

float _Drift;
float _StrikeRate;
float _Calm;

// Beats since the mesh was written. The beats of the mesh count from there too: they stay small in a long game. Set by ElectricArcs.cs
float _ArcClock;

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

// Says if an arc still has the color of the energy, from the beats since the last one: 1, then 0 after two measures without any
float GetAwake (float silence)
{
    return 1.0 - smoothstep(8.0, 9.0, silence);
}

// Distance to the straight line. Three lines that slide one over the other: the path never repeats. The smallest ones go first with the distance
float Bend (float distance, float seed, float time)
{
    float detail = 1.0 - _Simplicity;
    return Zigzag(distance * 0.9 + time * 1.7 + seed) * 0.45 * detail
        + Zigzag(distance * 2.3 - time * 3.1 + seed * 1.3) * 0.35 * detail * detail
        + Zigzag(distance * 5.1 + time * 5.3 + seed * 1.7) * 0.2 * detail * detail * detail;
}

// Size of a pixel in the world
float GetPixel ()
{
    return 2.0 * unity_OrthoParams.y / _ScreenParams.y;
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

    // Each lit arc strikes at its own rhythm. The others keep their path, or the eye would lose the sparks
    p.lit = saturate(v.energy.x - _ArcClock);
    float isStriking = step(1.0, p.lit);
    float rhythm = _Time.y * _StrikeRate * (0.7 + 0.6 * Random(v.start.z)) + v.start.z * 0.37;
    p.age = lerp(1.0, frac(rhythm), isStriking);
    p.seed = v.start.z + Random(floor(rhythm)) * 97.0 * isStriking;

    // A gray arc is straight. Its first spark bends it in one tick
    float2 sparkAges = _ArcClock - v.sparks.xz;
    float2 bent = saturate(sparkAges * 4.0) * float2(GetAwake(sparkAges.x), GetAwake(sparkAges.y));
    float awake = max(GetAwake(_ArcClock - v.energy.x), max(bent.x, bent.y));

    // The path moves away from the straight line, less near the two ends (place.z) and on a short arc
    float reach = v.place.z * max(p.lit, _Calm * awake) * lerp(0.6, 1.3, p.age) * saturate(size * 0.5);
    float time = _Time.y * _Drift * lerp(_Calm, 1.0, isStriking);
    const float Step = 0.05;
    float bend = Bend(p.distance, p.seed, time);
    float slope = (Bend(p.distance + Step, p.seed, time) - bend) / Step * reach;
    p.normal = normalize(side - along * slope);

    // Never thinner than three pixels, or it would blink from far away
    float halfWidth = max(abs(v.place.y) * v.end.z * width, GetPixel() * 1.5);
    p.world = v.start.xy + span * v.place.x + side * (bend * reach) + p.normal * (sign(v.place.y) * halfWidth);
    return p;
}

#endif
