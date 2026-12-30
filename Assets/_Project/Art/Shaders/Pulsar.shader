// Two Suns melt into one, which bursts and leaves a pulsar: a tiny hard star that beats. See PulsarScreen.cs.
// One quad over the whole view. The result is already multiplied by its alpha, so it can both light and hide the game.
// Places are in units of the Suns: the script divides everything by the same size.
Shader "OutOfNothing/Pulsar"
{
    Properties
    {
        _Center ("Center. z: size of a unit, w: how dark the rest of the game is", Vector) = (0, 0, 1, 0)
        _Suns ("Places of the two Suns", Vector) = (-2, 0, 2, 0)
        _Body ("Bodies. x, y: radius of the Suns, z: how much they melt together, w: heat", Vector) = (1.5, 1.5, 0.5, 0.5)
        _Dance ("Dance. x: length of the arms of fire, y: angle, z: strength of the waves, w: circles that fall", Vector) = (0, 0, 0, 0)
        _Phase ("x: dark, y: time since the birth or -1, z: 1 while the bodies show, w: time since a shock or -1", Vector) = (0, -1, 1, -1)
        _Star ("Star. x: radius, y: beat, z: missed beat, w: strength", Vector) = (0.8, 0, 0, 0)
        _Beats ("Next beats. x, y: radius of the circles, z, w: strength", Vector) = (0, 0, 0, 0)
        _Force ("Force of the shock", Range(0, 1)) = 1
        _Flash ("Strength of the flashes", Range(0, 1)) = 1
    }
    SubShader
    {
        Tags { "Queue" = "Transparent" "RenderType" = "Transparent" "IgnoreProjector" = "True" }
        Cull Off
        ZWrite Off
        ZTest Always
        Blend One OneMinusSrcAlpha

        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.0
            #include "UnityCG.cginc"
            #include "SunInk.hlsl"

            struct v2f
            {
                float4 pos : SV_POSITION;
                float2 place : TEXCOORD0;
            };

            float4 _Center;
            float4 _Suns;
            float4 _Body;
            float4 _Dance;
            float4 _Phase;
            float4 _Star;
            float4 _Beats;
            float _Force;
            float _Flash;

            // The rings of the beats. x: radius, y: strength, z: 1 for a good one
            float4 _Rings[4];

            v2f vert (appdata_base v)
            {
                v2f o;
                o.pos = UnityObjectToClipPos(v.vertex);
                o.place = (mul(unity_ObjectToWorld, v.vertex).xy - _Center.xy) / _Center.z;
                return o;
            }

            // Paints over what is already there. The result is multiplied by its alpha
            void Paint (inout float4 result, float3 color, float strength)
            {
                strength = saturate(strength);
                result = lerp(result, float4(GammaToLinearSpace(saturate(color)), 1), strength);
            }

            void AddLight (inout float4 result, float3 color)
            {
                result.rgb += GammaToLinearSpace(saturate(color));
            }

            float Step (float value, float limit, float width)
            {
                return saturate((value - limit) / max(width, 0.02) + 0.5);
            }

            float2 Turn (float2 p, float angle)
            {
                float c = cos(angle);
                float s = sin(angle);
                return float2(c * p.x + s * p.y, c * p.y - s * p.x);
            }

            // The heavier the dance, the tighter the waves: thin lines that wind around the Suns and leave
            void ShowWaves (inout float4 result, float r, float angle, float pixel)
            {
                float wave = sin(2 * (angle - _Dance.y) + r * 1.5);
                float thin = Stroke(wave / 1.6, 0.045, pixel * 1.2) * step(0, cos(2 * (angle - _Dance.y) + r * 1.5));
                AddLight(result, lerp(GetHeatColor(_Body.w), 1, 0.3) * (thin * _Dance.z * 0.55 * smoothstep(16, 3, r)));
            }

            // Two arms of fire, one behind each Sun. They trail in the turn
            void ShowArms (inout float4 result, float r, float angle, float pixel, float time)
            {
                float start = length(_Suns.xy - _Suns.zw) * 0.5;
                float reach = 7 * _Dance.x;
                float part = saturate((r - start) / max(reach, 0.01));
                float trail = 2.3 * pow(part, 0.7);
                float turned = angle - _Dance.y + trail;
                turned = (frac(turned / PI + 0.5) - 0.5) * PI;

                float slope = 2.3 * 0.7 * r / (max(reach, 0.01) * pow(max(part, 0.02), 0.3));
                float across = turned * r / sqrt(1 + slope * slope);
                float wide = 0.62 * (1 - part) * saturate(_Dance.x * 2) * (0.9 + 0.1 * sin(r * 5 - time * 9));
                float isThere = step(start, r) * step(0.01, wide) * step(part, 0.985);
                float v = across / max(wide, 0.01);
                float inner = 1 - abs(v);
                float strands = InkNoise(float2(v * 3.2 + 7, part * 9 - time * 3)) * 0.65 + InkNoise(float2(v * 8, part * 16 - time * 5)) * 0.35;
                float blur = pixel * 4 / max(wide, 0.03);

                float3 light = GetHeatColor(_Body.w);
                float3 color = lerp(light * float3(0.75, 0.3, 0.35), light, Step(strands + inner * 0.5, 0.55, blur));
                color = lerp(color, lerp(light, float3(1, 0.98, 0.92), 0.75), Step(strands + inner * 0.45, 0.88, blur));
                float edge = abs(across) - wide;
                Paint(result, color * Inside(edge, pixel), Inside(edge - 0.1, pixel) * isThere);
            }

            // The two Suns. Their edges melt into each other, and their light too
            void ShowBodies (inout float4 result, float2 p, float pixel, float time)
            {
                float first = length(p - _Suns.xy) - _Body.x;
                float second = length(p - _Suns.zw) - _Body.y;
                float melt = max(_Body.z, 0.001);
                float side = saturate(0.5 + 0.5 * (second - first) / melt);
                float edge = lerp(second, first, side) - melt * side * (1 - side);
                float radius = lerp(_Body.y, _Body.x, side);

                float heat = _Body.w;
                float3 light = GetHeatColor(heat);
                float3 bright = lerp(light, float3(1, 0.985, 0.93), 0.72);
                float3 deep = lerp(float3(0.62, 0.06, 0), float3(0.85, 0.24, 0), smoothstep(0.2, 0.5, heat));
                deep = lerp(deep, float3(0.05, 0.22, 0.95), smoothstep(0.72, 0.84, heat));

                // Same recipe as the Sun, but the depth comes from the melted edge
                float d = 1 + edge / radius;
                float2 q = Turn(p, _Dance.y);
                float edgeInk = 0.1 * (Ink(q * 0.7, 5, time * 0.05 + 4) - 0.45);
                float core = 0.3 + 0.42 * smoothstep(0.35, 0.9, heat);
                float3 color = lerp(deep, light, Hard(edgeInk * 1.3 - d, -0.96));
                color = lerp(color, lerp(light, bright, 0.55), Hard(edgeInk - d, -core - 0.13));
                color = lerp(color, bright, Hard(edgeInk - d, -core));

                float n = Ink(q * 1.05, 9, time * 0.05);
                float limit = lerp(0.72, 0.4, smoothstep(0.64, 1, d));
                float width = max(fwidth(n), 0.003);
                float near = smoothstep(0.6, 0.8, d);
                color = lerp(color, float3(0.01, 0.006, 0.004), Hard(n, limit) * near);
                color = lerp(color, lerp(deep, bright, 0.15), saturate(1.7 - abs(n - limit) / width) * step(width, 0.35) * near);
                color *= Inside(edge, pixel);
                color = lerp(color, lerp(light, bright, 0.4), Stroke(edge + 0.02, 0.085, pixel));
                Paint(result, color, Inside(edge - 0.13, pixel));
            }

            // Circles that fall on the body just before it bursts
            void ShowFall (inout float4 result, float r, float pixel)
            {
                float charge = _Dance.w;
                for (int i = 0; i < 4; i++)
                {
                    float fall = frac(charge * charge * 3 + i / 4.0);
                    float circle = lerp(13, 0.4, fall * fall * (3 - 2 * fall));
                    Paint(result, lerp(float3(0.36, 0.68, 1), 1, fall), Stroke(r - circle, 0.03 + 0.12 * fall, pixel) * fall * charge);
                }
            }

            // Two bodies hit each other: a flash, a blade of light across them, and two flat rings
            void ShowShock (inout float4 result, float2 p, float r, float pixel)
            {
                float time = _Phase.w;
                float2 q = Turn(p, _Dance.y);
                float open = 1 - exp(-time * 9);
                float left = exp(-time * 3.2);
                float reach = 22 * open * _Force;
                float blade = abs(q.x) - 0.55 * _Force * left * smoothstep(reach + 0.1, 0, abs(q.y));
                float isBlade = step(abs(q.y), reach) * step(0.02, left);
                Paint(result, lerp(GetHeatColor(_Body.w), 1, 0.4), Inside(blade - 0.16 * left, pixel) * isBlade * left * 1.5);
                Paint(result, 1, Inside(blade, pixel) * isBlade * left * 2);

                float grown = 1 - exp(-time * 2);
                float thin = exp(-time * 2.2);
                Paint(result, 1, Stroke(r - 20 * _Force * grown, 1.5 * thin * _Force, pixel) * thin * 1.5);
                Paint(result, float3(1, 0.7, 0.2), Stroke(r - 14 * _Force * grown, 0.8 * thin * _Force, pixel) * thin * 1.4);
                Paint(result, 1, 1.15 * exp(-time * 11) * _Flash * _Force);
            }

            // The burst: an hourglass of ink, blue inside and gold outside, then flat rings
            void ShowBirth (inout float4 result, float2 p, float r, float angle, float pixel)
            {
                float time = _Phase.y;
                float axis = angle - 1.1;
                float grown = 1 - exp(-time * 1.5);
                float2 direction = p / max(r, 0.001);
                float jagged = 0.22 * (InkNoise(direction * 5 + time * 0.6) - 0.5);
                float size = 15 * grown * (1 + 0.38 * cos(2 * axis) + jagged);
                float edge = r - size;
                float ink = Hard(Ink(p * (0.8 / (1 + time * 1.2)), 3, time * 0.03), 0.3 + time * 0.06);
                float inside = Inside(edge, pixel);
                float left = exp(-time * 0.9);
                Paint(result, 0.01, inside * 0.7 * left);
                float3 cloud = lerp(float3(0.16, 0.36, 1), float3(1, 0.5, 0.05), smoothstep(0.35, 0.85, r / max(size, 0.01)));
                Paint(result, cloud, ink * inside * left * step(r, size * 0.94));
                Paint(result, float3(1, 0.86, 0.5), Stroke(edge, 1.1 * exp(-time * 1.6), pixel) * left);

                // Two needles of light along the axis
                float2 q = Turn(p, 1.1);
                float needle = abs(q.y) - 0.34 * 1.8 * exp(-time * 1.7) * smoothstep(30 * grown + 0.1, 0, abs(q.x));
                Paint(result, float3(0.55, 0.8, 1), Inside(needle - 0.08, pixel) * exp(-time * 1.6));
                Paint(result, 1, Inside(needle, pixel) * exp(-time * 1.3));

                float fast = 1 - exp(-time * 1.15);
                float thin = exp(-time * 1.5);
                Paint(result, 1, Stroke(r - 26 * fast, 2.2 * thin, pixel) * thin * 1.6);
                Paint(result, float3(0.45, 0.74, 1), Stroke(r - 19 * fast, 1.2 * thin, pixel) * thin * 1.5);
                Paint(result, float3(1, 0.72, 0.16), Stroke(r - 34 * saturate(time * 1.4 - 0.5) * exp(-max(time - 1, 0) * 0.2), 0.9 * thin, pixel) * thin * 2 * step(0.36, time));

                // The whole screen stays white for a moment
                Paint(result, 1, 1.6 * exp(-max(time - 0.16, 0) * 6) * _Flash);
            }

            // The star and the lines of its force: loops that turn around a leaning axis, like nothing else in the game
            void ShowStar (inout float4 result, float2 p, float r, float pixel, float time)
            {
                float beat = _Star.y;
                float radius = _Star.x * (1 + 0.3 * beat);
                float3 blue = lerp(float3(0.42, 0.72, 1), float3(1, 0.25, 0.2), _Star.z);
                float2 q = Turn(p, 0.42 + 0.08 * sin(time * 0.7));

                for (int i = 0; i < 5; i++)
                {
                    float seen = cos(time * 1.6 + i * PI / 5);
                    float squeeze = max(abs(seen), 0.06);
                    float2 flat = float2(q.x / squeeze, q.y);
                    float away = max(length(flat), 0.001);
                    float s = abs(flat.x) / away;
                    float loop = (3 + 0.9 * beat) * _Star.x / 0.8;
                    float slope = 2 * loop * s * abs(flat.y) / (away * away);
                    float across = (away - loop * s * s) / sqrt(1 + slope * slope) * lerp(squeeze, 1, saturate(abs(q.y) / away));
                    float dashes = 0.55 + 0.45 * step(0.4, frac(flat.y * 0.8 - time * 1.4 * sign(seen)));
                    float isThere = step(radius, r) * _Star.w;
                    Paint(result, 0, Stroke(across, 0.13, pixel) * isThere * 0.8);
                    Paint(result, lerp(blue, 1, 0.5 * beat) * (0.45 + 0.55 * squeeze), Stroke(across, 0.05 + 0.03 * beat, pixel) * isThere * dashes);
                }

                // Two needles of light on the axis
                float needle = abs(q.x) - 0.1 * (1 + beat) * smoothstep(2.6 + 1.6 * beat, 0.5, abs(q.y));
                Paint(result, lerp(blue, 1, 0.6), Inside(needle, pixel) * step(abs(q.y), 2.6 + 1.6 * beat) * _Star.w);

                float edge = r - radius;
                float2 lace = Lace(p, radius, time * 0.15, 0.5);
                float3 color = lerp(float3(0.02, 0.05, 0.12), blue, lace.x);
                color = lerp(color, lerp(blue, 1, 0.85), Inside(r - radius * (0.45 + 0.4 * beat), pixel));
                color *= Inside(edge, pixel);
                color = lerp(color, lerp(blue, 1, 0.35 + 0.5 * beat), Stroke(edge + 0.02, 0.1, pixel));
                Paint(result, color, Inside(edge - 0.13, pixel) * _Star.w);
            }

            void ShowBeats (inout float4 result, float r, float pixel)
            {
                for (int i = 0; i < 4; i++)
                {
                    float3 ring = _Rings[i].xyz;
                    float3 color = lerp(float3(1, 0.23, 0.2), 1, ring.z);
                    Paint(result, 0, Stroke(r - ring.x, (0.16 + 0.42 * ring.y) * (0.4 + 0.6 * ring.z), pixel) * ring.y);
                    Paint(result, color, Stroke(r - ring.x, (0.07 + 0.24 * ring.y) * (0.4 + 0.6 * ring.z), pixel) * ring.y);
                    Paint(result, float3(0.45, 0.74, 1), Stroke(r - ring.x + 0.4, 0.09 * ring.y, pixel) * ring.y * ring.z);
                }
                Paint(result, float3(1, 0.83, 0), Stroke(r - _Beats.y, 0.07, pixel) * _Beats.w);
                Paint(result, 0, Stroke(r - _Beats.x, 0.26, pixel) * _Beats.z * 0.8);
                Paint(result, float3(1, 0.83, 0), Stroke(r - _Beats.x, 0.13, pixel) * _Beats.z);
            }

            float4 frag (v2f i) : SV_Target
            {
                float2 p = i.place;
                float time = _Time.y;
                float r = length(p);
                float angle = atan2(p.y, p.x);
                float pixel = max(fwidth(p.x) * 1.3, 0.0001);
                float4 result = 0;

                // Only the light of the Suns is left
                Paint(result, 0.004, _Center.w * smoothstep(2, 12, r));
                if (_Phase.z > 0.5)
                {
                    if (_Dance.z > 0) ShowWaves(result, r, angle, pixel);
                    if (_Dance.x > 0) ShowArms(result, r, angle, pixel, time);
                    ShowBodies(result, p, pixel, time);
                    if (_Dance.w > 0) ShowFall(result, r, pixel);
                }
                if (_Phase.w >= 0) ShowShock(result, p, r, pixel);
                if (_Phase.x > 0)
                {
                    Paint(result, 0, _Phase.x);
                    Paint(result, 1, Inside(r - 0.05 - 0.02 * sin(time * 40), pixel) * _Phase.x);
                }
                if (_Phase.y >= 0) ShowBirth(result, p, r, angle, pixel);
                if (_Star.w > 0)
                {
                    ShowStar(result, p, r, pixel, time);
                    ShowBeats(result, r, pixel);
                }
                return result;
            }
            ENDCG
        }
    }
}
