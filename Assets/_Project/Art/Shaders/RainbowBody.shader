// The Rainbow Hole when it feels something: the same black body with its threads, but its edge can have spikes, petals or a drop, and its own color. See RainbowMood.cs.
Shader "OutOfNothing/RainbowBody"
{
    Properties
    {
        _Center ("xy: place, z: radius", Vector) = (0, 0, 1, 0)
        _Color ("Color", Color) = (1, 0, 0, 1)
        _Shape ("x: waves, y: their height, z: turn, w: 0 for petals, 1 for spikes", Vector) = (5, 0, 0, 0)
        _Lean ("xy: way, z: how far a drop goes there, w: how flat", Vector) = (0, -1, 0, 0)
        _Show ("x: how much it shows, y: 1 for every color at once, z: brightness", Vector) = (0, 0, 1, 0)
    }
    SubShader
    {
        Tags { "Queue" = "Transparent" "RenderType" = "Transparent" "IgnoreProjector" = "True" }
        Cull Off
        ZWrite Off
        ZTest Always
        Blend One OneMinusSrcAlpha

        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.0
            #include "UnityCG.cginc"
            #include "SunInk.hlsl"

            struct v2f
            {
                float4 pos : SV_POSITION;
                float2 place : TEXCOORD0;
            };

            float4 _Center;
            float4 _Color;
            float4 _Shape;
            float4 _Lean;
            float4 _Show;

            v2f vert (appdata_base v)
            {
                v2f o;
                o.pos = UnityObjectToClipPos(v.vertex);
                o.place = (mul(unity_ObjectToWorld, v.vertex).xy - _Center.xy) / _Center.z;
                return o;
            }

            // Radius of the edge in a direction, 1 for a round body
            float Edge (float angle)
            {
                float wave = angle * _Shape.x + _Shape.z;
                float petal = sin(wave);
                float spike = abs(frac(wave / 6.2831853) * 2 - 1);
                spike = spike * spike * spike * 2.4 - 0.5;
                float2 way = float2(cos(angle), sin(angle));
                float along = dot(way, _Lean.xy);
                float drop = pow(saturate(along), 5) * _Lean.z;
                return 1 + _Shape.y * lerp(petal, spike, _Shape.w) + drop - _Lean.w * (along * along * 2 - 1);
            }

            float3 Hue (float h)
            {
                return saturate(abs(frac(h + float3(0, 0.6667, 0.3333)) * 6 - 3) - 1);
            }

            fixed4 frag (v2f i) : SV_Target
            {
                float l = length(i.place);
                float angle = atan2(i.place.y, i.place.x);
                float edge = Edge(angle);
                float slope = (Edge(angle + 0.02) - edge) / (0.02 * max(edge, 0.1));
                float gap = (l - edge) / sqrt(1 + slope * slope);
                float pixel = max(fwidth(l), 0.0005);

                float3 color = lerp(_Color.rgb, Hue(angle / 6.2831853 + _Time.y * 0.35), _Show.y) * _Show.z;
                float inside = Inside(gap, pixel);
                float2 lace = Lace(i.place / edge * 1.1, 1.1, _Time.y * 0.05, 0.9);
                float3 light = color * inside * (lace.x + lace.y * 0.06 + lerp(0.5, 0.2, _Shape.w) * smoothstep(-0.16, 0, gap));
                light += color * Stroke(gap + 0.03, 0.06, pixel);
                light += color * lerp(0.3, 0.14, _Shape.w) * exp(-max(gap, 0) * 11) * (1 - inside);
                return fixed4(saturate(light), inside) * _Show.x;
            }
            ENDCG
        }
    }
}
