// The things of the world, taken as they are and stretched like a thread around the eye that swallows them.
// The mesh holds a picture of each thing at its place. All the movement is here, so it costs nothing to the processor. See NightmareThreads.cs.
Shader "OutOfNothing/NightmareThread"
{
    Properties
    {
        [PerRendererData] _MainTex ("Pictures of the things", 2D) = "black" {}
        [PerRendererData] _Eye ("Place of the eye", Vector) = (0, 0, 0, 0)
        [PerRendererData] _Clock ("Time since the end began", Float) = 0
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

            // The side close to the eye leaves first. The far side follows, this many times later
            #define LAG 0.9
            #define TURN 1.9
            #define THINNEST 0.2

            sampler2D _MainTex;
            float4 _Eye;
            float _Clock;

            struct appdata
            {
                float4 vertex : POSITION;
                float4 uv : TEXCOORD0;   // xy: in the picture, zw: in the frame of the thing
                float4 pull : TEXCOORD1; // x: time it leaves, y: 0 on the side of the eye and 1 on the other, z: angle of its center, w: time it takes
            };

            struct v2f
            {
                float4 pos : SV_POSITION;
                float4 uv : TEXCOORD0;
                float glow : TEXCOORD1;
            };

            v2f vert(appdata v)
            {
                float age = _Clock - v.pull.x;
                float t = saturate(age / v.pull.w * (1 + LAG) - LAG * v.pull.y);
                float fall = pow(t, 2.3);

                // Around the eye: closer and closer, thinner and thinner
                float2 from = v.vertex.xy - _Eye.xy;
                float s, c;
                sincos(v.pull.z, s, c);
                float2 own = float2(from.x * c + from.y * s, from.y * c - from.x * s);
                float reach = length(own) * pow(1 - fall, 1.15);
                float thin = lerp(1, THINNEST, smoothstep(0.02, 0.6, t)) * min(pow(max(1 - fall, 0.001), -0.85), 5); // It would vanish near the eye
                float wave = 0.035 * sin(v.pull.y * 8 - age * 13) * smoothstep(0, 0.3, t) * (1 - t);
                float angle = v.pull.z + atan2(own.y, own.x) * thin + wave - TURN * fall * fall;
                float2 place = _Eye.xy + reach * float2(cos(angle), sin(angle));

                // Not there yet: the real thing still shows
                if (age < 0 || age > v.pull.w) place = _Eye.xy;

                v2f o;
                o.pos = mul(UNITY_MATRIX_VP, float4(place, 0, 1));
                o.uv = v.uv;
                o.glow = smoothstep(0.1, 0.8, t);
                return o;
            }

            float4 frag(v2f i) : SV_Target
            {
                float4 color = tex2D(_MainTex, i.uv.xy);
                float2 frame = step(0, i.uv.zw) * step(i.uv.zw, 1);

                // A thin thread mixes the lines of the thing with its dark inside: they get brighter
                color.rgb *= 1 + 2.5 * i.glow;
                return color * (frame.x * frame.y);
            }
            ENDCG
        }
    }
}
