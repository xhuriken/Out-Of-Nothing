// The fusion machine: the same hexagon as the defibrillator, in gold. Six streams of color wrap around the heart, in three jaws that turn,
// until the yellow ball becomes a small Sun. Then the six quarters bloom around the heart, and the body jumps to the dock on the right,
// three jaws like the ones of the heart. Everything is drawn here, on one quad. See FusionMachine.cs.
Shader "OutOfNothing/Fusion"
{
    Properties
    {
        _GaugesA ("Gauges of the entries 1 to 4", Vector) = (1, 1, 1, 1)
        _GaugesB ("Gauges of the entries 5 and 6", Vector) = (1, 1, 0, 0)
        _Energy ("Energy", Range(0, 1)) = 1
        _IsFed ("Receives energy", Range(0, 1)) = 1
        _Fusion ("Fusion", Range(0, 1)) = 0.4
        _PetalsA ("How far the quarters 1 to 4 are from the heart", Vector) = (0, 0, 0, 0)
        _PetalsB ("How far the quarters 5 and 6 are from the heart", Vector) = (0, 0, 0, 0)
        _Drain ("The streams are gone in the heart", Range(0, 1)) = 0
        _Glow ("Light of the heart", Range(0, 1)) = 0
        _Press ("The heart holds the body like a spring", Range(0, 1)) = 0
        _Dock ("Dock. x: closed on a body, y: moved by the shock, z: time since the jump or -1", Vector) = (0, 0, -1, 0)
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
            #define REACH 6.5
            #define SIDE 2.6
            #define PORT 2.02

            // Center of the dock, and time of the jump
            #define DOCK 5.0
            #define JUMP 0.36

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
            float4 _PetalsA;
            float4 _PetalsB;
            float _Drain;
            float _Glow;
            float _Press;
            float4 _Dock;
            float _Ghost;

            v2f vert (appdata_base v)
            {
                v2f o;
                o.pos = UnityObjectToClipPos(v.vertex);
                o.place = (v.texcoord.xy * 2 - 1) * REACH;
                return o;
            }

            // A vector cannot be read at a changing place in every loop on Direct3D 11, so each part is weighted by 0 or 1
            float GetGauge (int entry)
            {
                return dot(_GaugesA, float4(entry == int4(0, 1, 2, 3))) + dot(_GaugesB, float4(entry == int4(4, 5, 6, 7)));
            }

            float GetPetal (int entry)
            {
                return dot(_PetalsA, float4(entry == int4(0, 1, 2, 3))) + dot(_PetalsB, float4(entry == int4(4, 5, 6, 7)));
            }

            // Three golden jaws, the same around the heart and around the dock. Distance to them
            float GetJaws (float r, float angle, float radius, float turned, float thick)
            {
                float place = frac((angle - turned) / (2 * PI) * 3);
                return max(abs(r - radius) - thick, (abs(place - 0.5) - 0.3) * 2.05 * radius);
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
                float2 place = i.place;
                float time = _Time.y;
                float pixel = max(fwidth(place.x) * 1.3, 0.0001);
                float far = length(place);

                // Finds the quarter that is here. Each one leaves the heart along its entry, and the two on the right let the body pass between them
                int entry = 0;
                float along = 0;
                float across = 0;
                float shift = 0;
                float seam = -1;
                float strut = 1;
                [unroll]
                for (int n = 0; n < 6; n++)
                {
                    float away = GetPetal(n);
                    float lean = n == 0 ? 0.2 * away : n == 5 ? -0.2 * away : 0;
                    float way = (n + 0.5) * PI / 3 + lean;
                    float2 q = float2(place.x * cos(way) + place.y * sin(way), place.y * cos(way) - place.x * sin(way));
                    float2 moved = q - float2(away, 0);
                    float inside = moved.x * 0.5 - abs(moved.y) * 0.8660254;
                    if (inside > seam && moved.x <= SIDE + 0.1)
                    {
                        seam = inside;
                        entry = n;
                        along = moved.x;
                        across = moved.y;
                        shift = away;
                    }

                    // The arm that carries it
                    strut = min(strut, max(abs(q.y) - 0.13, max(0.95 - q.x, q.x - 1.3 - away)));
                }
                float isMoved = smoothstep(0, 0.05, shift);
                float turn = (entry + 0.5) * PI / 3;
                float2 p = float2(along * cos(turn) - across * sin(turn), along * sin(turn) + across * cos(turn));
                float r = length(p);
                float angle = atan2(p.y, p.x);
                float sector = entry;
                float3 light = COLORS[entry];
                float gauge = GetGauge(entry);
                float isOn = smoothstep(0, 0.12, gauge);

                // Once it left, a quarter is a whole piece: it has its own edge all around
                float border = along - SIDE;
                float rim = 1.13 - r;
                float edge = max(border, lerp(-1, max(-seam, rim), isMoved));
                float alpha = Inside(edge, pixel) * step(0, seam);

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
                float isStream = step(0.8, r) * step(r, lerp(1.98, 0.8, _Drain));
                color *= 1 - Inside(abs(side) - halfWidth - 0.045, pixel) * isStream;
                float flow = log(max(r, 0.1)) * 3.6 + time * (0.9 + 1.7 * _Fusion) + 4 * _Drain * _Drain + streamEntry * 0.37;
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

                // Energy: a tank along the border. It fills from the top, like the gauges
                float fill = lerp(0.41, 1, step(frac(0.25 - angle / (2 * PI)), _Energy));
                color += lerp(float3(0.5, 0.5, 0.5), float3(1, 0.9, 0), _IsFed) * (0.85 * Stroke(border + 0.27, 0.065, pixel) * fill * step(abs(across), 1.36) * step(0.68, port));
                color += GOLD * (0.7 * Stroke(length(float2(along - 2.22, abs(across) - 1.27)) - 0.09, 0.04, pixel));
                color = lerp(color, DARK * (1.15 + 0.55 * _Fusion), Stroke(border + 0.075, 0.15, pixel));
                color += GOLD * (Stroke(border + 0.17, 0.025, pixel) * (0.45 + 0.55 * _Fusion));

                // Edges of a quarter that left, like the outer one
                float inner = max(-seam, rim);
                color = lerp(color, DARK * 1.4, Stroke(inner + 0.06, 0.12, pixel) * isMoved);
                color += GOLD * (Stroke(inner + 0.17, 0.025, pixel) * 0.7 * isMoved);
                color += GOLD * (exp(-max(r - 1.13, 0) * 2.6) * _Glow * 0.55 * isMoved);
                color = saturate(color);

                // Under the quarters: their arms, and the light of the heart in thin rays, like around the Sun
                float isOpen = smoothstep(0, 0.3, max(max(_PetalsA.x, _PetalsA.y), max(_PetalsA.z, _PetalsB.x)));
                float around = atan2(place.y, place.x);
                float2 toward = place / max(far, 0.001);
                float rays = pow(InkNoise(toward * 17 + float2(time * 0.35, 3)), 3) * 1.6 + pow(InkNoise(toward * 41 + float2(3, time * 0.5)), 4) * 1.8;
                rays = saturate((rays - 0.3) * 1.5) * _Glow * pow(smoothstep(5, 1, far), 1.5) * 0.85;
                float3 under = lerp(GOLD, 1, 0.45 * _Glow);
                float underAlpha = rays;
                float arm = Inside(strut - 0.05, pixel) * isOpen;
                under = lerp(under, lerp(0, DARK * 1.6, Inside(strut, pixel)), arm);
                under = lerp(under, 0.01, Inside(strut + 0.055, pixel) * isOpen);
                underAlpha = max(underAlpha, arm);
                color = lerp(under, color, alpha);
                alpha = alpha + underAlpha * (1 - alpha);

                // The heart does not move
                float core = Inside(far - 1.07 - 0.12 * isOpen, pixel);
                alpha = max(alpha, core);
                // Three jaws turn around the heart, faster and faster
                float heart = far / (1 + 0.02 * sin(time * (3 + 8 * _Fusion)));
                color *= 1 - Inside(heart - 0.9 - 0.16 * isOpen, pixel);
                color += GOLD * (0.5 * _Glow * isOpen * smoothstep(0.55, 1.05, far) * Inside(far - 1.05, pixel));
                float jaw = GetJaws(far, around, 0.985 - 0.1 * _Press + 0.12 * isOpen, time * (0.5 + 2.2 * _Fusion) + 2.5 * _Press, 0.05);
                color *= 1 - Inside(jaw - 0.035, pixel);
                color = lerp(color, lerp(DARK * 1.6, GOLD, 0.35 + 0.65 * _Fusion), Inside(jaw, pixel));

                // The small Sun. Before it, the yellow ball itself is there
                float radius = lerp(0.34, 0.76, smoothstep(0.12, 1, _Fusion)) * (1 + 0.1 * _Drain + 0.03 * _Drain * sin(time * 60));
                float d = far / radius;
                float2 lace = Lace(place * 2.6, radius * 2.6, time * 0.05, 0.4);
                float edgeInk = 0.12 * (Ink(place * 2.2, 5, time * 0.06) - 0.45);
                float3 sun = lerp(float3(0.85, 0.24, 0), float3(1, 0.62, 0.07), Hard(edgeInk - d, -0.93));
                sun = lerp(sun, float3(1, 0.93, 0.7), Hard(edgeInk - d, -0.6));
                sun = lerp(sun, 0.01, lace.y);
                sun = lerp(sun, float3(0.95, 0.34, 0.02), lace.x);
                sun = lerp(sun, float3(1, 0.8, 0.3), Stroke(far - radius + 0.03, 0.06, pixel));
                color = lerp(color, sun, Inside(far - radius, pixel) * smoothstep(0.1, 0.22, _Fusion));

                // Progress around the heart
                float progress = frac(0.25 - around / (2 * PI));
                float progressRing = Stroke(heart - 0.84, 0.075, pixel);
                color += DARK * (0.8 * progressRing);
                color = lerp(color, lerp(GOLD, float3(1, 0.95, 0.7), 0.4 * _Fusion), progressRing * step(progress, _Fusion));

                // Lightning near the end
                float shock = smoothstep(0.62, 0.95, _Fusion) * (1 - isOpen) * smoothstep(0.8, 1, sin(time * 2.6));
                if (shock > 0.001)
                {
                    float tick = floor(frac(time * 0.05) * 480);
                    float bolts = 0;
                    for (int j = 0; j < 6; j++)
                    {
                        float boltTurn = (j + 0.5) * PI / 3;
                        float2 forward = float2(cos(boltTurn), sin(boltTurn));
                        bolts += GetBolt(dot(place, forward), dot(place, float2(-forward.y, forward.x)), j * 9, tick);
                    }
                    color += float3(1, 0.95, 0.78) * (bolts * shock);
                }

                // The dock: three jaws that wait for the body, and close on it. Arrows show the way
                color = saturate(color);
                float2 c = place - float2(DOCK + _Dock.y, 0);
                float gone = length(c);
                float dockAngle = atan2(c.y, c.x);
                float awake = 0.4 + 0.6 * _Fusion;
                float held = saturate(_Dock.x);
                float dockJaw = GetJaws(gone, dockAngle, lerp(1.32, 1.17, _Dock.x), time * 0.35 * (1 - held), 0.075);
                float dockAlpha = Inside(dockJaw - 0.045, pixel);
                float3 dock = lerp(0, lerp(lerp(DARK * 1.6, GOLD, awake), GOLD, held), Inside(dockJaw, pixel));
                float mark = Stroke(gone - 1, 0.045, pixel) * step(0.5, frac(dockAngle / (2 * PI) * 16 + time * 0.1)) * (1 - held) * (0.25 + 0.6 * _Fusion);
                dock = lerp(dock, GOLD, mark * (1 - dockAlpha));
                dockAlpha = max(dockAlpha, mark);
                for (int m = 0; m < 2; m++)
                {
                    float arrow = abs(place.x - 3.3 - 0.24 * m + 0.75 * abs(place.y)) - 0.045;
                    arrow = max(arrow, abs(place.y) - 0.2);
                    float lit = awake * (0.55 + 0.45 * sin(time * 5 - m * 1.4)) * (1 - held) * (1 - isOpen);
                    dock = lerp(dock, GOLD, Inside(arrow, pixel) * lit);
                    dockAlpha = max(dockAlpha, Inside(arrow, pixel) * lit);
                }

                // Flat rings stay in the air behind the body
                for (int k = 0; k < 4; k++)
                {
                    float ringPlace = 1.1 + 0.95 * k;
                    float age = _Dock.z - JUMP * pow(ringPlace / DOCK, 0.7);
                    float left = saturate(1 - age * 2.6) * step(0, age) * step(0, _Dock.z);
                    float ring2 = Stroke(length(place - float2(ringPlace, 0)) - 0.55 - 0.85 * (1 - exp(-age * 6)), 0.17 * left, pixel) * step(0.01, left);
                    dock = lerp(dock, lerp(GOLD, 1, left * left), ring2);
                    dockAlpha = max(dockAlpha, ring2);
                }
                color = lerp(color, dock, dockAlpha);
                alpha = max(alpha, dockAlpha);
                clip(alpha - 0.002);
                float gray = 0.62 * saturate(1.4 * max(color.r, max(color.g, color.b)));
                color = lerp(color, gray, _Ghost);
                return fixed4(GammaToLinearSpace(color), alpha);
            }
            ENDCG
        }
    }
}
