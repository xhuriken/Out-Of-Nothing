// Around a selected object: four thick arcs that turn, a thin line, and a light that sweeps the inside. It follows the shape of the object.
// It closes on the object when it appears. See SelectionHighlight.cs.
Shader "OutOfNothing/SelectionHalo"
{
    Properties
    {
        _Color ("Color", Color) = (1, 0.92, 0.016, 1)
        [PerRendererData] _Half ("Half size, then half of the quad", Vector) = (0.5, 0.5, 1, 1)
        [PerRendererData] _Corner ("Radius of the corners", Float) = 0.5
        [PerRendererData] _Birth ("Time it appeared", Float) = -10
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

            #define FULL_TURN 6.2831853
            #define LINE 0.045
            #define THIN_LINE 0.012
            #define THIN_GAP 0.11
            #define BIRTH_DURATION 0.28
            #define BIRTH_REACH 0.3

            struct v2f
            {
                float4 pos : SV_POSITION;
                float2 place : TEXCOORD0;
            };

            fixed4 _Color;
            float4 _Half;
            float _Corner;
            float _Birth;
            float _SelectionBeat;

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
                float born = saturate((_Time.y - _Birth) / BIRTH_DURATION);
                float left = (1.0 - born) * (1.0 - born);
                float pulse = (1.0 - _SelectionBeat) * (1.0 - _SelectionBeat);

                float corner = min(_Corner, min(_Half.x, _Half.y));
                float2 q = abs(i.place) - _Half.xy + corner;
                float body = length(max(q, 0.0)) + min(max(q.x, q.y), 0.0) - corner;
                float d = body - BIRTH_REACH * left - 0.03 * pulse;

                // Four arcs, with round enough ends
                float turn = frac(atan2(i.place.x, i.place.y) / FULL_TURN + 1.0) * 4.0 + _Time.y * 0.35 + left;
                float arc = abs(frac(turn) - 0.5);
                float arcs = saturate((0.33 - arc) * 40.0);
                float thick = LINE * (1.0 + 0.35 * pulse);
                float edge = saturate((thick - abs(d)) / pixel + 0.5) * arcs;
                float thin = saturate((THIN_LINE - abs(d - THIN_GAP)) / pixel + 0.5) * 0.55;
                float glow = 0.3 * exp(-abs(d) * 16.0);

                // A light goes through the object from time to time
                float sweep = frac((i.place.x + i.place.y) * 0.22 - _Time.y * 0.45);
                float light = 0.2 * smoothstep(0.86, 0.95, sweep) * smoothstep(1.0, 0.95, sweep) * step(body, 0.0) + 0.05 * step(body, 0.0);

                float alpha = max(max(edge, thin), max(glow, light)) * born;
                float3 color = lerp(_Color.rgb, 1.0, 0.5 * left + 0.3 * edge * pulse);
                return fixed4(color, alpha * _Color.a);
            }
            ENDCG
        }
    }
}
