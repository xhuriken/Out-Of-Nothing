// Draws the electric arcs. ElectricArc.cginc gives them their shape and moves it.
Shader "OutOfNothing/ElectricArc"
{
    Properties
    {
        _Drift ("How fast the path moves", Range(0, 4)) = 1
        _StrikeRate ("New paths per second", Range(0, 6)) = 0.9
        _StrikeLight ("Light of a new path", Range(0, 4)) = 0.75
        _Calm ("How much an arc moves while it waits for a spark, compared to a lit one", Range(0, 1)) = 0.35
        _Rest ("Light of an arc that waits for a spark, compared to a lit one", Range(0, 1)) = 0.17
        _Gray ("Color of an arc without energy", Color) = (0.5, 0.5, 0.5, 0.4)
        _SparkThickness ("Thickness of a spark (part of the ribbon)", Range(0, 1)) = 0.26
        _SparkFront ("Length of the round front of a spark", Range(0.02, 1)) = 0.14
        _SparkTail ("Time the tail of a spark takes to go out, in beats", Range(0.01, 0.5)) = 0.08
        _EndLength ("Length of the thicker ends", Range(0.05, 2)) = 0.5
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
            #include "ElectricArc.cginc"

            struct v2f
            {
                float4 pos : SV_POSITION;
                fixed4 color : COLOR;
                float3 light : TEXCOORD0; // x: place across the ribbon (-1 to 1), y: heat of the last strike (0 to 1), z: 1 for a lit arc
                float2 path : TEXCOORD1;  // x: distance along the arc, y: seed
                float3 shape : TEXCOORD2; // x: distance to the other end, y: length of the ends, z: thickness of the ends
                float4 sparks : TEXCOORD3; // xy: beats since each spark went by, negative if it is still to come, zw: speed, in fronts per beat
                float4 energy : TEXCOORD4; // xy: the same for the energy before them, z: 1 if it was a spark, w: beats between two sparks, 1 at most
            };

            float _StrikeLight;
            float _EndLength;
            float _Rest;
            fixed4 _Gray;
            float _SparkThickness;
            float _SparkFront;
            float _SparkTail;
            fixed4 _Hot;
            float _Core;
            float _Thread;
            float _Glow;

            // Beats since a spark went by a place of the arc
            float GetSparkAge (float2 spark, float place)
            {
                return _ArcClock - spark.x - spark.y * (spark.y < 0.0 ? place - 1.0 : place);
            }

            // Light of a spark: a round front, then a short tail
            float GetSparkLight (float age, float speed, float tail)
            {
                float front = saturate(1.0 + age * speed);
                return age < 0.0 ? front * (2.0 - front) : exp(-age / tail);
            }

            v2f vert (appdata v)
            {
                ArcPoint p = GetArcPoint(v, 1.0);

                float heat = saturate(exp(-p.age * 9.0) * _StrikeLight) * (1.0 - _Simplicity);

                v2f o;
                o.pos = mul(UNITY_MATRIX_VP, float4(p.world, 0.0, 1.0));
                o.color = v.color;
                o.light = float3(sign(v.place.y), heat, p.lit);
                o.path = float2(p.distance, p.seed);
                o.shape = float3(p.size - p.distance, min(_EndLength, p.size * 0.45), v.place.w);

                // From far away the front is still two pixels long
                float3 speed = p.size / (max(abs(float3(v.sparks.yw, v.energy.y)), 0.01) * max(_SparkFront, GetPixel() * 2.0));
                o.sparks = float4(GetSparkAge(v.sparks.xy, v.place.x), GetSparkAge(v.sparks.zw, v.place.x), speed.xy);

                // Two sparks that cross each other do not follow each other
                float gap = v.sparks.y * v.sparks.w < 0.0 ? 1.0 : abs(v.sparks.x - v.sparks.z);
                o.energy = float4(GetSparkAge(v.energy, v.place.x), speed.z, abs(sign(v.energy.y)), saturate(gap));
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
                float lit = i.light.z;
                float detail = 1.0 - _Simplicity;
                float blur = fwidth(across);

                // One spark per beat is a clear point of light. The closer they follow each other, the softer they are: the arc glows, it does not blink
                float gap = max(i.energy.w, 0.35);
                float tail = _SparkTail / (gap * gap);
                float spark = max(GetSparkLight(i.sparks.x, i.sparks.z, tail), GetSparkLight(i.sparks.y, i.sparks.w, tail));
                spark = max(spark, GetSparkLight(i.energy.x, i.energy.y, tail) * i.energy.z) * lerp(0.3, 1.0, i.energy.w);
                float heat = max(i.light.y, spark * 0.4);

                // A spark leaves its color behind it, but one that is still to come changes nothing
                float2 silence = i.sparks.xy < 0.0 ? 1000.0 : i.sparks.xy;
                float awake = GetAwake(min(i.energy.x, min(silence.x, silence.y)));

                // The cable gets thicker where it touches a node, and where a spark goes by
                float end = saturate(1.0 - min(i.path.x, i.shape.x) / i.shape.y);
                end *= end;

                // The sharp details are drawn here, so they do not need more points in the mesh
                float time = _Time.y * _Drift;
                float mainOffset = Zigzag(i.path.x * 6.5 + time * 9.0 + i.path.y) * 0.3 * lit * detail * (1.0 - end);
                float thinOffset = Zigzag(i.path.x * 3.1 - time * 7.0 + i.path.y * 2.3) * 0.9;

                float thickness = _Core * (1.0 + 0.6 * i.light.y) * lerp(1.0, i.shape.z, end);
                thickness = max(thickness, max(_SparkThickness, blur) * spark);
                float core = DrawThread(across, mainOffset, max(thickness, blur * 0.5), blur);
                float thread = DrawThread(across, thinOffset, _Thread, blur) * lit * detail * (1.0 - end) * (0.35 + 0.65 * heat);
                float edge = saturate(1.0 - abs(across));
                float glow = saturate(1.0 - abs(across - mainOffset)) * edge * edge * _Glow * max(lit, spark) * (0.5 + heat);

                // Gray without energy, dark yellow while it waits, and the full color where the energy is
                float3 color = lerp(lerp(_Gray.rgb, i.color.rgb * _Rest, awake), i.color.rgb, max(lit, spark));
                float alpha = i.color.a * lerp(_Gray.a, 1.0, max(awake, lit));

                // A spark is as clear on a long arc as on a short one
                alpha = lerp(alpha, sqrt(i.color.a), spark);

                // Yellow turns to white where the energy is. The glow adds its light to what is behind it
                color = lerp(color, _Hot.rgb, max(core * heat, thread * 0.5 * lit));
                float light = saturate(core + thread) + glow;
                return fixed4(color * (alpha * light * (1.0 + 0.5 * heat)), alpha * core);
            }
            ENDCG
        }
    }
}
