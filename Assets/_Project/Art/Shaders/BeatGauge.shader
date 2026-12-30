// The gauge of a machine: a round or rounded square line cut in bars, one for each spark of the price. There are four beats in the measure:
// the larger spaces are on them, and hold the pearls. See BeatGauge.cs.
// A dark track shows where the charge goes. The new charge and the one that was just paid are two lit parts.
// The same quad draws the two other signs: the white mark that goes around in one measure, and the yellow heart of a strike.
// It goes on a quad: the vertices give it the size of the line.
Shader "OutOfNothing/BeatGauge"
{
    Properties
    {
        _Color ("Color", Color) = (1, 0.92, 0, 1)
        _TrackLight ("Light of the empty track", Range(0, 1)) = 0.14
        _SparkLight ("Light of the empty track when a spark comes", Range(0, 1)) = 0.4
        [HideInInspector] _Line ("Half width, half height, corner, half thickness", Vector) = (0.8, 0.8, 0.2, 0.05)
        [HideInInspector] _Cut ("Half space on a beat, shift to the center, half size of the quad", Vector) = (0.18, 0, 1, 1)
        [HideInInspector] _Bars ("Bars between two spaces, quarters between two spaces, spark that comes", Vector) = (1, 1, 0, 0)
        [HideInInspector] _Lit ("Quarter of the start, bars of the new charge, bars the old one has left", Vector) = (0, 4, 4, 0)
        [HideInInspector] _Mark ("Place, radius and light of the white mark", Vector) = (0, 0, 0, 0)
        [HideInInspector] _Heart ("Place, radius and light of the heart", Vector) = (0, 0, 0, 0)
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
            #pragma multi_compile_instancing
            #include "UnityCG.cginc"

            // A short bar keeps square ends, or it would be a dot
            static const float MaxRounding = 0.7;

            // Part of a bar that the gap around it takes at most
            static const float MaxGap = 0.16;

            // Size of the hole the white mark makes in the line
            static const float MarkHole = 1.65;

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
                UNITY_DEFINE_INSTANCED_PROP(float4, _Bars)
                UNITY_DEFINE_INSTANCED_PROP(float4, _Lit)
                UNITY_DEFINE_INSTANCED_PROP(float4, _Mark)
                UNITY_DEFINE_INSTANCED_PROP(float4, _Heart)
            UNITY_INSTANCING_BUFFER_END(Props)
            float _TrackLight;
            float _SparkLight;

            v2f vert (appdata v)
            {
                v2f o;
                UNITY_SETUP_INSTANCE_ID(v);
                UNITY_TRANSFER_INSTANCE_ID(v, o);
                o.place = v.vertex.xy * 2 * UNITY_ACCESS_INSTANCED_PROP(Props, _Cut).zw;
                o.pos = UnityObjectToClipPos(float4(o.place, v.vertex.z, 1));
                return o;
            }

            // A bar of the line, from one place on it to another. It fades when it is shorter than a pixel, so it never pops in or out
            float GetBar (float2 onLine, float start, float end, float halfThickness, float pixel)
            {
                float2 halfSize = float2((end - start) * 0.5, halfThickness);
                float rounding = min(halfThickness, halfSize.x * MaxRounding);
                float2 side = abs(onLine - float2((start + end) * 0.5, 0)) - halfSize + rounding;
                float beyond = length(max(side, 0)) + min(max(side.x, side.y), 0) - rounding;
                return saturate(0.5 - beyond / pixel) * saturate((end - start) / pixel);
            }

            float GetDisc (float2 fromCenter, float radius, float pixel)
            {
                return saturate(0.5 + (radius - length(fromCenter)) / pixel) * saturate(radius / pixel);
            }

            fixed4 frag (v2f i) : SV_Target
            {
                UNITY_SETUP_INSTANCE_ID(i);
                float4 shape = UNITY_ACCESS_INSTANCED_PROP(Props, _Line);
                float4 cut = UNITY_ACCESS_INSTANCED_PROP(Props, _Cut);
                float4 bars = UNITY_ACCESS_INSTANCED_PROP(Props, _Bars);
                float4 lit = UNITY_ACCESS_INSTANCED_PROP(Props, _Lit);
                float4 mark = UNITY_ACCESS_INSTANCED_PROP(Props, _Mark);
                float4 heart = UNITY_ACCESS_INSTANCED_PROP(Props, _Heart);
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

                // In quarters, from the start of the charge: the spaces and the bars turn with it
                float way = fmod(quarter + onLine.x / total - lit.x + 8, 4);
                float stretch = floor(way / bars.y);

                // The bars share what shows of the line between two spaces. The gap between them is as wide as the line, or thinner when they are short
                float visible = bars.y * total - 2 * cut.x + 2 * shape.w;
                float halfGap = min(shape.w, MaxGap * visible / bars.x);
                float size = (visible + 2 * halfGap) / bars.x;
                onLine.x = (way - stretch * bars.y) * total - cut.x + shape.w + halfGap;
                float rank = clamp(floor(onLine.x / size), 0, bars.x - 1);
                onLine.x -= rank * size;
                rank += stretch * bars.x;

                // A bar of the new charge lights up as a whole. The old charge is swept away along the line
                float track = GetBar(onLine, halfGap, size - halfGap, shape.w, pixel);
                float fresh = saturate(lit.y - rank);
                float old = GetBar(onLine, halfGap + saturate(lit.z - rank) * (size - 2 * halfGap), size - halfGap, shape.w, pixel);
                float light = lerp(lerp(_TrackLight, _SparkLight, bars.z), 1, max(fresh, old));

                float white = GetDisc(i.place - mark.xy, mark.z, pixel);
                track *= 1 - GetDisc(i.place - mark.xy, mark.z * MarkHole, pixel);
                float yellow = GetDisc(i.place - heart.xy, heart.z, pixel) * (1 - track);

                // Opaque: only the edges are smooth, so what is under never changes the colors
                fixed4 color = UNITY_ACCESS_INSTANCED_PROP(Props, _Color);
                float3 shown = color.rgb * (light * track + lerp(_TrackLight, 1, heart.w) * yellow);
                shown = lerp(shown, mark.www, white);
                return fixed4(shown, max(track + yellow, white)) * color.a;
            }
            ENDCG
        }
    }
}
