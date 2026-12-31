// Bends the picture where the wave of a white ball runs. It covers the whole view, but only while there is a wave: see ZoneWave.cs.
Shader "OutOfNothing/ZoneWave"
{
    Properties
    {
        [HideInInspector] _MainTex ("Sprite", 2D) = "white" {}
        _Bend ("How far the wave pushes the picture, for a wave that runs 26 units in a second", Float) = 1.5
        _Width ("Width of the front, in seconds of its way", Range(0.01, 0.5)) = 0.085
        _Dispersion ("How much the colors split", Range(0, 1)) = 0.08
    }
    SubShader
    {
        Tags { "Queue" = "Transparent" "RenderType" = "Transparent" "IgnoreProjector" = "True" }
        Cull Off
        ZWrite Off
        ZTest Always

        // The name is not the one of the shockwaves: this copy also has what they drew
        GrabPass { "_ZoneWaveBackground" }

        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 4.5
            #include "UnityCG.cginc"
            #include "ElasticGround.hlsl"

            struct v2f
            {
                float4 pos : SV_POSITION;
                float3 world : TEXCOORD0;
            };

            sampler2D _ZoneWaveBackground;
            float _Bend;
            float _Width;
            float _Dispersion;

            v2f vert (float4 vertex : POSITION)
            {
                v2f o;
                o.pos = UnityObjectToClipPos(vertex);
                o.world = mul(unity_ObjectToWorld, vertex).xyz;
                return o;
            }

            float3 Background (float3 world, float2 offset)
            {
                float4 grab = ComputeGrabScreenPos(mul(UNITY_MATRIX_VP, float4(world.xy + offset, world.z, 1)));
                return tex2D(_ZoneWaveBackground, 1 - abs(1 - abs(grab.xy / grab.w))).rgb; // Mirrored out of the screen
            }

            fixed4 frag (v2f i) : SV_Target
            {
                float front = GetWaveDelay(i.world.xy) / _Width;
                float shape = exp(-front * front);
                clip(shape - 0.004); // Everywhere else, the picture stays as it is

                float2 fromCenter = i.world.xy - _ZoneWave.xy;
                float distance = length(fromCenter);
                float push = front * shape * _Bend * (_ZoneWave.z / 26) * exp(-_ZoneWave.w * 1.6);
                push *= smoothstep(0, _ZoneWave.z * _Width, distance); // Nothing turns over at the center
                float2 offset = fromCenter / max(distance, 0.0001) * push;

                float3 color;
                color.r = Background(i.world, offset * (1 - _Dispersion)).r;
                color.g = Background(i.world, offset).g;
                color.b = Background(i.world, offset * (1 + _Dispersion)).b;
                return fixed4(color, 1);
            }
            ENDCG
        }
    }
}
