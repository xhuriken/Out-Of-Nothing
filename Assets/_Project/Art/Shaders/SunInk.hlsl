// Shared by the shaders of the Sun, the lasers and the fusion machine: noise, ink and flat shapes. Colors are in gamma space until the end.
#ifndef SUN_INK_INCLUDED
#define SUN_INK_INCLUDED

#define PI 3.14159265

float InkRandom (float2 p)
{
    float3 q = frac(p.xyx * 0.1031);
    q += dot(q, q.yzx + 33.33);
    return frac((q.x + q.y) * q.z);
}

float InkNoise (float2 p)
{
    float2 cell = floor(p);
    float2 f = p - cell;
    f = f * f * (3 - 2 * f);
    float bottom = lerp(InkRandom(cell), InkRandom(cell + float2(1, 0)), f.x);
    float top = lerp(InkRandom(cell + float2(0, 1)), InkRandom(cell + 1), f.x);
    return lerp(bottom, top, f.y);
}

float InkLayers (float2 p, float frequency)
{
    return 0.125 * InkNoise(p * frequency) + 0.25 * InkNoise(p * frequency * 0.5 + 3) + 0.5 * InkNoise(p * frequency * 0.25 + 7);
}

// Same recipe as the ground and the black hole: two noises that slide over each other, then a noise of the result
float Ink (float2 p, float frequency, float time)
{
    float n = InkLayers(p + time, frequency) * InkLayers(p - time + 9, frequency);
    return InkLayers(n.xx, 30);
}

// Sharp edge where a value passes a limit, one pixel wide
float Hard (float value, float limit)
{
    return saturate((value - limit) / max(fwidth(value), 0.004) + 0.5);
}

float Inside (float distance, float pixel)
{
    return saturate(0.5 - distance / pixel);
}

float Stroke (float distance, float width, float pixel)
{
    return saturate(0.5 - (abs(distance) - width * 0.5) / pixel);
}

// Filaments that stick to the edge of a disc, like in the black hole. x: thin lines, y: the spots they surround
float2 Lace (float2 p, float radius, float time, float reach)
{
    float d = length(p) / radius;
    float n = Ink(p * 1.25 / pow(radius, 0.45), 9, time);
    float limit = lerp(0.72, 0.4, smoothstep(1 - reach, 1, d));
    float width = max(fwidth(n), 0.003);
    float thin = saturate(1.7 - abs(n - limit) / width) * step(width, 0.35);
    return float2(thin, Hard(n, limit)) * smoothstep(1 - reach * 1.15, 1 - reach * 0.55, d);
}

// Color of the light of the Sun: ember, red, orange, yellow, blue, white
float3 GetHeatColor (float heat)
{
    float3 color = lerp(float3(0.1, 0.06, 0.06), float3(0.72, 0.1, 0.03), saturate(heat / 0.25));
    color = lerp(color, float3(1, 0.55, 0.05), saturate((heat - 0.25) / 0.25));
    color = lerp(color, float3(1, 0.8, 0.26), saturate((heat - 0.5) / 0.2));
    color = lerp(color, float3(0.25, 0.58, 1), saturate((heat - 0.7) / 0.16));
    return lerp(color, float3(0.74, 0.9, 1), saturate((heat - 0.86) / 0.14));
}

#endif
