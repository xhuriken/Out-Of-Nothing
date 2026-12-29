// A ripple that bends the picture around an impact. On the walls of the zone, the picture also breaks like a window:
// the shards slip and turn what is behind them, then go back in place. One quad per wave, see Shockwaves.cs.
Shader "OutOfNothing/Shockwave"
{
    Properties
    {
        _Shatter ("How far the shards slip (part of the radius)", Range(0, 0.5)) = 0.05
        _Softness ("Width of the soft side of a shard (part of the radius)", Range(0.001, 0.2)) = 0.12
        _Bend ("How much the ripple bends (part of the radius)", Range(0, 0.5)) = 0.08
        _Dispersion ("How much the colors split", Range(0, 1)) = 0.05
        _Gain ("Light the shards add to what is behind them", Range(0, 8)) = 0.4
        _CrackLight ("Light in the cracks", Range(0, 4)) = 0.3
        _Glow ("Glow of the explosions", Range(0, 4)) = 1.2
    }
    SubShader
    {
        Tags { "Queue" = "Transparent" "RenderType" = "Transparent" "IgnoreProjector" = "True" }
        Cull Off
        ZWrite Off
        ZTest Always
        Blend SrcAlpha OneMinusSrcAlpha

        // One copy of the screen for all the waves, and none when there is no wave
        GrabPass { "_ShockwaveBackground" }

        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.0
            #include "UnityCG.cginc"

            #define TAU 6.2831853
            #define SECTORS 9.0
            #define RING_GROWTH 3.0

            struct appdata
            {
                float4 vertex : POSITION;
                fixed4 color : COLOR;     // Light of the cracks. a: 1 when the wave also glows, 0 when it only bends the picture
                float4 wave : TEXCOORD0;  // xy: place in the quad (-1 to 1), z: age (0 to 1), w: radius
                float4 shape : TEXCOORD1; // xy: where the impact breaks the picture (0 when it does not), z: seed, w: how close the camera is (0 to 1)
            };

            struct v2f
            {
                float4 pos : SV_POSITION;
                fixed4 color : COLOR;
                float4 wave : TEXCOORD0;
                float4 shape : TEXCOORD1;
                float3 world : TEXCOORD2;
            };

            struct Shard
            {
                float2 center;
                float2 random;
                float edge; // Distance to the nearest crack
                float light; // Light of that crack: some are bright, some do not show, and none that turns around the impact
            };

            sampler2D _ShockwaveBackground;
            float _Shatter;
            float _Softness;
            float _Bend;
            float _Dispersion;
            float _Gain;
            float _CrackLight;
            float _Glow;

            v2f vert (appdata v)
            {
                v2f o;
                o.pos = UnityObjectToClipPos(v.vertex);
                o.world = mul(unity_ObjectToWorld, v.vertex).xyz;
                o.color = v.color;
                o.wave = v.wave;
                o.shape = v.shape;
                return o;
            }

            float2 Random2 (float3 p)
            {
                p = frac(p * float3(0.1031, 0.1030, 0.0973));
                p += dot(p, p.yzx + 33.33);
                return frac((p.xx + p.yz) * p.zy);
            }

            // Finds the shard of a place. The centers of the shards are on rings, so they are small near the impact, then long and large
            Shard FindShard (float2 place, float seed)
            {
                Shard shard = (Shard)0;
                float nearest = 100;
                float second = 100;
                float2 secondCenter = 0;
                float secondRandom = 0;

                float turn = atan2(place.y, place.x) / TAU;
                float ring = round(log(max(length(place), 0.12)) / log(RING_GROWTH));
                for (int i = -1; i <= 1; i++)
                {
                    float shift = 0.5 * (ring + i);
                    float sector = round(turn * SECTORS - shift);
                    for (int j = -1; j <= 1; j++)
                    {
                        float2 cell = float2(ring + i, sector + j);
                        float2 random = Random2(float3(cell.x + 20, cell.y - SECTORS * floor(cell.y / SECTORS), seed * 97));
                        float angle = (cell.y + shift + (random.x - 0.5) * 0.8) * TAU / SECTORS;
                        float2 center = pow(RING_GROWTH, cell.x + (random.y - 0.5) * 0.8) * float2(cos(angle), sin(angle));

                        float2 offset = place - center;
                        float distance = dot(offset, offset);
                        if (distance < nearest)
                        {
                            second = nearest;
                            secondCenter = shard.center;
                            secondRandom = shard.random.x;
                            nearest = distance;
                            shard.center = center;
                            shard.random = random;
                        }
                        else if (distance < second)
                        {
                            second = distance;
                            secondCenter = center;
                            secondRandom = random.x;
                        }
                    }
                }

                float2 across = secondCenter - shard.center;
                float gap = max(length(across), 0.0001);
                shard.edge = (second - nearest) / (2 * gap);
                shard.light = saturate(frac((shard.random.x + secondRandom) * 5.3) * 1.6 - 0.3);

                // Only the cracks that run away from the impact have light: closed ones would look like scales
                float turning = dot(across / gap, place / max(length(place), 0.0001));
                shard.light *= smoothstep(0.6, 0.15, abs(turning));
                return shard;
            }

            float3 Background (float3 world, float2 offset)
            {
                float4 grab = ComputeGrabScreenPos(mul(UNITY_MATRIX_VP, float4(world.xy + offset, world.z, 1)));
                // Out of the screen, the picture is mirrored: the walls are often on its edge, and that line would fill whole shards
                return tex2D(_ShockwaveBackground, 1 - abs(1 - abs(grab.xy / grab.w))).rgb;
            }

            fixed4 frag (v2f i) : SV_Target
            {
                float2 place = i.wave.xy;
                float age = i.wave.z;
                float seed = i.shape.z;
                float strength = i.shape.w;
                float distance = length(place);
                float2 outwards = place / max(distance, 0.0001);

                // The cracks run out at once, each one as far as it can. Behind a wall they stop sooner
                Shard shard = FindShard(place, seed);
                float shardDistance = length(shard.center);
                float reach = lerp(0.5, 0.95, frac(shard.random.x * 7.3)) * (1 - 0.4 * saturate(dot(shard.center, i.shape.xy) * 2));
                float crackFront = 1 - pow(1 - age, 7);
                float broken = step(shardDistance, reach) * saturate((crackFront - shardDistance) * 12);

                // The shards go back in place from the outside to the center
                float healing = lerp(0.6, 0.15, shardDistance) + shard.random.y * 0.15;
                broken *= 1 - smoothstep(healing, healing + 0.3, age);

                // Barely there for a camera that just left the normal view, and only full from the closest one. It fades away from the impact
                broken *= strength * strength * dot(i.shape.xy, i.shape.xy) * smoothstep(1, 0.3, distance);

                // Each shard slips its own way, away from the impact, turns, and shows a picture of another size. It never stops moving
                float2 slip = (shard.random - 0.5) * 1.6 + shard.center / max(shardDistance, 0.0001) * 0.6;
                float2 inside = place - shard.center;
                float2 turned = inside * 0.2 * shard.random.x + float2(-inside.y, inside.x) * (shard.random.y - 0.5) * 0.7;
                float drift = 0.6 + 1.4 * age;
                float2 offset = -(slip * _Shatter + turned) * drift * broken * (1 - 0.6 * shardDistance) * smoothstep(0, _Softness, shard.edge);

                // The ripple follows. Its front is not a circle: it runs faster in some directions
                float angle = atan2(place.y, place.x);
                float front = 1 - pow(1 - age, 2.5);
                float wobble = 0.09 * sin(angle * 3 + seed * 40) + 0.05 * sin(angle * 7 - seed * 90);
                float phase = (distance * (1 + wobble) - front * 0.85) / lerp(0.1, 0.2, age);
                float ripple = 2.33 * phase * exp(-phase * phase);
                float fade = (1 - age) * (1 - age) * saturate((1 - distance) * 5) * strength;
                offset += outwards * ripple * _Bend * fade * smoothstep(0, 0.3, distance); // Nothing turns over at the center

                // Each color takes its own way through the glass
                float2 bend = offset * i.wave.w;
                float3 color;
                color.r = Background(i.world, bend * (1 - _Dispersion)).r;
                color.g = Background(i.world, bend).g;
                color.b = Background(i.world, bend * (1 + _Dispersion)).b;

                // The shards catch light, or nothing would show on the dark background. What is already bright keeps its light
                color += color * (_Gain * broken * shard.random.y / (1 + 12 * max(color.r, max(color.g, color.b))));

                // The cracks are soft folds of light, that get dark away from the impact. Their colors are split too
                float near = saturate(1 - distance) * smoothstep(0.02, 0.25, distance);
                float width = fwidth(distance) * 1.3;
                float3 crack = exp(-shard.edge / (width * float3(0.8, 1, 1.25)));
                color += i.color.rgb * crack * (broken * near * shard.light * _CrackLight);

                // The glow has a sharp front and a long tail
                float glow = 0.8 * exp(-phase * phase * (phase > 0 ? 14 : 1.5));
                color += i.color.rgb * (_Glow * i.color.a * fade * glow);

                return fixed4(color, saturate(broken * 8 + exp(-phase * phase) * fade * 12));
            }
            ENDCG
        }
    }
}
