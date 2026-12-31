// What is around the zone: the same ground as the background, but nobody filled it. Only its contour lines are left, like on a
// map. They wrap around the walls, move away with the ticks of the factory, and break into dots until there is nothing.
// When the black hole eats, grains of this ground glitter: a few near the walls first, then more of them and farther.
// The walls are drawn here too, so they bend with the ground when a ball hits them (ElasticGround.hlsl).
// When a white ball makes the zone larger, each part of the walls gives way once its wave is there, then swings like the skin of a drum.
Shader "OutOfNothing/OutsideZone"
{
    Properties
    {
        [HideInInspector] _MainTex ("Sprite", 2D) = "white" {}
        _Color ("Lines", Color) = (0.16, 0.19, 0.34, 1)
        _FillColor ("Ground between the lines", Color) = (0.028, 0.03, 0.05, 1)
        _VoidColor ("Far from the zone", Color) = (0.006, 0.006, 0.012, 1)
        _Scale ("Size of the hills, for a zone 20 high", Float) = 5
        _LinesPerHill ("Lines in the height of a hill", Float) = 7
        _LinesPerUnit ("Lines for each unit away from the walls, for a zone 20 high", Float) = 0.35
        _Pulse ("How much the lines slow down between two rings (0 = steady)", Range(0, 1)) = 0.8
        _Birth ("Extra light of a ring that leaves the walls", Float) = 1.5
        _LineWidth ("Width of the lines (pixels)", Float) = 1.3
        _Reach ("Where the lines are all gone (part of the zone height)", Float) = 0.75
        _GlitterColor ("Glitter", Color) = (0.62, 0.7, 1, 1)
        _GrainSize ("Space between two grains, for a zone 20 high", Float) = 0.5
        _WallColor ("Walls", Color) = (0.3433962, 0.3433962, 0.3433962, 1)
        _CornerRadius ("Radius of the corners of the walls", Float) = 0.25
        // The window of the journal is a small copy of the zone. It is not in the world, so it knows its size, and the impacts do not reach it
        [HideInInspector] _CopySize ("Size of the rectangle that holds a copy, 0 for the real zone", Vector) = (0, 0, 0, 0)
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
            #include "ElasticGround.hlsl"

            struct v2f
            {
                float4 pos : SV_POSITION;
                float2 world : TEXCOORD0;
            };

            float2 _ZoneHalfSize; // Set by GameZone
            float _WallThickness; // Set by GameZone
            float2 _Rings;        // Set by OutsideZone: age of the last ring from 0 to 1, rings that left before it
            float _Glitter;       // Set by OutsideZone: 0 when the black hole is calm, close to 1 when it never stops eating
            fixed4 _Color;
            fixed4 _FillColor;
            fixed4 _VoidColor;
            float _Scale;
            float _LinesPerHill;
            float _LinesPerUnit;
            float _Pulse;
            float _Birth;
            float _LineWidth;
            float _Reach;
            fixed4 _GlitterColor;
            float _GrainSize;
            fixed4 _WallColor;
            float _CornerRadius;
            float4 _CopySize;

            v2f vert (float4 vertex : POSITION)
            {
                v2f o;
                o.pos = UnityObjectToClipPos(vertex);
                o.world = _CopySize.x > 0 ? vertex.xy * _CopySize.xy : mul(unity_ObjectToWorld, vertex).xy;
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

            // Threshold of a 4x4 dither, from 0 to 1
            float Dither (float2 pixel)
            {
                float2 p = floor(fmod(pixel, 4));
                float2 low = fmod(p, 2);
                float2 high = floor(p / 2);
                return (4 * (2 * low.x + 3 * low.y - 4 * low.x * low.y) + 2 * high.x + 3 * high.y - 4 * high.x * high.y + 0.5) / 16;
            }

            // Light of the grains around a place. Each one has its own rhythm and its own moment to wake up,
            // so the whole ground never blinks at once, even when the black hole eats all the time.
            float Grains (float2 world, float size, float awake)
            {
                float2 p = world / size;
                float2 cell = floor(p);
                float seed = Random(cell);
                float2 spot = 0.2 + 0.6 * float2(Random(cell + 31.7), Random(cell + 71.3));
                float radius = max(length(ddy(world)) * 1.8, size * 0.06); // Never thinner than the pixels, larger from close
                float twinkle = saturate(sin(_Time.y * (2.5 + 4 * frac(seed * 57)) + seed * 100));
                return (1 - smoothstep(0.3, 1, length(frac(p) - spot) * size / radius)) * twinkle * twinkle * smoothstep(seed, seed + 0.2, awake);
            }

            // Half of the size of the walls that a place of the world sees, while the wave of a white ball runs
            float2 GetWaveSize (float delay)
            {
                float time = max(delay, 0) * 1.15;
                return lerp(_ZoneWaveSizes.xy, _ZoneWaveSizes.zw, 1 - exp(-4.2 * time) * cos(9 * time));
            }

            fixed4 frag (v2f i) : SV_Target
            {
                // Distance to the outer side of the walls, with round corners. It is negative in the zone
                float2 world = _CopySize.x > 0 ? i.world : i.world - GetShockOffset(i.world);
                bool hasWave = _CopySize.x <= 0 && _ZoneWave.z > 0;
                float delay = hasWave ? GetWaveDelay(world) - 0.12 : -1; // The walls hold for a moment, then give way
                float2 past = abs(world) - (hasWave ? GetWaveSize(delay) : _ZoneHalfSize) + _CornerRadius;
                float side = length(max(past, 0)) + min(max(past.x, past.y), 0) - _CornerRadius;

                // Each click on a white ball pushes the closest walls
                float2 fromHeat = i.world - _GroundHeat.xy;
                float kick = _CopySize.x > 0 ? 0 : _GroundKick * exp(-dot(fromHeat, fromHeat) / 60);
                side -= 0.35 * kick;
                float away = max(side, 0);
                float pixel = fwidth(side);
                float wall = saturate(0.5 - side / pixel);
                float alpha = saturate(0.5 + (side + _WallThickness) / pixel);
                float zoneHeight = 2 * (hasWave ? lerp(_ZoneWaveSizes.y, _ZoneWaveSizes.w, smoothstep(0, 1.5, _ZoneWave.w)) : _ZoneHalfSize.y);
                if (_CopySize.x > 0)
                {
                    // A copy ends under the dust. While it opens, its hills keep the size they have around a zone 20 high
                    alpha *= smoothstep(1, 0.7, away / (_CopySize.y * 0.5 - _ZoneHalfSize.y));
                    zoneHeight = 20;
                }
                clip(alpha - 0.001);

                // A large zone is seen from farther: its hills are larger, but not as much as the zone
                float zoneScale = sqrt(zoneHeight / 20);
                float hill = _Scale * zoneScale;
                float2 place = world / hill;
                float ground = Noise(place + _Time.y * 0.02) * 0.7 + Noise(place * 2.3 - _Time.y * 0.015) * 0.3;

                // The lines run when a ring leaves the walls, then slow down until the next one
                float advance = _Rings.x + _Pulse * sin(_Rings.x * UNITY_TWO_PI) / UNITY_TWO_PI;

                // Near the walls, only the distance counts: the first lines follow the zone
                float height = ground * _LinesPerHill * smoothstep(0, hill, away) + away * _LinesPerUnit / zoneScale - advance;
                if (hasWave)
                {
                    float front = (delay + 0.12) * 26;
                    height -= 1.6 * exp(-front * front / 18) * sin(front * 0.8) * exp(-_ZoneWave.w * 1.1);
                }
                float slope = max(fwidth(height), 0.0001);
                float level = round(height);
                float width = _LineWidth * (fmod(abs(level - _Rings.y), 4) < 0.5 ? 1.8 : 1); // One line out of four is larger, like on a map
                float contour = 1 - smoothstep(width * 0.5, width * 0.5 + 1, abs(height - level) / slope);
                contour *= saturate(1.5 - slope * 1.5); // From too far, the lines would touch each other

                float presence = saturate(1 - away / (zoneHeight * _Reach));
                float shown = step(Dither(floor(i.pos.xy / 2)), presence * 1.1);

                float3 color = lerp(_VoidColor.rgb, _FillColor.rgb * (0.7 + 0.6 * Random((floor(height) - _Rings.y).xx)), presence * presence);
                float light = lerp(0.35, 1, presence);
                if (level == 0) light += _Birth * (1 - _Rings.x) * (1 - _Rings.x);

                if (_Glitter > 0.001)
                {
                    float awake = _Glitter * lerp(0.2, 1.2, presence);
                    float shimmer = Noise(place * 5 + _Time.y * float2(1.1, -0.8));
                    light += awake * 3 * shimmer * shimmer;
                    color += _GlitterColor.rgb * Grains(world, _GrainSize * zoneScale, awake) * lerp(0.5, 1.2, _Glitter);
                }

                color += _Color.rgb * contour * shown * light;

                // The walls are white where they just gave way, then they cool down
                float hot = saturate(kick * 0.9 + smoothstep(0, 0.08, delay) * exp(-max(delay, 0) * 2.4));
                color = lerp(color, lerp(_WallColor.rgb, 1, hot), wall);
                color += float3(0.75, 0.8, 1) * hot * exp(-away * 1.6) * (1 - wall) * 0.3;
                return fixed4(_CopySize.x > 0 ? color : RevealGround(color, world, ground), alpha);
            }
            ENDCG
        }
    }
}
