// What the black dust of the menus and the one under the score share: the grains, and the smoke that moves inside.
// A shader that includes it first defines GetClearness(place): how far a place is out of its dust, negative inside.
#ifndef POWDER_INCLUDED
#define POWDER_INCLUDED

float3 Hash (float2 cell)
{
    float3 p = frac(cell.xyx * float3(0.1031, 0.1030, 0.0973));
    p += dot(p, p.yxz + 33.33);
    return frac((p.xxy + p.yzz) * p.zyx);
}

// Place of a pixel on the reference screen, 1080 high
float2 GetScreenPlace (float4 pos)
{
    return pos.xy * (1080 / _ScreenParams.y);
}

// Folds of the smoke, from 0 to 1. Each step turns the place, bends it, and adds finer folds: no texture, and it never repeats
float Fold (float2 p, float time, int steps)
{
    float smoke = 0;
    float weight = 1;
    float total = 0;
    for (int i = 0; i < steps; i++)
    {
        p = float2(0.4536 * p.x - 0.8912 * p.y, 0.8912 * p.x + 0.4536 * p.y);
        p.x += sin(p.y + time * (0.1 + 0.04 * i) + i * 2.1) * 0.74;
        p.y += sin(p.x * 1.3 - time * (0.07 + 0.05 * i) + i * 4.7) * 0.74;
        p *= 1.66;
        smoke += weight * sin(p.x) * cos(p.y);
        total += weight;
        weight *= 0.6;
    }
    return saturate(0.36 + 0.95 * smoke / total);
}

// Veins of the smoke, from 0 to 1. With GetScreenPlace(), two dusts that touch share them
float Veins (float2 place, float time)
{
    return Fold(place * 0.0045, time, 4);
}

// The mist of the menus as PowderGraphic drew it for this frame. x: how far a place is out of the mist, negative inside. y: how much it hides what is written on it.
// zw: how far the mist pushed its smoke there
sampler2D _PowderField;
float4 _PowderSize; // Of the reference screen, then its inverse

// Place on the reference screen, from its lower left corner. Takes ComputeScreenPos()
float2 GetPlace (float4 screen)
{
    return screen.xy / screen.w * _PowderSize.xy;
}

float2 ReadField (float2 place)
{
    return tex2Dlod(_PowderField, float4(place * _PowderSize.zw, 0, 0)).xy;
}

// The sliders of PowderLook
float4 _PowderSmoke;  // x: light, y: density, z: randomness, w: contrast
float4 _PowderClouds; // x: size, y: size of the pools, z: how much depth the mist loses when it dissolves
float4 _PowderClock;  // Each part has its own time, so its speed can change without a jump. x: smoke, y: pools, z: grains, w: edges
float4 _PowderMotes;  // x: how many, y: light, z: push of the pointer, w: light around the titles and the items
float4 _PowderRise;   // How deep in the mist the smoke starts, then has all its light

// How much smoke there is at this distance out of the mist. It never reaches the edges: only black dust does
float GetRise (float clearness)
{
    return smoothstep(_PowderRise.x, _PowderRise.y, -clearness);
}

// The pointer, then the place where the smoke closes behind it, on the reference screen. Set by PowderGraphic
float4 _PowderPointer;

// saturate() with round ends: a sharp one would draw a line across the smoke
float SoftSaturate (float x)
{
    const float Round = 0.2;
    float2 near = max(Round - abs(float2(x, x - 1)), 0);
    return saturate(x) + (near.x * near.x - near.y * near.y) / (4 * Round);
}

// What is lit in the menus and must be seen well: center, radius, and how much the smoke leaves it. On the reference screen, set by PowderGraphic
float4 _PowderSpots[4];

// How far the wind took the smoke
float4 _PowderWind;

// The pointer pokes in the smoke, and it goes around what is lit. Gives where the smoke of a place comes from, and "clear", 1 where nothing is left
float2 Part (float2 place, out float clear)
{
    float2 pointer = _PowderPointer.xy;
    float2 wake = _PowderPointer.zw - pointer;
    float2 away = place - pointer;

    // 110 wide at the pointer, 50 at the end. When the wake is short, one width turns into the other over the same 110
    float along = SoftSaturate(dot(away, wake) / (dot(wake, wake) + 12100));
    away -= wake * along;
    float push = exp(-dot(away, away) / lerp(12100, 2500, along));
    push *= _PowderMotes.z;
    float2 moved = place - away * push * 0.45;
    clear = saturate(push * (0.5 - 0.3 * along));

    for (int i = 0; i < 4; i++)
    {
        float4 spot = _PowderSpots[i];
        if (spot.w <= 0) continue;

        away = place - spot.xy;
        float far = length(away) / spot.z;
        moved -= away * (0.5 * spot.w * exp(-far * far));
        clear = max(clear, spot.w * (1 - smoothstep(0.8, 1.7, far)));
    }
    return moved;
}

// Where the smoke of a place was before the wind, and before the mist pushed it. The layer behind goes slower
float2 Unblow (float2 place, float speed)
{
    return place - (_PowderWind.xy + tex2Dlod(_PowderField, float4(place * _PowderSize.zw, 0, 0)).zw) * speed;
}

float Noise (float2 p)
{
    float2 cell = floor(p);
    float2 f = p - cell;
    f = f * f * (3 - 2 * f);
    return lerp(
        lerp(Hash(cell).x, Hash(cell + float2(1, 0)).x, f.x),
        lerp(Hash(cell + float2(0, 1)).x, Hash(cell + 1).x, f.x), f.y);
}

// Soft clouds, from 0 to 1. A slow noise bends them, so they curl and never look like strokes
float Mist (float2 place, float time)
{
    float2 p = place * 0.0046 / _PowderClouds.x;
    p += 2.1 * float2(Noise(p * 0.7 + float2(time * 0.06, 3.7)), Noise(p * 0.7 + float2(9.2, -time * 0.05))) - 1;
    float smoke = 0;
    float weight = 0.5;
    for (int i = 0; i < 4; i++)
    {
        smoke += weight * Noise(p + time * (0.05 + 0.03 * i));
        p = float2(1.624 * p.x - 1.218 * p.y, 1.218 * p.x + 1.624 * p.y) + 5.3;
        weight *= 0.5;
    }

    // With more density the clouds are wider, with more contrast their edges are sharper
    float middle = 0.79 - 0.5 * _PowderSmoke.y;
    float soft = lerp(0.4, 0.08, _PowderSmoke.w);
    return smoothstep(middle - soft, middle + soft, smoke);
}

// A dust can change its grains: their size, and how many there are
static float GrainScale = 1;
static float GrainShare = 1;

// How thick one size of grains is. The grid that holds them is turned, or its lines would show
float Grains (float2 place, float2 moved, float size, float reach, float share, float2 turn, float seed)
{
    float2x2 turned = float2x2(turn.x, -turn.y, turn.y, turn.x);
    float2 inGrid = mul(turned, place - moved) / size;
    float2 home = floor(inGrid - 0.5);
    float thick = 0;
    for (int x = 0; x <= 1; x++)
    for (int y = 0; y <= 1; y++)
    {
        float2 cell = home + float2(x, y);
        float3 random = Hash(cell + seed);
        float3 more = Hash(cell.yx + seed + 71.7);
        float2 center = cell + 0.5 + (random.xy - 0.5) * 0.5;

        // Each grain has its own size, and ends at its own distance from the dust
        float clearness = GetClearness(mul(center * size, turned) + moved);
        float age = saturate(clearness / (reach * (0.2 + 0.8 * random.z)));
        float radius = (0.3 + 0.45 * more.y * more.y) * (1 - age * age);
        float2 toGrain = inGrid - center;
        float inside = saturate(1 - dot(toGrain, toGrain) / max(radius * radius, 0.0001));
        thick += inside * inside * step(more.x, share);
    }
    return thick;
}

// The five sizes of grains together, from large to tiny
float AllGrains (float2 place, float2 flow, float reach, float loose, float seed)
{
    float ahead = reach * loose;
    float size = reach * GrainScale;
    float thick = Grains(place, flow, size * 0.5, ahead * 0.9, 0.8 * GrainShare, float2(0.921, 0.389), seed);
    thick += Grains(place, flow * 1.3, size * 0.33, ahead * 1.2, 0.75 * GrainShare, float2(0.071, 0.997), seed + 13);
    thick += Grains(place, flow * 1.6, size * 0.21, ahead * 1.5, 0.65 * GrainShare, float2(-0.857, 0.516), seed + 26);
    thick += Grains(place, flow * 2, size * 0.135, ahead * 1.8, 0.5 * GrainShare, float2(-0.848, -0.53), seed + 39);
    thick += Grains(place, flow * 2.4, size * 0.085, ahead * 2.1, 0.35 * GrainShare, float2(0.088, -0.996), seed + 52);
    return thick;
}

#endif
