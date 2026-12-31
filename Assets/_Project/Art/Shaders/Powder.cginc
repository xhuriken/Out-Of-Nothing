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

// The pointer, then the place where the smoke closes behind it, on the reference screen from its lower left corner. Set by PowderGraphic
float4 _PowderPointer;

// The pointer pushes the smoke aside. Gives where the smoke of a place comes from, and "clear", 1 where nothing is left
float2 Part (float2 place, out float clear)
{
    float4 pointer = _PowderPointer;
    #if UNITY_UV_STARTS_AT_TOP
    if (_ProjectionParams.x > 0) pointer.yw = 1080 - pointer.yw;
    #endif

    float2 wake = pointer.zw - pointer.xy;
    float2 away = place - pointer.xy;
    float along = saturate(dot(away, wake) / (dot(wake, wake) + 1));
    away -= wake * along;
    float push = exp(-dot(away, away) / lerp(16900, 2500, along)); // 130 wide at the pointer, 50 at the end
    clear = push * (1 - 0.4 * along);
    return place - away * push * 0.65;
}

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
    float thick = Grains(place, flow, reach * 0.5, ahead * 0.9, 0.8, float2(0.921, 0.389), seed);
    thick += Grains(place, flow * 1.3, reach * 0.33, ahead * 1.2, 0.75, float2(0.071, 0.997), seed + 13);
    thick += Grains(place, flow * 1.6, reach * 0.21, ahead * 1.5, 0.65, float2(-0.857, 0.516), seed + 26);
    thick += Grains(place, flow * 2, reach * 0.135, ahead * 1.8, 0.5, float2(-0.848, -0.53), seed + 39);
    thick += Grains(place, flow * 2.4, reach * 0.085, ahead * 2.1, 0.35, float2(0.088, -0.996), seed + 52);
    return thick;
}

#endif
