// Gives the electric arcs their shape and moves it. The mesh only says where an arc starts and ends, see ElectricArcs.cs.
// An arc strikes on a tight path with a flash, then swells and drifts away until it strikes again somewhere else.
Shader "OutOfNothing/ElectricArc"
{
    Properties
    {
        _Drift ("How fast the path moves", Range(0, 4)) = 1
        _StrikeRate ("New paths per second", Range(0, 6)) = 0.9
        _StrikeLight ("Light of a new path", Range(0, 4)) = 0.75
        _PulseSpeed ("Speed of the energy along the arc", Range(0, 20)) = 7
        _PulseGap ("Distance between two pulses of energy", Range(0.5, 10)) = 3.5
        [HDR] _Hot ("Color where the energy is", Color) = (1, 0.9, 0.5, 1)
        _Core ("Thickness of the main thread (part of the ribbon)", Range(0, 1)) = 0.11
        _Thread ("Thickness of the thin thread (part of the ribbon)", Range(0, 1)) = 0.045
        _Glow ("Light around the main thread", Range(0, 1)) = 0.3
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

            struct appdata
            {
                float4 start : POSITION;   // xy: first end of the arc, z: seed
                fixed4 color : COLOR;
                float4 end : TEXCOORD0;    // xy: other end, z: part of the width, w: 1 if energy flows, 0 for a still arc
                float3 place : TEXCOORD1;  // x: place along the arc (0 to 1), y: half width, negative on one side, z: how far it can leave the straight line
            };

            struct v2f
            {
                float4 pos : SV_POSITION;
                fixed4 color : COLOR;
                float3 light : TEXCOORD0; // x: place across the ribbon (-1 to 1), y: heat (0 to 1), z: 1 if energy flows
                float2 path : TEXCOORD1;  // x: distance along the arc, y: seed
            };

            float _Drift;
            float _StrikeRate;
            float _StrikeLight;
            float _PulseSpeed;
            float _PulseGap;
            fixed4 _Hot;
            float _Core;
            float _Thread;
            float _Glow;

            float Random (float n)
            {
                return frac(sin(n * 12.9898) * 43758.5453);
            }

            // Random line with sharp corners, from -1 to 1
            float Zigzag (float x)
            {
                float cell = floor(x);
                return lerp(Random(cell), Random(cell + 1.0), x - cell) * 2.0 - 1.0;
            }

            // Distance to the straight line. Three lines that slide one over the other: the path never repeats
            float Bend (float distance, float seed)
            {
                float time = _Time.y * _Drift;
                return Zigzag(distance * 0.9 + time * 1.7 + seed) * 0.45
                    + Zigzag(distance * 2.3 - time * 3.1 + seed * 1.3) * 0.35
                    + Zigzag(distance * 5.1 + time * 5.3 + seed * 1.7) * 0.2;
            }

            v2f vert (appdata v)
            {
                float2 span = v.end.xy - v.start.xy;
                float size = max(length(span), 0.0001);
                float2 along = span / size;
                float2 side = float2(-along.y, along.x);
                float distance = v.place.x * size;

                // Each arc strikes at its own rhythm
                float seed = v.start.z;
                float rhythm = _Time.y * _StrikeRate * (0.7 + 0.6 * Random(seed)) + seed * 0.37;
                float age = frac(rhythm);
                seed += Random(floor(rhythm)) * 97.0;

                // The path moves away from the straight line, less near the two ends (place.z) and on a short arc
                float reach = v.place.z * v.end.w * lerp(0.6, 1.3, age) * saturate(size * 0.5);
                const float Step = 0.05;
                float bend = Bend(distance, seed);
                float slope = (Bend(distance + Step, seed) - bend) / Step * reach;
                float2 normal = normalize(side - along * slope);

                // Energy runs from one end to the other
                float pulse = frac((distance - _Time.y * _PulseSpeed) / _PulseGap + Random(seed));
                pulse = saturate(1.0 - abs(pulse - 0.5) * 5.0);
                float heat = saturate(exp(-age * 9.0) * _StrikeLight + pulse * pulse * 0.6);

                float2 world = v.start.xy + span * v.place.x + side * (bend * reach)
                    + normal * (v.place.y * v.end.z);

                v2f o;
                o.pos = mul(UNITY_MATRIX_VP, float4(world, 0.0, 1.0));
                o.color = v.color;
                o.light = float3(sign(v.place.y), heat, v.end.w);
                o.path = float2(distance, seed);
                return o;
            }

            // Light of a thread that crackles inside the ribbon
            float DrawThread (float across, float offset, float thickness, float blur)
            {
                return 1.0 - smoothstep(thickness - blur, thickness + blur, abs(across - offset));
            }

            fixed4 frag (v2f i) : SV_Target
            {
                float across = i.light.x;
                float heat = i.light.y;
                float isActive = i.light.z;
                float blur = fwidth(across);

                // The sharp details are drawn here, so they do not need more points in the mesh
                float time = _Time.y * _Drift;
                float mainOffset = Zigzag(i.path.x * 6.5 + time * 9.0 + i.path.y) * 0.3 * isActive;
                float thinOffset = Zigzag(i.path.x * 3.1 - time * 7.0 + i.path.y * 2.3) * 0.9;

                float core = DrawThread(across, mainOffset, _Core * (1.0 + 0.6 * heat), blur);
                float thread = DrawThread(across, thinOffset, _Thread, blur) * isActive * (0.35 + 0.65 * heat);
                float edge = saturate(1.0 - abs(across));
                float glow = saturate(1.0 - abs(across - mainOffset)) * edge * edge * _Glow * isActive * (0.5 + heat);

                // Yellow turns to white where the energy is. The glow adds its light to what is behind it
                float3 color = lerp(i.color.rgb, _Hot.rgb, max(core * heat, thread * 0.5) * isActive);
                float light = saturate(core + thread) + glow;
                return fixed4(color * (i.color.a * light * (1.0 + 0.5 * heat * isActive)), i.color.a * core);
            }
            ENDCG
        }
    }
}
