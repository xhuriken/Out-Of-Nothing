// A ball so heavy that it bends the background. The lens is around the ball and pulls the picture in, the trail behind it leaves
// ripples that calm down. It is drawn just above the background, so it never touches the balls and the machines.
Shader "OutOfNothing/HeavyWake"
{
    Properties
    {
        [HideInInspector] _MainTex ("Sprite", 2D) = "white" {}
        [Toggle(LENS)] _Lens ("Lens around the ball, or trail", Float) = 0
        _Bend ("How much it bends (part of the half width)", Range(0, 1)) = 0.6
        _Ripples ("Ripples along the trail", Float) = 5
        _Speed ("Speed of the ripples", Float) = 1.6
        _Relief ("Light on the slopes of the ripples, shadow in the lens", Range(0, 4)) = 2.5
    }
    SubShader
    {
        Tags { "Queue" = "Transparent" "RenderType" = "Transparent" "IgnoreProjector" = "True" }
        Cull Off
        ZWrite Off
        Blend SrcAlpha OneMinusSrcAlpha

        // One copy of the background for all the heavy balls, and none when there is no such ball on the screen
        GrabPass { "_HeavyWakeBackground" }

        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.0
            #pragma shader_feature_local LENS
            #include "UnityCG.cginc"

            #define TAU 6.2831853

            struct appdata
            {
                float4 vertex : POSITION;
                fixed4 color : COLOR;
                float2 uv : TEXCOORD0;
            };

            struct v2f
            {
                float4 pos : SV_POSITION;
                fixed4 color : COLOR;
                float2 uv : TEXCOORD0; // Trail: age, side. Lens: place in the quad
                float4 grab : TEXCOORD1;
            };

            sampler2D _HeavyWakeBackground;
            float4 _HeavyWakeBackground_TexelSize;
            float _Bend;
            float _Ripples;
            float _Speed;
            float _Relief;

            v2f vert (appdata v)
            {
                v2f o;
                o.pos = UnityObjectToClipPos(v.vertex);
                o.color = v.color;
                o.uv = v.uv;
                o.grab = ComputeGrabScreenPos(o.pos);
                return o;
            }

            fixed4 frag (v2f i) : SV_Target
            {
                float2 place = i.uv * 2 - 1;

                // Way to the side on the screen, and pixels from the middle to the side
                float2 toSide = float2(ddx(place.y), ddy(place.y));
                float pixels = 1 / max(length(toSide), 0.0001);
                toSide *= pixels;

            #ifdef LENS
                float2 toRight = float2(ddx(place.x), ddy(place.x)) * pixels;
                float distance = length(place);
                float force = saturate(1 - distance);
                force *= force;
                float2 bend = (toRight * place.x + toSide * place.y) / max(distance, 0.0001) * force;
                float slope = -1;
            #else
                // The ripples open behind the ball like the ones of a boat, and each point of the trail calms down with its age
                float calm = (1 - i.uv.x) * (1 - i.uv.x) * smoothstep(0, 0.08, i.uv.x);
                float across = 1 - place.y * place.y;
                float force = calm * across * across;
                float slope = cos(TAU * (i.uv.x * _Ripples + abs(place.y) * 0.9 - _Time.y * _Speed));
                float2 bend = toSide * (slope * sign(place.y) * min(1, abs(place.y) * 4)) * force;
            #endif

                float2 offset = bend * (_Bend * pixels) * _HeavyWakeBackground_TexelSize.xy;
                float3 color = tex2D(_HeavyWakeBackground, i.grab.xy / i.grab.w + offset).rgb;
                color *= max(0, 1 + _Relief * slope * force);
                return fixed4(color, saturate(force * 12) * i.color.a);
            }
            ENDCG
        }
    }
}
