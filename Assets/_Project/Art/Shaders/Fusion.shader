// The fusion machine: the same hexagon as the defibrillator, in gold. Six streams of color wrap around the heart, in three jaws that turn,
// until the yellow ball becomes a small Sun. Everything is drawn here, on one quad. See FusionMachine.cs.
Shader "OutOfNothing/Fusion"
{
    Properties
    {
        _GaugesA ("Gauges of the entries 1 to 4", Vector) = (1, 1, 1, 1)
        _GaugesB ("Gauges of the entries 5 and 6", Vector) = (1, 1, 0, 0)
        _Energy ("Energy", Range(0, 1)) = 1
        _IsFed ("Receives energy", Range(0, 1)) = 1
        _Fusion ("Fusion", Range(0, 1)) = 0.4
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

            // Same numbers as in FusionMachine.cs: half of the quad, middle of a side, place of the entries
            #define REACH 3.3
            #define SIDE 2.6
            #define PORT 2.02

            static const float3 COLORS[6] =
            {
                float3(1, 0.08, 0.08), float3(0.1, 0.47, 1), float3(0.12, 0.9, 0.3),
                float3(0.56, 0.27, 0.06), float3(1, 0.5, 0.04), float3(0.65, 0.22, 1)
            };
            static const float3 GOLD = float3(1, 0.7, 0.1);
            static const float3 DARK = float3(0.44, 0.25, 0.02);

            struct v2f
            {
                float4 pos : SV_POSITION;
                float2 place : TEXCOORD0;
            };

            float4 _GaugesA;
            float4 _GaugesB;
            float _Energy;
            float _IsFed;
            float _Fusion;
            float _Ghost;

            v2f vert (appdata_base v)
            {
                v2f o;
                o.pos = UnityObjectToClipPos(v.vertex);
                o.place = (v.texcoord.xy * 2 - 1) * REACH;
                return o;
            }

            float GetGauge (int entry)
            {
                return entry < 4 ? _GaugesA[entry] : _GaugesB[entry - 4];
            }

            // How far the streams have turned at a distance from the heart
            float GetTwist (float r)
            {
                return 1.75 * pow(smoothstep(1.72, 0.82, r), 1.1);
            }

            // One bolt from the heart to an entry. It jumps to another way many times each second
            float GetBolt (float along, float across, float seed, float tick)
            {
                float way = 0.68 * (InkNoise(float2(along * 3.1 + tick * 7.3 + seed, tick + seed)) - 0.5);
                way += 0.34 * (InkNoise(float2(along * 9 + tick * 3 + seed * 1.7, tick * 2 + seed)) - 0.5);
                way *= smoothstep(0.5, 0.9, along) * smoothstep(PORT, 1.7, along);
                float d = abs(across - way);
                return (1.1 * exp(-d * 26) + 0.2 * exp(-d * 7)) * step(0.72, along) * step(along, PORT);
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
                int entry = (int)fmod(sector + 6, 6);
                float turn = (sector + 0.5) * PI / 3;
                float along = p.x * cos(turn) + p.y * sin(turn);
                float across = p.y * cos(turn) - p.x * sin(turn);
                float3 light = COLORS[entry];
                float gauge = GetGauge(entry);
                float isOn = smoothstep(0, 0.12, gauge);

                float border = along - SIDE;
                float alpha = Inside(border, pixel);
                clip(alpha - 0.002);

                // Golden veins in the body of the machine
                float flesh = InkNoise(float2(p.x * 2.2 + time * 0.15 + 2 * InkNoise(float2(p.x * 1.5, p.y * 1.5 + time * 0.1)), p.y * 2.2 + 7));
                float3 color = DARK * (smoothstep(0.84, 1, 1 - abs(2 * flesh - 1)) * (0.4 + 0.8 * _Fusion) * saturate(-border * 3));

                // Six streams wrap around the heart. Their width is measured across their way, not along the circle
                float twist = GetTwist(r);
                float slope = r * (GetTwist(r + 0.01) - twist) * 100;
                float streamAngle = angle - twist;
                float stream = floor(streamAngle / (PI / 3));
                int streamEntry = (int)fmod(stream + 12, 6);
                float3 streamLight = COLORS[streamEntry];
                float streamOn = smoothstep(0, 0.12, GetGauge(streamEntry));
                float side = (streamAngle - (stream + 0.5) * PI / 3) * r / sqrt(1 + slope * slope);
                float halfWidth = lerp(0.15, 0.125, smoothstep(1.7, 0.85, r)) * (0.6 + 0.4 * streamOn);
                float isStream = step(0.8, r) * step(r, 1.98);
                color *= 1 - Inside(abs(side) - halfWidth - 0.045, pixel) * isStream;
                float flow = log(max(r, 0.1)) * 3.6 + time * (0.9 + 1.7 * _Fusion) + streamEntry * 0.37;
                float wave = InkNoise(float2(flow * 2.2, side * 11 + streamEntry * 5));
                float paint = Inside(abs(side) - halfWidth + 0.02, pixel) * isStream * streamOn;
                color += streamLight * (paint * (0.22 + 0.62 * Hard(wave, lerp(0.55, 0.34, _Fusion))));
                color += lerp(streamLight, 1, 0.55) * (paint * Hard(wave, 0.8));
                color += streamLight * (Stroke(abs(side) - halfWidth, 0.035, pixel) * isStream * (0.35 + 0.65 * streamOn));

                // Entries: the ring is the gauge
                float2 fromPort = float2(along - PORT, across);
                float port = length(fromPort);
                float portAngle = atan2(fromPort.y, fromPort.x);
                float ring = Stroke(port - 0.45, 0.095, pixel);
                color *= 1 - Inside(port - 0.56, pixel);
                color += light * (ring * (0.22 + 0.78 * step(frac(portAngle / (2 * PI) + 0.5), gauge)));
                float dashes = step(0.5, frac((portAngle + time * 0.8) / (2 * PI) * 10));
                color += light * (Stroke(port - 0.6, 0.05, pixel) * dashes * (0.25 + 0.55 * isOn));
                color += light * (smoothstep(0.85, 0.6, port) * step(0.62, port) * isOn * 0.16 * (1 + 0.4 * sin(time * 4 + sector)));

                // An empty entry calls its color
                for (int k = 0; k < 2; k++)
                {
                    float arrow = along - PORT + 0.1 - 0.17 * k - 0.7 * abs(across);
                    color += light * (Stroke(arrow, 0.055, pixel) * step(abs(across), 0.17) * (1 - isOn) * (0.6 + 0.4 * sin(time * 5 + k * 1.5)));
                }

                // Three jaws turn around the heart, faster and faster
                float heart = r / (1 + 0.02 * sin(time * (3 + 8 * _Fusion)));
                color *= 1 - Inside(heart - 0.9, pixel);
                float jawPlace = frac((angle - time * (0.5 + 2.2 * _Fusion)) / (2 * PI) * 3);
                float jaw = max(abs(r - 0.985) - 0.05, (abs(jawPlace - 0.5) - 0.3) * 2.05);
                color *= 1 - Inside(jaw - 0.035, pixel);
                color = lerp(color, lerp(DARK * 1.6, GOLD, 0.35 + 0.65 * _Fusion), Inside(jaw, pixel));

                // The small Sun. Before it, the yellow ball itself is there
                float radius = lerp(0.34, 0.76, smoothstep(0.12, 1, _Fusion));
                float d = r / radius;
                float2 lace = Lace(p * 2.6, radius * 2.6, time * 0.05, 0.4);
                float edgeInk = 0.12 * (Ink(p * 2.2, 5, time * 0.06) - 0.45);
                float3 sun = lerp(float3(0.85, 0.24, 0), float3(1, 0.62, 0.07), Hard(edgeInk - d, -0.93));
                sun = lerp(sun, float3(1, 0.93, 0.7), Hard(edgeInk - d, -0.6));
                sun = lerp(sun, 0.01, lace.y);
                sun = lerp(sun, float3(0.95, 0.34, 0.02), lace.x);
                sun = lerp(sun, float3(1, 0.8, 0.3), Stroke(r - radius + 0.03, 0.06, pixel));
                color = lerp(color, sun, Inside(r - radius, pixel) * smoothstep(0.1, 0.22, _Fusion));

                // Progress around the heart
                float progress = frac(0.25 - angle / (2 * PI));
                float progressRing = Stroke(heart - 0.84, 0.075, pixel);
                color += DARK * (0.8 * progressRing);
                color = lerp(color, lerp(GOLD, float3(1, 0.95, 0.7), 0.4 * _Fusion), progressRing * step(progress, _Fusion));

                // Energy: dashes along the border. The gaps close as it goes up
                float dash = step(frac((across / (SIDE * 1.1547) + 0.5) * 9), max(_Energy, 0.12) * 0.98 + 0.02);
                color += lerp(float3(0.5, 0.5, 0.5), float3(1, 0.9, 0), _IsFed) * (0.85 * Stroke(border + 0.27, 0.065, pixel) * dash * step(abs(across), 1.36) * step(0.68, port));
                color += GOLD * (0.7 * Stroke(length(float2(along - 2.22, abs(across) - 1.27)) - 0.09, 0.04, pixel));
                color = lerp(color, DARK * (1.15 + 0.55 * _Fusion), Stroke(border + 0.075, 0.15, pixel));
                color += GOLD * (Stroke(border + 0.17, 0.025, pixel) * (0.45 + 0.55 * _Fusion));

                // Lightning near the end
                float shock = smoothstep(0.62, 0.95, _Fusion) * smoothstep(0.8, 1, sin(time * 2.6));
                if (shock > 0.001)
                {
                    float tick = floor(frac(time * 0.05) * 480);
                    float bolts = 0;
                    for (int j = 0; j < 6; j++)
                    {
                        float boltTurn = (j + 0.5) * PI / 3;
                        float2 forward = float2(cos(boltTurn), sin(boltTurn));
                        bolts += GetBolt(dot(p, forward), dot(p, float2(-forward.y, forward.x)), j * 9, tick);
                    }
                    color += float3(1, 0.95, 0.78) * (bolts * shock);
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
