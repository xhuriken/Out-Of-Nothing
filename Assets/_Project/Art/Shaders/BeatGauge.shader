// The gauge of a machine: a round or rounded square line cut in four quarters, one for each beat of the measure.
// A dark track shows where the charge goes. The new charge and the one that was just paid are two lit parts, see BeatGauge.cs.
// It goes on a quad: the vertices give it the size of the line.
Shader "OutOfNothing/BeatGauge"
{
    Properties
    {
        _Color ("Color", Color) = (1, 0.92, 0, 1)
        _TrackLight ("Light of the empty track", Range(0, 1)) = 0.14
        [HideInInspector] _Line ("Half width, half height, corner, half thickness", Vector) = (0.8, 0.8, 0.2, 0.05)
        [HideInInspector] _Cut ("Half gap, shift to the center, half size of the quad", Vector) = (0.18, 0, 1, 1)
        [HideInInspector] _Lit ("Quarter of the start, end of the new charge, start of the old one", Vector) = (0, 4, 4, 0)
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
            #pragma multi_compile_instancing
            #include "UnityCG.cginc"

            struct appdata
            {
                float4 vertex : POSITION;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct v2f
            {
                float4 pos : SV_POSITION;
                float2 place : TEXCOORD0; // In the units of the machine, from its center
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            UNITY_INSTANCING_BUFFER_START(Props)
                UNITY_DEFINE_INSTANCED_PROP(fixed4, _Color)
                UNITY_DEFINE_INSTANCED_PROP(float4, _Line)
                UNITY_DEFINE_INSTANCED_PROP(float4, _Cut)
                UNITY_DEFINE_INSTANCED_PROP(float4, _Lit)
            UNITY_INSTANCING_BUFFER_END(Props)
            float _TrackLight;

            v2f vert (appdata v)
            {
                v2f o;
                UNITY_SETUP_INSTANCE_ID(v);
                UNITY_TRANSFER_INSTANCE_ID(v, o);
                o.place = v.vertex.xy * 2 * UNITY_ACCESS_INSTANCED_PROP(Props, _Cut).zw;
                o.pos = UnityObjectToClipPos(float4(o.place, v.vertex.z, 1));
                return o;
            }

            // Light of a part of the line with round ends. It gets thin when it is short, so it never pops in or out
            float GetLight (float2 onLine, float from, float to, float length_, float halfThickness, float pixel)
            {
                from = saturate(from) * length_;
                to = saturate(to) * length_;
                float radius = min(halfThickness, to - from);
                float beyond = max(max(from - onLine.x, onLine.x - to), 0);
                return saturate(0.5 + (radius - length(float2(beyond, onLine.y))) / pixel) * step(0.0001, to - from);
            }

            fixed4 frag (v2f i) : SV_Target
            {
                UNITY_SETUP_INSTANCE_ID(i);
                float4 shape = UNITY_ACCESS_INSTANCED_PROP(Props, _Line);
                float4 cut = UNITY_ACCESS_INSTANCED_PROP(Props, _Cut);
                float4 lit = UNITY_ACCESS_INSTANCED_PROP(Props, _Lit);
                float pixel = max(length(float2(ddx(i.place.x), ddy(i.place.x))), 0.0001);

                // The four quarters are the same one, turned over. x: way from the vertical axis along the line, y: distance to the line
                float corner = shape.z;
                float2 straight = shape.xy - corner;
                float total = straight.x + straight.y + corner * UNITY_HALF_PI;
                float2 place = abs(i.place) + cut.y;
                float2 bend = place - straight;
                float2 onLine;
                if (bend.x > 0 && bend.y > 0) onLine = float2(straight.x + atan2(bend.x, bend.y) * corner, length(bend) - corner);
                else if (bend.y >= bend.x) onLine = float2(place.x, bend.y - corner);
                else onLine = float2(total - place.y, bend.x - corner);

                // Clockwise from the top right: the odd quarters are read the other way
                bool isRight = i.place.x >= 0;
                bool isTop = i.place.y >= 0;
                float quarter = isRight ? (isTop ? 0 : 1) : (isTop ? 3 : 2);
                if (isRight != isTop) onLine.x = total - onLine.x;
                onLine.x -= cut.x;
                float part = total - 2 * cut.x;
                float rank = fmod(quarter - lit.x + 8, 4);

                float track = GetLight(onLine, 0, 1, part, shape.w, pixel);

                // The start can be in the middle of a quarter, while the machine is turned: this quarter holds the start and the end
                float turn = 4 - rank;
                float fresh = max(GetLight(onLine, 0, lit.y - rank, part, shape.w, pixel), GetLight(onLine, turn, lit.y + turn, part, shape.w, pixel));
                float old = max(GetLight(onLine, lit.z - rank, turn, part, shape.w, pixel), GetLight(onLine, lit.z + turn, 1, part, shape.w, pixel));

                // Opaque: only the edges are smooth, so what is under the line never changes its color
                fixed4 color = UNITY_ACCESS_INSTANCED_PROP(Props, _Color);
                color.rgb *= lerp(_TrackLight, 1, max(fresh, old));
                color.a *= track;
                return color;
            }
            ENDCG
        }
    }
}
