// The Nightmare Ball: a thin ring of twenty parts that stand up like lashes, one per click, around an eye that opens.
// It is drawn in two parts. The filaments of the black hole show between them.
// Before that, it is the black hole: its circles fall on its edge one by one and build the ring. See NightmareBall.cs. Everything counts from the radius of the ball.
Shader "OutOfNothing/NightmareEye"
{
    Properties
    {
        [PerRendererData] _Front ("0: the dark body, 1: what is over the light of the hole", Float) = 0
        [PerRendererData] _Reach ("Half of the quad", Float) = 2
        [PerRendererData] _Birth ("From the black hole to the eye", Range(0, 1)) = 1
        [PerRendererData] _HoleSize ("Radius of the black hole", Float) = 1.3
        [PerRendererData] _Open ("How open the eye is", Range(0, 1)) = 0
        [PerRendererData] _Look ("Where it looks", Vector) = (0, 0, 0, 0)
        [PerRendererData] _Pulse ("Pulse", Range(0, 1)) = 0
        [PerRendererData] _Dilate ("How far the pupil is open", Range(0, 1)) = 0
        [PerRendererData] _Rage ("From violet to crimson", Range(0, 1)) = 0
        [PerRendererData] _Power ("Power it took from the world", Range(0, 1)) = 0
        [PerRendererData] _Clock ("Real time", Float) = 0
    }
    SubShader
    {
        Tags { "Queue" = "Transparent" "RenderType" = "Transparent" "IgnoreProjector" = "True" }
        Cull Off
        ZWrite Off
        Blend One OneMinusSrcAlpha

        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.0
            #include "UnityCG.cginc"
            #include "NightmareInk.hlsl"

            #define COUNT 20
            #define RING 0.98
            #define THIN 0.034
            #define LID_WIDTH 0.8

            float _Front;
            float _Reach;
            float _Birth;
            float _HoleSize;
            float _Open;
            float4 _Look;
            float _Pulse;
            float _Dilate;
            float _Rage;
            float _Power;
            float _Clock;
            float _Lashes[COUNT];

            struct v2f
            {
                float4 pos : SV_POSITION;
                float2 place : TEXCOORD0;
            };

            v2f vert(appdata_base v)
            {
                v2f o;
                o.pos = UnityObjectToClipPos(v.vertex);
                o.place = (v.texcoord.xy * 2 - 1) * _Reach;
                return o;
            }

            float Ease(float value, float start, float duration)
            {
                return smoothstep(0, 1, saturate((value - start) / duration));
            }

            float4 DrawBirth(float2 p, float pixel)
            {
                float r = length(p);
                float pull = 0;
                float ring = 0;
                float bump = 0;
                for (int i = 0; i < 4; i++)
                {
                    pull += Ease(_Birth, 0.06 + 0.15 * i, 0.22) * 0.25;
                    ring += Ease(_Birth, 0.2 + 0.15 * i, 0.08) * 0.25;
                    bump += 0.045 * sin(PI * saturate((_Birth - 0.27 - 0.15 * i) / 0.13));
                }
                float radius = lerp(_HoleSize, RING + THIN * 0.5, pull) * (1 - bump);
                float4 result = 0;
                if (_Front < 0.5)
                {
                    for (int j = 3; j >= 0; j--)
                    {
                        float fall = Ease(_Birth, 0.06 + 0.15 * j, 0.22);
                        float circle = lerp(_HoleSize * (1.107 + 0.107 * j), radius - 0.02, fall);
                        Paint(result, VIOLET * saturate(fall * 1.1), Stroke(r - circle, lerp(0.02, THIN, fall), pixel) * lerp((0.26 - 0.06 * j) * Ease(_Birth, 0, 0.06), 1, fall));
                    }
                    Paint(result, 0, Inside(r - radius, pixel));
                    return result;
                }
                float thickness = THIN * ring;
                Paint(result, VIOLET, Stroke(r - radius + thickness * 0.5, thickness, pixel) * step(0.004, thickness));

                // Then the eyelid is drawn from the middle
                float lid = LID_WIDTH * Ease(_Birth, 0.76, 0.21);
                Paint(result, VIOLET, Inside(length(float2(max(abs(p.x) - lid, 0), p.y)) - THIN * 0.5, pixel) * step(0.01, lid));
                return result;
            }

            // One hair. Lying down, it follows the ring. It stands up around its root, and bends the other way
            float Hair(float2 p, float root, float lash, float size, float sway, float pixel)
            {
                float up = saturate(lash);
                float2 outward = float2(sin(root), cos(root));
                float2 along = float2(outward.y, -outward.x);
                float tilt = lash * 1.25 + sway * up;
                float2 way = along * cos(tilt) + outward * sin(tilt);
                float2 side = outward * cos(tilt) - along * sin(tilt);
                float2 q = p - outward * RING;
                q = float2(dot(q, way), dot(q, side));
                q.y += q.x * q.x * lerp(0.5, -0.55, up);
                float part = saturate(q.x / size);
                float width = THIN * 0.5 * lerp(1, 1.25 * (1 - part * part) + 0.05, up);
                return Inside(max(abs(q.y) - width, abs(q.x - size * 0.5) - size * 0.5), pixel);
            }

            // The pupil is a ball of the game: its ring, its dark inside, and a slit of light. Thin fibres go from it to the edge of the iris
            void DrawIris(inout float4 result, float2 q, float3 color, float seen, float pixel)
            {
                float r = length(q);
                float grown = 0.95 * _Dilate * _Dilate;
                float ball = 0.215 + 0.02 * _Pulse + grown;
                float hole = ball * 0.66 + grown * 0.3;
                float edge = 0.335 + 0.01 * _Pulse + grown;

                float2 around = q / max(r, 0.001);
                float fibre = InkNoise(around * 13 + r * 3 + 20) * 0.6 + InkNoise(around * 31 + r * 5 + 50) * 0.4;
                float across = saturate((r - ball) / max(edge - ball, 0.001));
                float light = smoothstep(0.35, 0.75, fibre) * lerp(0.75, 0.15, across);
                Paint(result, color * light, Inside(r - edge, pixel) * seen);
                Paint(result, color * 0.7, Stroke(r - edge, THIN * 0.5, pixel) * seen);

                // Same light as the ring of a ball: darker inside
                Paint(result, 0, Inside(r - ball - 0.012, pixel) * seen);
                Paint(result, color * lerp(0.72, 1, saturate((r - hole) / max(ball - hole, 0.001))), Inside(max(r - ball, hole - r), pixel) * seen);
                float2 slit = float2(0.03 * (1 + 0.9 * _Pulse), 0.1) * max(1 - _Dilate, 0.001);
                Paint(result, 1, Inside((length(q / slit) - 1) * slit.x, pixel) * seen);
            }

            float4 DrawEye(float2 p, float pixel)
            {
                float r = length(p);
                float turn = frac(atan2(p.x, p.y) / (2 * PI) + 1) * COUNT;
                int slot = min((int)turn, COUNT - 1);
                float3 color = lerp(VIOLET, CRIMSON, _Rage);
                float4 result = 0;

                // What the ring held flows out where it is open, like a dark smoke
                int next = slot == COUNT - 1 ? 0 : slot + 1;
                float free = saturate(lerp(_Lashes[slot], _Lashes[next], smoothstep(0, 1, frac(turn))));
                float2 around = p / max(r, 0.001);
                float smoke = InkNoise(around * 3.5 + float2(0, _Clock * 0.35)) * 0.65 + InkNoise(around * 8 - float2(_Clock * 0.5, 0)) * 0.35;
                float edge = 1 + free * (0.02 + (0.3 + 0.55 * _Power) * smoke * smoke);
                if (_Front < 0.5)
                {
                    Paint(result, 0, 1 - smoothstep(edge - 0.12 * free - pixel, edge + pixel, r));
                    return result;
                }

                for (int i = -2; i <= 1; i++)
                {
                    int n = slot + i;
                    n = n < 0 ? n + COUNT : n >= COUNT ? n - COUNT : n;
                    float root = n * 2 * PI / COUNT;
                    float wind = (0.09 + 0.2 * _Power) * sin(_Clock * 2 + n * 1.7);
                    float grown = 0.32 + (0.16 + 0.07 * sin(n * 4.1) + 0.3 * _Power) * saturate(_Lashes[n]);
                    Paint(result, color, Hair(p, root, _Lashes[n], grown, wind, pixel));
                    Paint(result, color * 0.75, Hair(p, root + 0.17, _Lashes[n], grown * 0.6, wind + 0.12, pixel) * step(0.02, _Lashes[n]));
                }

                // The upper lid opens more than the lower one, and the inner corner is a bit lower
                float2 e = p - float2(0, 0.03 * _Open * sin(p.x * 2));
                float height = (e.y > 0 ? 0.5 : 0.37) * _Open;
                float lid = Almond(e, LID_WIDTH, height);
                float seen = Inside(lid, pixel) * step(0.02, _Open);

                // The eyeball is round: it gets darker near the lids, and the most under the upper one
                float shade = saturate(1 + lid / 0.16) * (e.y > 0 ? 0.85 : 0.5) + saturate(abs(p.x) / LID_WIDTH - 0.55);
                float2 q = p - _Look.xy * float2(0.27, 0.13) * (1 - _Dilate);
                DrawIris(result, q, color, seen, pixel);
                Paint(result, 0, seen * saturate(shade) * 0.8);

                // The upper lid is a thicker line, with a fold over it
                float middle = saturate(1 - p.x * p.x / (LID_WIDTH * LID_WIDTH));
                Paint(result, color, Stroke(lid, THIN * (e.y > 0 ? 1 + 0.7 * middle * _Open : 0.85), pixel));
                Paint(result, color, Inside(length(float2(abs(e.x) - LID_WIDTH, e.y)) - THIN * 0.45, pixel));
                float fold = Almond(e - float2(0, 0.03), LID_WIDTH * 0.93, height + 0.1 * _Open);
                Paint(result, color * 0.6, Stroke(fold, THIN * 0.5, pixel) * step(0, e.y - 0.05) * smoothstep(0.1, 0.5, middle) * _Open);
                return result;
            }

            float4 frag(v2f i) : SV_Target
            {
                float pixel = max(fwidth(i.place.x), 0.0001);
                return _Birth < 1 ? DrawBirth(i.place, pixel) : DrawEye(i.place, pixel);
            }
            ENDCG
        }
    }
}
