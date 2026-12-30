// The fire ball: the ring of a normal ball, made of real fire. See FireLook.cs.
// The hole stays open, and the flames leave the ring on the outside: up at rest, behind the ball when it moves.
// With a low strength, a few flames only: it covers a ball that is about to catch fire.
Shader "OutOfNothing/FireBall"
{
    Properties
    {
        _Wind ("Where the flames go, up to 1", Vector) = (0, 0, 0, 0)
        _Strength ("Part of the ring that burns", Range(0, 1)) = 1
        _Hot ("Extra heat", Range(0, 1)) = 0
        _Seed ("Makes two balls different", Float) = 0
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

            // Half of the quad, for a ball of a normal size. The quad must have this scale, twice
            #define REACH 0.9

            // Middle line of the ring of a ball
            #define RING 0.3

            struct v2f
            {
                float4 pos : SV_POSITION;
                float2 place : TEXCOORD0;
            };

            float4 _Wind;
            float _Strength;
            float _Hot;
            float _Seed;

            v2f vert (appdata_base v)
            {
                v2f o;
                o.pos = UnityObjectToClipPos(v.vertex);
                o.place = (v.texcoord.xy * 2 - 1) * REACH;
                return o;
            }

            float GetSmoke (float2 p)
            {
                float sum = 0.5 * InkNoise(p) + 0.27 * InkNoise(p * 2.03 + 17) + 0.15 * InkNoise(p * 4.1 + 31) + 0.08 * InkNoise(p * 8.3 + 5);
                return sum;
            }

            fixed4 frag (v2f i) : SV_Target
            {
                float2 q = i.place;
                float time = _Time.y;
                float r = length(q);
                float speed = length(_Wind.xy);
                float2 way = lerp(float2(0, 1), _Wind.xy / max(speed, 0.001), saturate(speed * 4));

                // Real fire: a noise bent by two others, which runs with the flames
                float2 s = float2(dot(q, float2(-way.y, way.x)), dot(q, way)) * 3.2 + _Seed;
                float2 flow = float2(0, -time * 1.7);
                float2 bent = float2(GetSmoke(s * 1.5 + flow * 0.7), GetSmoke(s * 1.5 + flow * 0.55 + 40)) - 0.5;
                float n = GetSmoke(s * 2.1 + bent * 3.2 + flow);
                float detail = GetSmoke(s * 5 + bent * 4.5 + flow * 1.6 + 11);
                float seams = 1 - abs(2 * GetSmoke(s * 1.9 + bent * 2.6 + flow * 0.6 + 60) - 1);

                float side = saturate(dot(q / max(r, 0.001), way) * 0.5 + 0.5);
                float outer = 0.05 + (0.035 + (0.1 + 0.3 * speed) * side * side) * smoothstep(0.3, 0.75, n) * 1.7 + 0.03 * (detail - 0.5);
                float inner = 0.055 + 0.05 * (n - 0.45) + 0.03 * (detail - 0.5);
                float across = r > RING ? (r - RING) / max(outer, 0.01) : (RING - r) / max(inner, 0.01);
                float body = smoothstep(1.15, 0.72, across) * smoothstep(1.05 - 1.3 * _Strength, 1.2 - 1.3 * _Strength, n + 0.15);
                float core = exp(-across * across * 1.6);
                float heat = body * (0.12 + 0.42 * n + 0.34 * seams * seams + 0.3 * core) + 0.34 * (detail - 0.5) * body + _Hot * body;

                float3 color = lerp(float3(0.3, 0.01, 0), float3(0.8, 0.08, 0.01), smoothstep(0.08, 0.28, heat));
                color = lerp(color, float3(1, 0.36, 0.02), smoothstep(0.26, 0.5, heat));
                color = lerp(color, float3(1, 0.72, 0.12), smoothstep(0.5, 0.74, heat));
                color = lerp(color, float3(1, 0.96, 0.7), smoothstep(0.76, 1.02, heat));
                float alpha = smoothstep(0.04, 0.2, heat * step(0.001, body));

                // A soft light around, gone before the edge of the quad
                float glow = 0.3 * _Strength * exp(-max(abs(r - RING) - 0.05, 0) * 11) * smoothstep(REACH, REACH * 0.7, r);
                color = lerp(float3(1, 0.28, 0.02), color, alpha);
                alpha = alpha + glow * (1 - alpha);
                clip(alpha - 0.002);
                return fixed4(GammaToLinearSpace(saturate(color)), alpha);
            }
            ENDCG
        }
    }
}
