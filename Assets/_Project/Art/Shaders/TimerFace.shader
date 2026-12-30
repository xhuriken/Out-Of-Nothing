// The inside of a blue ball on a machine: a disc cut in equal parts, one for each measure of the timer.
// The parts fill clockwise from the top. See BeatPearl.cs.
Shader "OutOfNothing/TimerFace"
{
    Properties
    {
        _Color ("Full parts", Color) = (0.29, 0.64, 1, 1)
        _EmptyColor ("Empty parts", Color) = (0.05, 0.17, 0.32, 1)
        _Parts ("Number of parts", Float) = 2
        _Fill ("Part of the disc that is full", Range(0, 1)) = 0.5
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

            // For a disc of radius 1. The quad is a bit larger, for the soft edge
            #define REACH 1.1
            #define HALF_CUT 0.08

            struct v2f
            {
                float4 pos : SV_POSITION;
                float2 place : TEXCOORD0;
            };

            fixed4 _Color;
            fixed4 _EmptyColor;
            float _Parts;
            float _Fill;

            v2f vert(appdata_base v)
            {
                v2f o;
                o.pos = UnityObjectToClipPos(v.vertex);
                o.place = (v.texcoord.xy - 0.5) * 2.0 * REACH;
                return o;
            }

            fixed4 frag(v2f i) : SV_Target
            {
                float radius = length(i.place);
                float pixel = max(fwidth(i.place.x), 0.0001);

                // From 0 to 1, clockwise from the top
                float turn = frac(atan2(i.place.x, i.place.y) / FULL_TURN + 1.0);

                // Distance to the line between two parts
                float part = frac(turn * _Parts);
                float angle = min(part, 1.0 - part) / _Parts * FULL_TURN;
                float toCut = radius * sin(min(angle, FULL_TURN / 4.0));

                float shown = saturate((1.0 - radius) / pixel + 0.5) * saturate((toCut - HALF_CUT) / pixel + 0.5);
                float full = saturate((_Fill - turn) * FULL_TURN * radius / pixel + 0.5);
                fixed4 color = lerp(_EmptyColor, _Color, full);
                color.a = shown;
                return color;
            }
            ENDCG
        }
    }
}
