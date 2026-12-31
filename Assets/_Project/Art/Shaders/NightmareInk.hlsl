// Flat shapes shared by the shaders of the nightmare. The colors are the ones of the screen, and the result is multiplied by its alpha.
#ifndef NIGHTMARE_INK_INCLUDED
#define NIGHTMARE_INK_INCLUDED

#define PI 3.14159265
#define VIOLET float3(0.62, 0.2, 1)
#define CRIMSON float3(1, 0.094, 0.235)

float InkRandom(float2 p)
{
    float3 q = frac(p.xyx * 0.1031);
    q += dot(q, q.yzx + 33.33);
    return frac((q.x + q.y) * q.z);
}

// Same noise as SunInk.hlsl
float InkNoise(float2 p)
{
    float2 cell = floor(p);
    float2 f = p - cell;
    f = f * f * (3 - 2 * f);
    float bottom = lerp(InkRandom(cell), InkRandom(cell + float2(1, 0)), f.x);
    float top = lerp(InkRandom(cell + float2(0, 1)), InkRandom(cell + 1), f.x);
    return lerp(bottom, top, f.y);
}

float Inside(float distance, float pixel)
{
    return saturate(0.5 - distance / pixel);
}

float Stroke(float distance, float width, float pixel)
{
    return Inside(abs(distance) - width * 0.5, pixel);
}

// Distance to the shape of an eye, under 0 inside
float Almond(float2 p, float width, float height)
{
    p = abs(p);
    float slope = 2 * height * p.x / (width * width);
    float edge = (p.y - height * (1 - p.x * p.x / (width * width))) / sqrt(1 + slope * slope);
    return p.x < width ? edge : length(p - float2(width, 0));
}

void Paint(inout float4 result, float3 color, float strength)
{
    result = lerp(result, float4(GammaToLinearSpace(color), 1), saturate(strength));
}
#endif
