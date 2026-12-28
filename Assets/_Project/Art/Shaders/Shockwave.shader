// Ring that bends what is behind it, with a light trace of color. One quad per wave, see Shockwaves.cs.
Shader "OutOfNothing/Shockwave"
{
    Properties
    {
        _Bend ("Bend (part of the radius)", Range(0, 1)) = 0.35
        _Glow ("Glow", Range(0, 4)) = 1.2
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
            #include "UnityCG.cginc"

            struct appdata
            {
                float4 vertex : POSITION;
                fixed4 color : COLOR;
                float4 wave : TEXCOORD0; // xy: place in the quad (-1 to 1), z: age (0 to 1), w: radius
            };

            struct v2f
            {
                float4 pos : SV_POSITION;
                fixed4 color : COLOR;
                float4 wave : TEXCOORD0;
                float3 world : TEXCOORD1;
            };

            sampler2D _ShockwaveBackground;
            float _Bend;
            float _Glow;

            v2f vert (appdata v)
            {
                v2f o;
                o.pos = UnityObjectToClipPos(v.vertex);
                o.world = mul(unity_ObjectToWorld, v.vertex).xyz;
                o.color = v.color;
                o.wave = v.wave;
                return o;
            }

            fixed4 frag (v2f i) : SV_Target
            {
                float distance = length(i.wave.xy);
                float2 outwards = i.wave.xy / max(distance, 0.0001);
                float age = i.wave.z;
                float fade = (1 - age) * (1 - age);

                // The front of the wave is sharp. What it bends fades behind it, over a width that shrinks with time
                float width = lerp(0.55, 0.25, age);
                float behind = (0.96 - distance) / width;
                float front = smoothstep(1, 0.96, distance);
                float lens = front * pow(saturate(1 - behind), 1.5) * step(0, behind + 0.2);
                float glow = front * pow(saturate(1 - behind * 4), 2);

                // Take the background from closer to the center: the ring looks like a lens that passes
                float3 source = i.world;
                source.xy -= outwards * lens * fade * _Bend * i.wave.w;
                float4 grab = ComputeGrabScreenPos(mul(UNITY_MATRIX_VP, float4(source, 1)));
                fixed4 color = tex2Dproj(_ShockwaveBackground, UNITY_PROJ_COORD(grab));

                color.rgb += i.color.rgb * (_Glow * glow * fade);
                color.a = saturate(lens * 4);
                return color;
            }
            ENDCG
        }
    }
}
