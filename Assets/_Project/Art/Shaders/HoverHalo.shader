// Around what the player would take now: a thin soft edge, two lights that run along it, and a mist that fades toward the middle. See HoverHint.cs.
Shader "OutOfNothing/HoverHalo"
{
    Properties
    {
        [PerRendererData] _Color ("Color", Color) = (0.74, 0.8, 1, 1)
        [PerRendererData] _Half ("Half size, then half of the quad", Vector) = (0.5, 0.5, 1, 1)
        [PerRendererData] _Corner ("Radius of the corners", Float) = 0.5
        [PerRendererData] _Amount ("How much it is there", Range(0, 1)) = 1
    }
    SubShader
    {
        Tags { "Queue" = "Transparent" "RenderType" = "Transparent" "IgnoreProjector" = "True" }
        Cull Off
        ZWrite Off
        Blend SrcAlpha One

        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.0
            #include "UnityCG.cginc"

            #define FULL_TURN 6.2831853
            #define LINE 0.012
            #define BIRTH_REACH 0.14

            struct v2f
            {
                float4 pos : SV_POSITION;
                float2 place : TEXCOORD0;
            };

            fixed4 _Color;
            float4 _Half;
            float _Corner;
            float _Amount;

            v2f vert(appdata_base v)
            {
                v2f o;
                o.pos = UnityObjectToClipPos(v.vertex);
                o.place = (v.texcoord.xy - 0.5) * 2.0 * _Half.zw;
                return o;
            }

            fixed4 frag(v2f i) : SV_Target
            {
                float pixel = max(fwidth(i.place.x) + fwidth(i.place.y), 0.0001) * 0.7;
                float left = (1.0 - _Amount) * (1.0 - _Amount);

                float corner = min(_Corner, min(_Half.x, _Half.y));
                float2 q = abs(i.place) - _Half.xy + corner;
                float d = length(max(q, 0.0)) + min(max(q.x, q.y), 0.0) - corner;

                // The edge breathes like a liquid, and closes on the object when it comes
                float angle = atan2(i.place.y, i.place.x);
                float size = min(_Half.x, _Half.y);
                d -= BIRTH_REACH * left + size * (0.006 * sin(angle * 3.0 + _Time.y * 1.7) + 0.004 * sin(angle * 5.0 - _Time.y * 1.1));

                // Two lights, one on each side, with a long tail
                float run = frac(angle / FULL_TURN * 2.0 - _Time.y * 0.28);
                float light = run * run * run * smoothstep(1.0, 0.94, run);

                float edge = saturate((max(LINE, pixel * 0.6) - abs(d)) / pixel + 0.5) * (0.3 + 0.7 * light);
                float glow = exp(-abs(d) * 20.0) * (0.05 + 0.15 * light);
                float mist = step(d, 0.0) * exp(d * 9.0) * 0.03;

                float alpha = (edge + glow + mist) * _Amount * 0.75;
                return fixed4(lerp(_Color.rgb, 1.0, 0.35 * light * edge), saturate(alpha));
            }
            ENDCG
        }
    }
}
