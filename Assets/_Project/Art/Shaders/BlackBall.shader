// The black ball. It starts as a small round ball with one eye. With _Evolution, its outline waves more, tentacles grow,
// glowing veins cover its skin and more eyes open. With _Rage, it turns red and shakes. With _Hunger it gets gray, thin and tired, and _Death closes its eyes.
// A tentacle goes around each prey, and a mouth opens on the body in front of it. One quad, see BlackBallLook.cs. Places are in parts of the radius of the ball.
Shader "OutOfNothing/BlackBall"
{
    Properties
    {
        _YoungRim ("Outline of a young ball", Color) = (0.34, 0.34, 0.42, 1)
        _OldRim ("Outline of an old one", Color) = (0.46, 0.3, 0.62, 1)
        _Vein ("Light of the veins", Color) = (0.42, 0.13, 0.62, 1)
        _VeinStrength ("Strength of the veins", Range(0, 3)) = 1
        _Eye ("Main eye", Color) = (0.92, 0.92, 1, 1)
        _SmallEye ("Small eyes", Color) = (0.8, 0.7, 0.95, 1)
        _RageColor ("Eyes and veins out of control", Color) = (1, 0.2, 0.13, 1)
        _Tooth ("Teeth", Color) = (0.93, 0.9, 0.86, 1)
        _Gum ("Gums", Color) = (0.55, 0.05, 0.12, 1)
        _RimWidth ("Width of the outline (units)", Range(0.02, 0.2)) = 0.08
        [PerRendererData] _Evolution ("Evolution", Range(0, 1)) = 0
        [PerRendererData] _Radius ("Radius (units)", Float) = 0.36
        [PerRendererData] _Seed ("Seed", Float) = 0
        [PerRendererData] _Bite ("Bite", Range(0, 1)) = 0
        [PerRendererData] _Rage ("Rage", Range(0, 1)) = 0
        [PerRendererData] _Ghost ("Ghost", Range(0, 1)) = 0
        [PerRendererData] _Hunger ("Hunger", Range(0, 1)) = 0
        [PerRendererData] _Death ("Death", Range(0, 1)) = 0
        [PerRendererData] _Reach ("Half of the quad", Float) = 2.2
        [PerRendererData] _Look ("Where it looks", Vector) = (0, 0, 0, 0)
        [PerRendererData] _Poke ("Click. xy: place, z: age", Vector) = (0, 0, 1, 0)
    }
    SubShader
    {
        Tags { "Queue" = "Transparent" "RenderType" = "Transparent" "IgnoreProjector" = "True" }
        Cull Off
        ZWrite Off
        Blend SrcAlpha OneMinusSrcAlpha

        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.0
            #include "UnityCG.cginc"

            #define TAU 6.2831853
            #define PI_ 3.1415927
            #define TENTACLES 9
            #define SMALL_EYES 6

            // Same number as in BlackBallLook.cs
            #define GRABS 8
            #define TEETH 9

            struct v2f
            {
                float4 pos : SV_POSITION;
                float2 place : TEXCOORD0;
            };

            float4 _YoungRim;
            float4 _OldRim;
            float4 _Vein;
            float _VeinStrength;
            float4 _Eye;
            float4 _SmallEye;
            float _RimWidth;
            float _Evolution;
            float _Radius;
            float _Seed;
            float _Bite;
            float _Reach;
            float4 _Tooth;
            float4 _Gum;
            float4 _Grabs[GRABS]; // xy: place of the prey, z: its radius, w: how far the tentacle is (0 when not used)
            float _Mouths[GRABS]; // From 0 for no mouth to 1
            float _Rage;
            float _Ghost;
            float _Hunger;
            float _Death;
            float4 _RageColor;
            float4 _Look;
            float4 _Poke; // xy: place of the last click, z: its age from 0 to 1 (over)

            v2f vert (appdata_base v)
            {
                v2f o;
                o.pos = UnityObjectToClipPos(v.vertex);
                o.place = (v.texcoord.xy * 2 - 1) * _Reach;
                return o;
            }

            float Random (float i)
            {
                return frac(sin(i * 12.9898 + 4.1) * 43758.5453);
            }

            float Random2 (float2 p)
            {
                float3 q = frac(p.xyx * 0.1031);
                q += dot(q, q.yzx + 33.33);
                return frac((q.x + q.y) * q.z);
            }

            float Noise (float2 p)
            {
                float2 cell = floor(p);
                float2 f = p - cell;
                f = f * f * (3 - 2 * f);
                float bottom = lerp(Random2(cell), Random2(cell + float2(1, 0)), f.x);
                float top = lerp(Random2(cell + float2(0, 1)), Random2(cell + 1), f.x);
                return lerp(bottom, top, f.y);
            }

            // Joins two shapes without a corner
            float SmoothMin (float a, float b, float k)
            {
                float h = saturate(0.5 + 0.5 * (b - a) / k);
                return lerp(b, a, h) - k * h * (1 - h);
            }

            // Distance to the outline: under 0 inside the ball
            float GetBody (float2 place, float time)
            {
                float distance = length(place);
                float angle = atan2(place.y, place.x);
                float waves = sin(3 * angle + 1.1 * time + _Seed) + 0.6 * sin(5 * angle - 1.7 * time + _Seed * 3) + 0.4 * sin(8 * angle + 2.3 * time);
                float body = distance - 0.97 - (0.012 + 0.05 * _Evolution + 0.05 * _Bite) * smoothstep(0.2, 0.8, distance) * waves;

                for (int i = 0; i < TENTACLES; i++)
                {
                    // They grow one after the other
                    float start = 0.1 + 0.085 * i;
                    float grown = smoothstep(start, start + 0.22, _Evolution);
                    if (grown <= 0) continue;

                    float turn = TAU * i * 0.618 + _Seed + 0.15 * sin(0.7 * time + i * 2);
                    float2 forward = float2(cos(turn), sin(turn));
                    float2 side = float2(-forward.y, forward.x);
                    float size = grown * (0.45 + 0.5 * Random(i));
                    float along = dot(place, forward);
                    float part = saturate((along - 0.7) / (size + 0.25));

                    // It swings like a tail, and its tip reaches for the prey
                    float across = dot(place, side);
                    across -= 0.2 * size * sin(4 * (along - 0.7) / (size + 0.25) - 2.2 * time + i * 1.7) * part;
                    across -= dot(_Look.xy, side) * 0.35 * size * part * part;
                    float width = (0.21 * pow(1 - part + 0.0001, 0.8) + 0.022) * (0.35 + 0.65 * grown);
                    float beyond = max(max(along - 0.95 - size, 0.5 - along), 0);
                    body = SmoothMin(body, length(float2(beyond, across)) - width, 0.14);
                }
                return body;
            }

            // Adds a tentacle that goes to a prey, then around it by both sides
            float AddGrab (float body, float2 place, float4 grab, float time, float seed)
            {
                float gap = max(length(grab.xy), 0.001);
                float2 forward = grab.xy / gap;
                float along = dot(place, forward);
                float thickness = 0.035 + 0.07 * min(grab.z, 1.2);
                float end = 0.6 + (max(gap - grab.z, 0.6) - 0.6) * min(grab.w * 2, 1);
                float part = saturate((along - 0.6) / max(end - 0.6, 0.05));
                float across = dot(place, float2(-forward.y, forward.x)) + 1.4 * thickness * part * (1 - part) * sin(6 * part - 5 * time + seed);
                float beyond = max(max(along - end, 0.4 - along), 0);
                body = SmoothMin(body, length(float2(beyond, across)) - thickness * (2.2 - 1.2 * part), 0.12);

                float around = saturate(grab.w * 2 - 1);
                if (around <= 0) return body;

                // Angle from the side of the ball: the two ends meet at the back
                float2 fromPrey = place - grab.xy;
                float distance = length(fromPrey) + 0.0001;
                float angle = acos(clamp(-dot(fromPrey, forward) / distance, -1, 1));
                float last = around * 2.9;
                float ring = grab.z + thickness * 0.5 + 0.02 * sin(5 * angle - 4 * time);
                float width = thickness * (1 - 0.6 * min(angle / 2.9, 1));
                float tip = sqrt(max(distance * distance + ring * ring - 2 * distance * ring * cos(angle - last), 0));
                return SmoothMin(body, (angle < last ? abs(distance - ring) : tip) - width, 0.06);
            }

            // Opens a mouth in the body, with teeth around the hole. Teeth and gums: how much of them is there
            float OpenMouth (float body, float2 place, float2 forward, float size, float open, float pixel, inout float teeth, inout float gums)
            {
                float radius = size * open;
                float lips = length(place - forward * 0.72) - (0.22 + 0.95 * radius);
                body = SmoothMin(body, lips, 0.18);

                float2 fromHole = place - forward * (1 + 0.35 * radius);
                float edge = length(fromHole) - radius;
                float tooth = 0.42 * radius * (1 - abs(2 * frac(atan2(fromHole.y, fromHole.x) / TAU * TEETH) - 1));
                float isInLips = saturate(0.5 - max(body, lips - 0.04) / pixel);
                teeth = max(teeth, saturate(0.5 - edge / pixel) * saturate(0.5 + (edge + tooth) / pixel) * isInLips * smoothstep(0, 0.25, open));
                gums = max(gums, smoothstep(0.22 * size, 0, edge) * saturate(0.5 + edge / pixel) * open);
                return max(body, -(edge + tooth));
            }

            // Draws an eye over the color. Open: from 0 to 1. Slit: 0 for no pupil, 1 for the thin one of a beast
            float3 DrawEye (float3 color, float2 place, float2 center, float radius, float open, float slit, float3 light, float pixel)
            {
                float2 inside = (place - center) / radius;
                inside.y /= max(open, 0.02);
                float eye = saturate(0.5 - (length(inside) - 1) * radius * max(open, 0.3) / pixel) * smoothstep(0, 0.12, open);
                float2 fromPupil = (inside - _Look.xy * 0.35) / float2(0.62 - 0.32 * slit, 0.72);
                float pupil = saturate(0.5 - (length(fromPupil) - 1) * radius * 0.4 / pixel) * smoothstep(0, 0.3, slit);
                return lerp(color, light * (1 - pupil), eye);
            }

            fixed4 frag (v2f i) : SV_Target
            {
                float time = _Time.y;
                float pixel = max(fwidth(i.place.x) * 1.5, 0.0001);

                // The whole flesh waves
                float2 place = i.place + 0.03 * (1 + 2 * _Evolution) * float2(sin(3.1 * i.place.y + 1.7 * time + _Seed), sin(2.7 * i.place.x - 1.3 * time + _Seed * 2));
                place += 0.05 * sin(PI_ * _Death) * float2(sin(43 * time), sin(51 * time + 2));
                place += 0.025 * _Rage * (1 - _Hunger) * float2(sin(31 * time), sin(37 * time + 1));

                // A click makes a dent in the flesh, and a wave of light runs from there
                float2 fromPoke = i.place - _Poke.xy;
                float pokeDistance = length(fromPoke);
                float poke = 1 - _Poke.z;
                float pokeGap = (pokeDistance - 2.4 * _Poke.z) / 0.17;
                float pokeWave = poke * exp(-pokeGap * pokeGap);
                place += fromPoke / max(pokeDistance, 0.05) * (0.07 * pokeWave);
                float body = GetBody(place, time);
                body += 0.17 * poke * poke * cos(11 * _Poke.z) * smoothstep(0.95, 0, pokeDistance) * smoothstep(0.2, 0.9, length(place));

                // The main eye goes to the other side of the mouths
                float teeth = 0;
                float gums = 0;
                float2 eyeShift = 0;
                for (int k = 0; k < GRABS; k++)
                {
                    float4 grab = _Grabs[k];
                    if (grab.z <= 0) continue;

                    if (grab.w > 0) body = AddGrab(body, place, grab, time, k * 2);
                    if (_Mouths[k] <= 0) continue;

                    float2 forward = grab.xy / max(length(grab.xy), 0.001);
                    body = OpenMouth(body, place, forward, clamp(grab.z * 1.15, 0.24, 0.8), _Mouths[k], pixel, teeth, gums);
                    eyeShift -= forward * (0.45 * _Mouths[k]);
                }
                eyeShift = clamp(eyeShift, -0.3, 0.3);
                // The skin sticks to the bones
                float bones = 0.5 + 0.5 * sin(atan2(place.y, place.x) * 7 + _Seed + 0.4 * sin(0.8 * time));
                body += 0.13 * _Hunger * (1 - 0.7 * _Death) * bones * smoothstep(0.3, 0.9, length(place));
                float alpha = saturate(0.5 - body / pixel);
                clip(alpha - 0.002);

                // The skin has the same grain at any size: a big ball shows more of it
                float2 skin = place * _Radius * 1.6 + float2(_Seed, 0);
                float flow = time * 0.12;
                skin += 2 * float2(Noise(skin + float2(flow, 0)), Noise(skin + float2(7, -flow)));
                skin.y += flow;
                float grain = 0.5 * Noise(skin) + 0.3 * Noise(skin * 2.1 + float2(5, 3)) + 0.2 * Noise(skin * 4.3 + float2(1, 9));
                float vein = smoothstep(0.8, 0.99, 1 - abs(2 * grain - 1)) * smoothstep(0.05, 0.7, _Evolution);
                float beat = 0.55 + 0.45 * sin(2.4 * time - 3 * length(place)) + _Bite + 0.35 * _Rage * sin(9 * time);
                float3 color = lerp(_Vein.rgb, _RageColor.rgb * 0.8, _Rage) * (0.08 * _Evolution * smoothstep(0.35, 0.75, grain) + vein * beat * _VeinStrength);

                color += lerp(_Vein.rgb, _RageColor.rgb, _Rage) * (1.1 * pokeWave * (0.45 + grain));

                float rim = smoothstep(-_RimWidth * 1.4, -_RimWidth * 0.6, body * _Radius);
                color = lerp(color, lerp(_YoungRim.rgb, _OldRim.rgb, _Evolution) * lerp(1, float3(1.3, 0.35, 0.3), _Rage), rim);
                color = lerp(color, _Gum.rgb, gums * 0.8);
                color = lerp(color, _Tooth.rgb, teeth);
                float3 smallEye = lerp(_SmallEye.rgb, _RageColor.rgb, _Rage);
                float3 mainEye = lerp(_Eye.rgb, _RageColor.rgb, _Rage);

                for (int j = 1; j <= SMALL_EYES; j++)
                {
                    float start = 0.28 + 0.1 * j;
                    float grown = smoothstep(start, start + 0.12, _Evolution);
                    if (grown <= 0) continue;

                    float turn = 2.4 * j + _Seed;
                    float2 center = (0.5 + 0.2 * Random(j + 20)) * float2(cos(turn), sin(turn));
                    float blink = smoothstep(0, 0.05, abs(frac(time * (0.1 + 0.07 * Random(j)) + Random(j + 3)) - 0.5));
                    color = DrawEye(color, place, center, 0.07 + 0.06 * Random(j + 9), grown * blink * saturate(1 - 0.45 * _Hunger - 2 * _Death), 1, smallEye, pixel);
                }

                float mainBlink = smoothstep(0, 0.03, abs(frac(time * 0.17 + _Seed) - 0.5));
                float open = mainBlink * (1 - 0.25 * smoothstep(0.4, 0.9, _Evolution)) * saturate(1 - 0.55 * _Hunger) * saturate(1.6 - 2 * _Death);
                open *= smoothstep(0.04, 0.16, abs(_Poke.z - 0.2)); // It blinks
                color = DrawEye(color, place, _Look.xy * 0.38 + eyeShift, 0.27, open, smoothstep(0.15, 0.5, _Evolution), mainEye, pixel);
                // No blood left. Dead, it has the gray of a BallShit
                float gray = dot(color, float3(0.3, 0.5, 0.2));
                color = lerp(color, gray * float3(0.9, 0.9, 0.88), 0.85 * _Hunger);
                color = lerp(color, float3(0.147, 0.147, 0.14), smoothstep(0.55, 1, _Death) * 0.8);

                // A ghost: the flesh is like smoke, and what shines stays
                float shine = saturate(3 * max(color.r, max(color.g, color.b)));
                alpha *= lerp(1, lerp(0.3, 0.85, shine), _Ghost);
                return fixed4(color, alpha);
            }
            ENDCG
        }
    }
}
