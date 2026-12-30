// The defibrillator: a hexagon with one entry for each color, tubes that bring the souls to the heart, a heart monitor
// bent around it, and lightning. Everything is drawn here, on one quad. See DefibrillatorMachine.cs. Colors are in gamma space until the end.
Shader "OutOfNothing/Defibrillator"
{
    Properties
    {
        _FilledA ("Balls in the entries 1 to 4", Vector) = (1, 1, 1, 1)
        _FilledB ("Balls in the entries 5 and 6", Vector) = (1, 1, 0, 0)
        _Energy ("Energy", Range(0, 1)) = 1
        _IsFed ("Receives energy", Range(0, 1)) = 1
        _Life ("Life", Range(0, 1)) = 0.6
        _Beat ("Height of the heartbeat", Range(0, 1)) = 0.8
        _Shock ("Lightning", Range(0, 1)) = 0
        _Fusion ("Fusion of the souls", Range(0, 1)) = 0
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

            #define PI 3.14159265

            // Same numbers as in DefibrillatorMachine.cs: half of the quad, middle of a side, place of the entries
            #define REACH 3.3
            #define SIDE 2.6
            #define PORT 2.02

            static const float3 SOULS[6] =
            {
                float3(1, 0.08, 0.08), float3(0.15, 0.42, 1), float3(0.12, 0.9, 0.3),
                float3(0.72, 0.36, 0.04), float3(1, 0.55, 0.05), float3(0.65, 0.22, 1)
            };
            static const float3 BRIGHT = float3(1, 0.16, 0.27);
            static const float3 DARK = float3(0.42, 0.04, 0.1);

            struct v2f
            {
                float4 pos : SV_POSITION;
                float2 place : TEXCOORD0;
            };

            float4 _FilledA;
            float4 _FilledB;
            float _Energy;
            float _IsFed;
            float _Life;
            float _Beat;
            float _Shock;
            float _Fusion;
            float _Ghost;

            v2f vert (appdata_base v)
            {
                v2f o;
                o.pos = UnityObjectToClipPos(v.vertex);
                o.place = (v.texcoord.xy * 2 - 1) * REACH;
                return o;
            }

            float Random (float2 p)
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
                float bottom = lerp(Random(cell), Random(cell + float2(1, 0)), f.x);
                float top = lerp(Random(cell + float2(0, 1)), Random(cell + 1), f.x);
                return lerp(bottom, top, f.y);
            }

            float Inside (float distance, float pixel)
            {
                return saturate(0.5 - distance / pixel);
            }

            float Stroke (float distance, float width, float pixel)
            {
                return saturate(0.5 - (abs(distance) - width * 0.5) / pixel);
            }

            float Peak (float x, float center, float width)
            {
                float d = (x - center) / width;
                return exp(-d * d);
            }

            // One bolt from the heart to an entry. It jumps to another way many times each second
            float Bolt (float along, float across, float seed, float tick)
            {
                float way = 0.68 * (Noise(float2(along * 3.1 + tick * 7.3 + seed, tick + seed)) - 0.5);
                way += 0.34 * (Noise(float2(along * 9 + tick * 3 + seed * 1.7, tick * 2 + seed)) - 0.5);
                way *= smoothstep(0, 0.4, along) * smoothstep(PORT, PORT - 0.3, along);
                float d = abs(across - way);
                return (1.1 * exp(-d * 22) + 0.22 * exp(-d * 6)) * step(0.1, along) * step(along, PORT);
            }

            fixed4 frag (v2f i) : SV_Target
            {
                float2 p = i.place;
                float time = _Time.y;
                float pixel = max(fwidth(p.x) * 1.3, 0.0001);
                float r = length(p);
                float angle = atan2(p.y, p.x);

                // Each sixth of the machine belongs to one color. The place is along its entry, then across
                float sector = floor(angle / (PI / 3));
                int soul = (int)fmod(sector + 6, 6);
                float turn = (sector + 0.5) * PI / 3;
                float along = p.x * cos(turn) + p.y * sin(turn);
                float across = p.y * cos(turn) - p.x * sin(turn);
                float3 light = SOULS[soul];
                float filled = soul < 4 ? _FilledA[soul] : _FilledB[soul - 4];

                float border = along - SIDE;
                float alpha = Inside(border, pixel);
                clip(alpha - 0.002);
                float3 color = 0;

                // Veins in the flesh of the machine
                float flesh = Noise(float2(p.x * 2.2 + time * 0.15 + 2 * Noise(float2(p.x * 1.5, p.y * 1.5 + time * 0.1)), p.y * 2.2 + 7));
                color += DARK * (smoothstep(0.8, 1, 1 - abs(2 * flesh - 1)) * (0.35 + 0.9 * _Life) * (0.6 + 0.4 * sin(time * 3 - r * 3)) * saturate(-border * 3));

                // Tubes from the entries to the heart, with the souls that flow in them
                float bend = across - 0.05 * sin(along * 7 - time * 3 + sector * 2);
                float isTube = step(0.8, along) * step(along, PORT);
                color *= 1 - Stroke(bend, 0.34, pixel) * isTube;
                color += light * (0.3 * isTube * (Stroke(bend - 0.15, 0.045, pixel) + Stroke(bend + 0.15, 0.045, pixel)));
                float flow = frac(along * 1.4 + time * 1.2 + 2 * _Fusion + soul * 0.37);
                float drop = smoothstep(0.32, 0, length(float2((flow - 0.5) * 0.7, bend * 2.1)));
                color += light * (1.5 * drop * isTube * filled * (0.25 + 0.75 * max(_Life, _Fusion)));

                // Entries
                float2 fromPort = float2(along - PORT, across);
                float port = length(fromPort);
                color *= 1 - Inside(port - 0.5, pixel);
                color += light * (Stroke(port - 0.46, 0.08, pixel) * (0.35 + 0.65 * filled));
                color += light * (smoothstep(0.8, 0.46, port) * step(0.5, port) * filled * 0.25 * (1 + 0.4 * sin(time * 4 + sector)));
                float dashes = step(0.5, frac((atan2(fromPort.y, fromPort.x) + time * 0.8) / (2 * PI) * 10));
                color += light * (Stroke(port - 0.6, 0.05, pixel) * dashes * (0.25 + 0.5 * filled));

                // An empty entry calls its color
                for (int k = 0; k < 2; k++)
                {
                    float arrow = along - 2.3 - 0.13 * k - 0.8 * abs(across);
                    color += light * (Stroke(arrow, 0.05, pixel) * step(abs(across), 0.24) * step(PORT + 0.2, along) * (1 - filled) * (0.65 + 0.35 * sin(time * 5 + k * 1.5)));
                }

                // Heart monitor: a line bent around the heart. Flat when the body is dead
                float beatPlace = frac(angle / (2 * PI) * 3);
                float beat = 0.09 * Peak(beatPlace, 0.3, 0.04) - 0.1 * Peak(beatPlace, 0.42, 0.018) + 0.42 * Peak(beatPlace, 0.47, 0.02)
                    - 0.2 * Peak(beatPlace, 0.53, 0.02) + 0.1 * Peak(beatPlace, 0.7, 0.05);
                float monitor = r - 1.16;
                float curve = monitor - _Beat * beat;
                float slope = length(float2(ddx(curve), ddy(curve))) / max(fwidth(p.x), 0.0001);
                float curveDistance = abs(curve) / max(slope, 1);
                float tail = pow(frac(angle / (2 * PI) - frac(time * 0.32)), 2.2);
                color *= 1 - 0.75 * Inside(abs(monitor) - 0.2, pixel);
                color += BRIGHT * (Inside(curveDistance - 0.022, pixel) * (0.25 + 0.95 * tail) + 0.45 * exp(-curveDistance * 16) * tail);

                // The heart, where the souls turn into one
                float heart = r / (1 + 0.05 * _Beat * exp(-6 * frac(time * 1.1)));
                color *= 1 - Inside(heart - 0.84, pixel);
                float swirl = angle + 3.2 * log(heart + 0.12) - time * 1.5 - 9 * _Fusion;
                float band = frac(swirl / (2 * PI)) * 6;
                int first = (int)fmod(floor(band), 6);
                int second = (int)fmod(floor(band) + 1, 6);
                float3 plasma = lerp(SOULS[first], SOULS[second], smoothstep(0.25, 0.75, frac(band)));
                float strength = (0.12 * _Life + 1.05 * _Fusion) * (1 - 0.55 * smoothstep(0.5, 0.1, heart) * (1 - _Fusion));
                color += plasma * ((0.55 + 0.45 * Noise(float2(heart * 5 - time * 2, frac(swirl / (2 * PI)) * 15))) * saturate((0.8 - heart) * 6) * strength);
                float ring = Stroke(heart - 0.84, 0.1, pixel);
                color = lerp(color, lerp(DARK, BRIGHT, _Life), ring);

                // Energy: dashes along the border. The gaps close as it goes up
                float dash = step(frac((across / (SIDE * 1.1547) + 0.5) * 9), max(_Energy, 0.12) * 0.98 + 0.02);
                color += lerp(float3(0.5, 0.5, 0.5), float3(1, 0.9, 0), _IsFed) * (0.9 * Stroke(border + 0.27, 0.07, pixel) * dash * step(abs(across), 1.36) * step(0.62, port));

                color = lerp(color, DARK * (1 + 0.5 * _Life), Stroke(border + 0.075, 0.15, pixel));
                color += BRIGHT * (Stroke(border + 0.17, 0.025, pixel) * (0.4 + 0.6 * _Life));

                // Exit
                color *= 1 - saturate((p.x - 2.2) * 8) * step(abs(p.y), 0.42) * saturate(-border * 20);
                float exitArrow = p.x - 2.62 + abs(p.y) * 0.75;
                color += BRIGHT * ((Stroke(exitArrow, 0.07, pixel) + Stroke(exitArrow + 0.17, 0.07, pixel)) * step(abs(p.y), 0.22) * (0.5 + 0.5 * _Life));

                if (_Shock > 0.001)
                {
                    float tick = floor(frac(time * 0.05) * 480);
                    float bolts = 0;
                    for (int j = 0; j < 6; j++)
                    {
                        float boltTurn = (j + 0.5) * PI / 3;
                        float2 forward = float2(cos(boltTurn), sin(boltTurn));
                        float boltAlong = dot(p, forward);
                        float boltAcross = dot(p, float2(-forward.y, forward.x));
                        bolts += Bolt(boltAlong, boltAcross, j * 9, tick) + 0.6 * Bolt(boltAlong, boltAcross, j * 9 + 31, tick);
                    }
                    color += float3(0.75, 0.88, 1) * (bolts * _Shock) + float3(0.6, 0.75, 1) * (0.9 * _Shock * exp(-r * 1.6));
                }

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
