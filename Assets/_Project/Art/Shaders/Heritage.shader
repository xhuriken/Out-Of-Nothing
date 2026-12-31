// The end of a world, in one picture: see HeritageTimeline.cs for its moments. It works on two pictures of the game, the old world and the
// First Ball alone, and the new world shows through it at the end. The lengths are for a zone 20 high, from the middle of the hole.
Shader "OutOfNothing/Heritage"
{
    Properties
    {
        [HideInInspector] _World ("Old world", 2D) = "black" {}
        [HideInInspector] _BallLook ("First Ball, on black", 2D) = "black" {}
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
            #pragma target 3.5
            #include "UnityCG.cginc"

            #define TAU 6.2831853

            struct v2f
            {
                float4 pos : SV_POSITION;
                float2 place : TEXCOORD0; // From the middle of the screen, in halves of its height
            };

            sampler2D _World;
            sampler2D _BallLook;
            float2 _Half;
            float4 _WorldHalf; // Half of the size of the old world in its picture
            float4 _BallSizes; // Of the First Ball, for a size of 1. x: half of its picture, y: its ring
            float4 _Center;    // xy: middle of the screen
            float4 _View;      // x: half of the height of the screen, y: clock, z: light of the old world, w: dark behind the title
            float4 _Sheet;     // x: how tight the hole holds the sheet, 1 at rest, y: how much of it went in, z: time since the implosion
            float4 _Hole;      // x: radius, y: 0 while the real one shows, z: flash
            float4 _Fall;      // x: how far the disc fell, y: its strength
            float4 _Blow;      // xy: place of the last blow, z: age, w: force
            float4 _Inside;    // x: balls inside, y: how far we fell, z: how much they gather
            float4 _Ball;      // The First Ball. xy: place, z: size, w: beat
            float4 _Shield;    // x: radius of the light that keeps it, y: strength, z: white heat, w: light around it
            float _Reveal;

            #define BREATH_REACH 9.0 // Same as in HeritageTimeline.cs

            v2f vert (float4 vertex : POSITION, float2 uv : TEXCOORD0)
            {
                v2f o;
                o.pos = UnityObjectToClipPos(vertex);
                o.place = (uv * 2 - 1) * _Half;
                return o;
            }

            float Random (float2 p)
            {
                float3 q = frac(p.xyx * float3(0.1031, 0.1030, 0.0973));
                q += dot(q, q.yzx + 33.33);
                return frac((q.x + q.y) * q.z);
            }

            float Noise (float2 p)
            {
                float2 cell = floor(p);
                float2 t = frac(p);
                t = t * t * (3 - 2 * t);
                return lerp(
                    lerp(Random(cell), Random(cell + float2(1, 0)), t.x),
                    lerp(Random(cell + float2(0, 1)), Random(cell + float2(1, 1)), t.x), t.y);
            }

            // The colors of the balls of the game
            float3 BallColor (float seed)
            {
                seed *= 5;
                if (seed < 1) return float3(0.05, 0.28, 1);
                if (seed < 2) return float3(0.04, 0.75, 0.16);
                if (seed < 3) return float3(1, 0.78, 0.05);
                if (seed < 4) return float3(1, 0.3, 0.03);
                return float3(0.45, 0.12, 1);
            }

            float2 Turn (float2 p, float angle)
            {
                float s, c;
                sincos(angle, s, c);
                return float2(c * p.x - s * p.y, s * p.x + c * p.y);
            }

            // Where the sheet of this place comes from: all of it slides to the center, and turns more when it is close
            float2 Pull (float2 p, float flow, float twist)
            {
                float radius = max(length(p), 0.001);
                float before = sqrt(radius * radius + flow);
                return Turn(p / radius, twist * log(before / radius) * smoothstep(0, 4, flow)) * before;
            }

            // When the hole breathes in, all that is close comes to it, itself too
            float2 Breathe (float2 p)
            {
                float radius = max(length(p), 0.001);
                float before = BREATH_REACH * pow(radius / BREATH_REACH, _Sheet.x);
                return p / radius * lerp(before, radius, smoothstep(BREATH_REACH * 0.35, BREATH_REACH, radius));
            }

            float3 OldWorld (float2 p)
            {
                float2 side = abs(p) / _WorldHalf.xy;
                float edge = smoothstep(1, 0.9, max(side.x, side.y));
                return tex2D(_World, p / _WorldHalf.xy * 0.5 + 0.5).rgb * edge;
            }

            // A ripple in what is behind it. x: distance from its front, for its width
            float Ripple (float x)
            {
                return x * exp(-x * x);
            }

            // The edge of the hole is a thin violet line, white where it is strong. Its colors are not at the same distance, like through a lens
            float3 Ring (float distance, float strength, float pixel)
            {
                float3 from = abs(distance - float3(0.05, 0.02, -0.02) * strength);
                float3 edge = smoothstep(0.05 + 0.03 * strength + pixel, 0.02, from);
                float3 glow = exp(-from * lerp(7, 2.4, strength)) * lerp(0.35, 0.6, strength) + exp(-from * lerp(3, 0.9, strength)) * 0.16;
                return lerp(float3(0.36, 0.29, 0.92), float3(0.86, 0.84, 1), saturate(strength)) * (edge * (1 + 0.6 * strength) + glow);
            }

            // All that was eaten turns around the hole, always closer
            float3 Disc (float2 p, float radius, float pixel)
            {
                float angle = atan2(p.y, p.x);
                float3 color = 0;
                for (int k = 0; k < 2; k++)
                {
                    float density = k == 0 ? 3.2 : 7;
                    float fall = _Fall.x * density * 0.8 + k * 50;
                    float rows = (radius - _Hole.x) * density + fall;
                    float id = floor(rows + 0.5);
                    float ring = max((id - fall) / density + _Hole.x, 0.4);
                    float around = angle - _View.y * 7 / (1 + 0.55 * ring) + id * 2.4;
                    float light = 1 - smoothstep(0, 1, abs(rows - id) / max(density * pixel * 1.1, 0.14 - 0.05 * k));
                    float size = 0.25 + 0.65 * Random(float2(id, 8));
                    float part = frac(around / TAU + Random(float2(id, 2)));
                    float arc = smoothstep(0, 0.02, part) * smoothstep(size, size * 0.05, part);
                    float3 tint = lerp(BallColor(Random(float2(id, 3))), float3(0.8, 0.8, 1), 0.18 + 0.6 * smoothstep(0.05, 0, part));
                    color += tint * (light * arc * (k == 0 ? 1 : 0.45));
                }
                color += float3(0.3, 0.26, 0.62) * (0.12 * exp(-max(radius - _Hole.x, 0) * 0.7));
                float band = smoothstep(_Hole.x + 0.05, _Hole.x + 0.35, radius) * exp(-(radius - _Hole.x) / (0.8 + 4.2 * _Fall.y));
                return color * (band * _Fall.y * 1.9);
            }

            // The balls inside of Nothing. They are all awake in there
            float3 Balls (float2 p, float pixel)
            {
                float3 color = 0;
                p = Turn(p, 0.25 * _Inside.y);
                for (int i = 0; i < 5; i++)
                {
                    float depth = i / 5.0 + _Inside.y;
                    float layer = floor(depth);
                    depth -= layer;
                    float size = exp(depth * 2.3) * 0.2;
                    float2 q = p * size + i * 17.3 + layer * 7.1;
                    float2 cell = floor(q);
                    float seed = Random(cell + 3.7);
                    float2 spot = (float2(Random(cell + 1.1), Random(cell + 9.2)) - 0.5) * 0.6;
                    spot += 0.05 * float2(sin(_View.y + seed * 30), cos(_View.y * 0.8 + seed * 50));
                    float distance = length(frac(q) - 0.5 - spot) / size;
                    float radius = lerp(0.34, 0.07, sqrt(depth));
                    float light = smoothstep(0.035 + pixel, 0.02, abs(distance - radius)) + 0.25 * exp(-distance * 7);
                    color += BallColor(Random(cell + 5.5)) * (step(0.8, seed) * light * sin(depth * UNITY_PI) * lerp(0.9, 0.3, depth));
                }
                return color;
            }

            fixed4 frag (v2f i) : SV_Target
            {
                float2 screen = i.place * _View.x + _Center.xy;
                float pixel = 2 * _View.x / _ScreenParams.y;
                float clock = _View.y;
                float2 p = screen;

                // The blows of the title and the wave of the implosion run through the picture
                float2 fromBlow = p - _Blow.xy;
                float blow = length(fromBlow);
                p -= fromBlow / max(blow, 0.01) * (Ripple((blow - _Blow.z * 24) / 1.5) * _Blow.w * exp(-_Blow.z * 3.2) * smoothstep(0, 1.5, blow));
                float waveLight = 0;
                if (_Sheet.z > 0)
                {
                    float distance = length(p);
                    float x = (distance - _Sheet.z * 26) / 2.4;
                    float force = smoothstep(0, 0.12, _Sheet.z) * exp(-_Sheet.z * 1.6);
                    p -= p / max(distance, 0.01) * (Ripple(x) * 2.4 * force * smoothstep(0, 2.5, distance));
                    waveLight = exp(-x * x) * force;
                }

                float3 color = 0;
                float radius = length(p);

                // The old world, with its real hole. What leaves a trail becomes a thread
                if (_View.z > 0)
                {
                    color = OldWorld(Breathe(Pull(p, _Sheet.y, 1.1)));
                    float trail = smoothstep(0, 3, _Sheet.y);
                    [unroll]
                    for (int k = 1; k < 6; k++) color = max(color, OldWorld(Breathe(Pull(p, _Sheet.y * (1 - k * 0.045), 1.1))) * (trail * (1 - k * 0.16)));
                    color *= 1 + min(_Sheet.y, 200) * 0.004;
                    color *= _View.z * (1 + 1.6 * waveLight) * (1 - smoothstep(200, 2500, _Sheet.y));
                    color += float3(0.3, 0.27, 0.55) * (waveLight * 0.08);
                }

                // The hole that eats takes the place of the real one when it is the smallest
                if (_Hole.y > 0)
                {
                    float edge = radius - _Hole.x;
                    float2 outward = p / max(radius, 0.001);
                    float rise = clock * 0.25 + _Fall.x * 0.5;
                    float threads = Noise(outward * 5 + float2(0, radius * 0.5 + rise)) * Noise(outward * 13 + float2(radius * 0.4 + rise, 3));
                    float halo = smoothstep(_Hole.x * 2.2 + 1.2, _Hole.x, radius);
                    float3 hole = float3(0.36, 0.31, 0.62) * (halo * (0.03 + threads * 0.8) * 0.5 * min(1, _Hole.x) * (1 - _Fall.y * 0.5));
                    hole += Disc(p, radius, pixel);
                    color += hole * _Hole.y;

                    float inside = smoothstep(pixel, -pixel, edge);
                    color *= 1 - inside * _Hole.y;
                    if (_Inside.x > 0)
                    {
                        // They run into the First Ball
                        float2 gathered = Pull(screen - _Ball.xy, _Inside.z, 0.9);
                        color += Balls(gathered + _Ball.xy, pixel) * (_Inside.x * (1 - smoothstep(31, 37, length(gathered))) * inside);
                    }
                    color += Ring(edge, saturate(_Fall.y * 0.85) + _Hole.z * 0.5, pixel) * (_Hole.y * (1 + _Hole.z));
                }
                color *= 1 - 0.72 * _View.w * exp(-screen.y * screen.y / 3.2);

                // The new world comes out of the dark around the First Ball. Its hills burn at the front
                float2 place = (screen - _Ball.xy) / _Ball.z;
                float away = length(place);
                float alpha = 1;
                if (_Reveal > 0)
                {
                    float2 ground = place + 40;
                    float hills = Noise(ground * 0.55 + Noise(ground * 0.3) * 1.6) * 0.65 + Noise(ground * 1.7 + 4) * 0.35;
                    float ahead = _Reveal - 3 - away + (hills - 0.45) * 6;
                    float height = hills * 4 + 0.5;
                    float slope = max(fwidth(height), 0.002);
                    float lines = 1 - smoothstep(0.5, 1.9, abs(height - floor(height + 0.5)) / slope);
                    float front = smoothstep(-1.5, 1.5, ahead) * (1 - smoothstep(1.5, 10, ahead)) * smoothstep(0, 1.5, _Reveal);
                    color += float3(1, 0.09, 0.07) * (front * lines * 0.75);
                    alpha = 1 - smoothstep(0, 8, ahead);
                }

                // The light that keeps the First Ball: all that is in it gets dark, except it
                place = screen - _Ball.xy;
                away = length(place);
                float edge = away - max(_Shield.x, _BallSizes.y * _Ball.z);
                color *= 1 - 0.8 * _Shield.y * smoothstep(pixel, -0.5, edge);
                float3 red = lerp(float3(1, 0.035, 0.03), 1, _Shield.z);
                float beat = _Ball.w;
                color += red * (_Shield.y * (0.9 * smoothstep(0.03 + pixel, 0.01, abs(edge)) + (0.28 + 0.3 * beat) * exp(-abs(edge) * 5) + (0.1 + 0.12 * beat) * exp(-abs(edge) * 1.2)));

                // The First Ball itself, always the same picture of the real one
                float2 look = place / (_Ball.z * _BallSizes.x);
                float own = 1 - smoothstep(0.85, 1, max(abs(look.x), abs(look.y)));
                float ring = _BallSizes.y * _Ball.z;
                float shown = alpha;
                color *= 1 - shown * smoothstep(pixel, -pixel, away - ring);
                float3 ball = tex2D(_BallLook, look * 0.5 + 0.5).rgb * own;
                float light = max(ball.r, max(ball.g, ball.b));
                color += lerp(ball * (1 + 0.8 * beat + _Shield.w * 0.5), light * 1.6, _Shield.z) * shown;
                float near = abs(away - ring) / sqrt(max(_Ball.z, 0.4)); // Seen from close, its light does not fill the screen
                color += red * (_Shield.w * (0.22 * (1 + beat) * exp(-near * 4.5) + 0.07 * (1 + 1.6 * beat) * exp(-near * 1.3)));
                return fixed4(color, saturate(alpha));
            }
            ENDCG
        }
    }
}
