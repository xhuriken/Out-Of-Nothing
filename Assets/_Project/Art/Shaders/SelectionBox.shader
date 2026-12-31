// The box of the Multi Selector: a thick dashed outline that turns, strong corners, and a field of dots inside.
// Waves leave the corner where the player started, and the dots beat with the music. See SelectionBoxLook.cs.
Shader "OutOfNothing/SelectionBox"
{
    Properties
    {
        [HideInInspector] _MainTex ("Sprite", 2D) = "white" {}
        _Size ("Size, in pixels of the reference screen", Vector) = (400, 300, 0, 0)
        _Start ("First corner: 1 for right and top", Vector) = (0, 0, 0, 0)
        _Shown ("Part that shows", Range(0, 1)) = 1
    }
    SubShader
    {
        Tags { "Queue" = "Transparent" "RenderType" = "Transparent" "IgnoreProjector" = "True" }
        Cull Off
        ZWrite Off
        ZTest [unity_GUIZTestMode]
        Blend SrcAlpha OneMinusSrcAlpha

        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.0
            #include "UnityCG.cginc"

            #define CORNER 22.0
            #define LINE 2.5
            #define STRONG_LINE 4.5
            #define STRONG_LENGTH 34.0
            #define DASH 36.0
            #define GRID 26.0

            struct v2f
            {
                float4 pos : SV_POSITION;
                fixed4 color : COLOR;
                float2 uv : TEXCOORD0;
            };

            float4 _Size;
            float4 _Start;
            float _Shown;
            float _SelectionBeat;

            v2f vert(appdata_full v)
            {
                v2f o;
                o.pos = UnityObjectToClipPos(v.vertex);
                o.color = v.color;
                o.uv = v.texcoord.xy;
                return o;
            }

            // 1 inside a shape, 0 outside, with a soft edge of one pixel
            float Cover(float d)
            {
                return saturate(0.5 - d);
            }

            fixed4 frag(v2f i) : SV_Target
            {
                float2 size = max(_Size.xy, 1.0);
                float2 place = (i.uv - 0.5) * size;
                float2 middle = size * 0.5 - STRONG_LINE - 1.0;
                float corner = min(CORNER, min(middle.x, middle.y));
                float2 q = abs(place) - middle + corner;
                float d = length(max(q, 0.0)) + min(max(q.x, q.y), 0.0) - corner;
                float pulse = (1.0 - _SelectionBeat) * (1.0 - _SelectionBeat);

                // The outline turns clockwise
                float2 toEdge = middle - abs(place);
                float along = toEdge.x < toEdge.y ? -place.y * sign(place.x) : place.x * sign(place.y);
                float dash = abs(frac((along - _Time.y * 46.0) / DASH) - 0.5) * DASH;
                float dashes = Cover(dash - DASH * 0.31);
                float isCorner = Cover(max(toEdge.x, toEdge.y) - STRONG_LENGTH - 6.0 * pulse);
                float edge = lerp(Cover(abs(d) - LINE) * dashes, Cover(abs(d) - STRONG_LINE), isCorner);

                // The dots stay in place while the box grows: they start from its first corner
                float2 fromStart = place - (_Start.xy - 0.5) * size;
                float far = length(fromStart);
                float wave = 0.5 + 0.5 * sin(far * 0.022 - _Time.y * 4.5);
                wave = wave * wave * wave;
                float nearEdge = saturate(1.0 + d / 90.0);
                float radius = 1.1 + 2.6 * wave + 2.2 * nearEdge * nearEdge + 1.2 * pulse;
                float2 cell = (frac(fromStart / GRID) - 0.5) * GRID;
                float dots = Cover(length(cell) - radius);

                float inside = Cover(d);
                float alpha = inside * (0.05 + 0.14 * nearEdge * nearEdge * nearEdge);
                alpha = max(alpha, inside * dots * (0.22 + 0.4 * wave));
                alpha = max(alpha, edge);
                float3 color = lerp(i.color.rgb, 1.0, 0.45 * wave * dots * inside * (1.0 - edge));
                return fixed4(color, alpha * i.color.a * _Shown);
            }
            ENDCG
        }
    }
}
