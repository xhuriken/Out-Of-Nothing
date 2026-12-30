// The defibrillator: a dead ball in the middle, and a round seismograph around it. Each of the three balls has its needle, which writes a line
// of its color that turns around the body: flat at first, a quake at each shock, then the beats of a heart. Everything is drawn here, on one quad.
Shader "OutOfNothing/Defibrillator"
{
    Properties
    {
        _Balls ("Red, blue and green ball in their sockets", Vector) = (1, 1, 1, 0)
        _Lines ("Red, blue and green line awake", Vector) = (1, 1, 1, 0)
        _Energy ("Energy", Range(0, 1)) = 1
        _IsFed ("Receives energy", Range(0, 1)) = 1
        _Life ("Life", Range(0, 1)) = 0
        _Since ("Seconds since each shock, then since the heart beats. -1 before", Vector) = (3.1, 2, 0.9, -1)
        _Shock ("Lightning", Range(0, 1)) = 0
        _Merge ("The lines fall in the body", Range(0, 1)) = 0
        _Ghost ("Only a gray shape", Range(0, 1)) = 0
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
            #include "SunInk.hlsl"

            // Same numbers as in DefibrillatorMachine.cs: half of the quad
            #define REACH 3.4

            // Center of the sockets
            #define PORT 2.0

            // Time that a line needs to go all around, in seconds
            #define TURN 3.4

            static const float3 COLORS[3] = { float3(1, 0.1, 0.1), float3(0.15, 0.45, 1), float3(0.12, 0.9, 0.3) };
            static const float3 PALE = float3(0.86, 0.86, 0.92);

            struct v2f
            {
                float4 pos : SV_POSITION;
                float2 place : TEXCOORD0;
            };

            float4 _Balls;
            float4 _Lines;
            float _Energy;
            float _IsFed;
            float _Life;
            float4 _Since;
            float _Shock;
            float _Merge;
            float _Ghost;

            v2f vert (appdata_base v)
            {
                v2f o;
                o.pos = UnityObjectToClipPos(v.vertex);
                o.place = (v.texcoord.xy * 2 - 1) * REACH;
                return o;
            }

            // Two shapes that melt together
            float Melt (float a, float b, float size)
            {
                float h = saturate(0.5 + 0.5 * (b - a) / size);
                return lerp(b, a, h) - size * h * (1 - h);
            }

            // One beat of a heart, from 0 to 1
            float GetBeat (float x)
            {
                float a = (x - 0.2) / 0.05;
                float b = (x - 0.325) / 0.026;
                float c = (x - 0.38) / 0.03;
                float d = (x - 0.44) / 0.028;
                float e = (x - 0.64) / 0.06;
                return 0.14 * exp(-a * a) - 0.22 * exp(-b * b) + exp(-c * c) - 0.5 * exp(-d * d) + 0.2 * exp(-e * e);
            }

            float GetBurst (float after)
            {
                return smoothstep(0, 0.12, after) * exp(-max(after, 0) * 3);
            }

            // What a needle wrote this long ago, from -1 to 1. The paper keeps it
            float GetTrace (float age, float seed)
            {
                float written = _Since.x - age;
                float3 after = _Since.xyz - age;
                float strength = GetBurst(after.x) + GetBurst(after.y) + GetBurst(after.z);
                float needles = sin(written * 52 + seed) * (0.45 + 0.9 * InkNoise(float2(written * 9, seed))) + 0.22 * sin(written * 83 + seed * 2);
                float heart = GetBeat(frac((_Since.w - age) * 1.3)) * step(0, _Since.w - age);
                return min(strength, 1.1) * needles * 0.85 + heart * 1.25;
            }

            fixed4 frag (v2f i) : SV_Target
            {
                float2 p = i.place;
                float time = _Time.y;
                float pixel = max(fwidth(p.x) * 1.3, 0.0001);
                float r = length(p);
                float angle = atan2(p.y, p.x);
                float pulse = _Life * exp(-5 * frac(_Since.w * 1.3 + 0.62));

                // A soft body with three sockets, that swells with the heart
                float shape = r - 1.92 - 0.07 * pulse - 0.05 * _Shock;
                float2 sockets[3];
                float ports = 9;
                [unroll]
                for (int n = 0; n < 3; n++)
                {
                    float turn = PI * 0.5 + n * PI * 2 / 3;
                    sockets[n] = p - float2(cos(turn), sin(turn)) * PORT;
                    float port = length(sockets[n]);
                    ports = min(ports, port);
                    shape = Melt(shape, port - 0.78, 0.55);
                }
                float alpha = Inside(shape, pixel);
                float3 color = 0.004;

                // The three lines, from the last word of the needle to the oldest
                float room = 1 - _Merge * _Merge;
                [unroll]
                for (int k = 0; k < 3; k++)
                {
                    float lit = k == 0 ? _Lines.x : k == 1 ? _Lines.y : _Lines.z;
                    float needleTurn = PI * 0.5 + k * PI * 2 / 3;
                    float place = frac((angle - needleTurn) / (2 * PI) + 2);
                    float rest = lerp(0.3, 0.78 + 0.225 * k, room);
                    float size = 0.2 * room * (0.45 + 0.55 * lit);
                    float away = r - rest - size * GetTrace(place * TURN, k * 5);
                    float slope = length(float2(ddx(away), ddy(away))) / max(fwidth(p.x), 0.0001);
                    float d = abs(away) / max(slope, 1);
                    float fresh = pow(1 - place, 1.4);
                    float3 tint = COLORS[k];
                    color += tint * (0.12 * lit * (0.3 + fresh) * exp(-d * 13));
                    color = lerp(color, lerp(tint * 0.38, lerp(tint * 0.5, lerp(tint, 1, 0.25), fresh), lit), Inside(d - 0.013 - 0.012 * lit, pixel));

                    // The needle: from its socket to the line
                    float2 way = float2(cos(needleTurn), sin(needleTurn));
                    float along = dot(p, way);
                    float across = abs(p.y * way.x - p.x * way.y);
                    float tip = rest + size * GetTrace(0, k * 5);
                    float needle = max(across - 0.055 * saturate((along - tip) * 4), max(tip - along, along - 1.5));
                    color = lerp(color, 0, Inside(needle - 0.05, pixel));
                    color = lerp(color, lerp(PALE * 0.55, PALE, lit), Inside(needle, pixel));
                    color = lerp(color, lerp(tint, 1, 0.5 * lit), Inside(length(p - way * tip) - 0.06, pixel));
                }

                // The sockets wait for their color
                [unroll]
                for (int m = 0; m < 3; m++)
                {
                    float port = length(sockets[m]);
                    float full = m == 0 ? _Balls.x : m == 1 ? _Balls.y : _Balls.z;
                    float used = m == 0 ? _Lines.x : m == 1 ? _Lines.y : _Lines.z;
                    float3 tint = COLORS[m];
                    color *= 1 - Inside(port - 0.55, pixel);
                    float dash = step(0.4, frac(atan2(sockets[m].y, sockets[m].x) / (2 * PI) * 10 + time * 0.25));
                    color = lerp(color, tint * lerp(0.75, 1, full), Stroke(port - 0.5, 0.065, pixel) * max(dash, max(full, used)));
                }

                // Lightning, from the sockets to the body
                float tick = floor(time * 24);
                for (int j = 0; j < 3; j++)
                {
                    float turn = PI * 0.5 + j * PI * 2 / 3;
                    float2 way = float2(cos(turn), sin(turn));
                    float along = dot(p, way);
                    float bolt = p.y * way.x - p.x * way.y - 0.9 * (InkNoise(float2(along * 4 + j * 9, tick * 3.7)) - 0.5) * smoothstep(0.2, 0.7, along) * smoothstep(1.6, 1.1, along);
                    color = lerp(color, float3(0.85, 0.95, 1), Stroke(bolt, 0.13 * _Shock, pixel) * step(0.35, along) * step(along, 1.5) * step(0.12, _Shock));
                }

                // Energy along the edge, then the thick outline
                float dashes = step(frac(angle / (2 * PI) * 36), max(_Energy, 0.12) * 0.65);
                color = lerp(color, lerp(0.5, float3(1, 0.9, 0), _IsFed), Stroke(shape + 0.25, 0.06, pixel) * dashes * step(0.98, ports));
                color = lerp(color, 0.012, Stroke(shape + 0.07, 0.15, pixel));
                color = lerp(color, PALE * lerp(0.42, 1, max(_Shock, pulse)), Stroke(shape + 0.13, 0.035, pixel));
                color = saturate(color);
                float gray = 0.62 * saturate(1.4 * max(color.r, max(color.g, color.b)));
                color = lerp(color, gray, _Ghost);
                alpha *= lerp(1, saturate(gray * 1.6), _Ghost);
                return fixed4(GammaToLinearSpace(color), alpha);
            }
            ENDCG
        }
    }
}
