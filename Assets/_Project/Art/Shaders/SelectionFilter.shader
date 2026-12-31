// The sign of the filter of the Multi Selector: a ball and a machine between two corners of a selection.
// What the filter leaves out is gray and small. See SelectionFilterSign.cs.
Shader "OutOfNothing/SelectionFilter"
{
    Properties
    {
        [HideInInspector] _MainTex ("Sprite", 2D) = "white" {}
        _BallColor ("Ball", Color) = (1, 0.12, 0.08, 1)
        _MachineColor ("Machine", Color) = (0.1, 0.55, 1, 1)
        _OffColor ("Left out", Color) = (0.4, 0.4, 0.42, 1)
        _Balls ("Balls", Range(0, 1)) = 1
        _Machines ("Machines", Range(0, 1)) = 1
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

            struct v2f
            {
                float4 pos : SV_POSITION;
                fixed4 color : COLOR;
                float2 place : TEXCOORD0;
            };

            fixed4 _BallColor;
            fixed4 _MachineColor;
            fixed4 _OffColor;
            float _Balls;
            float _Machines;
            float _SelectionBeat;

            v2f vert(appdata_full v)
            {
                v2f o;
                o.pos = UnityObjectToClipPos(v.vertex);
                o.color = v.color;
                o.place = (v.texcoord.xy - 0.5) * 2.0;
                return o;
            }

            float Box(float2 place, float2 halfSize, float corner)
            {
                float2 q = abs(place) - halfSize + corner;
                return length(max(q, 0.0)) + min(max(q.x, q.y), 0.0) - corner;
            }

            // Puts a shape over the picture
            float4 Over(float4 picture, float3 color, float d, float pixel)
            {
                float part = saturate(0.5 - d / pixel);
                return float4(lerp(picture.rgb, color, part), max(picture.a, part));
            }

            fixed4 frag(v2f i) : SV_Target
            {
                float pixel = max(fwidth(i.place.x), 0.0001);
                float pulse = (1.0 - _SelectionBeat) * (1.0 - _SelectionBeat);
                float4 picture = float4(0, 0, 0, 0);

                // Two corners of a selection
                float frame = abs(Box(i.place, float2(0.86, 0.86), 0.24)) - 0.05;
                float cut = 0.46 - abs(i.place.x + i.place.y) * 0.5;
                picture = Over(picture, i.color.rgb, max(frame, cut), pixel);

                float2 toMachine = (i.place - float2(0.27, -0.24)) / (0.74 + 0.26 * _Machines + 0.04 * pulse * _Machines);
                float machine = Box(toMachine, float2(0.36, 0.36), 0.11);
                float3 machineColor = lerp(_OffColor.rgb, _MachineColor.rgb, _Machines);
                picture = Over(picture, 0.0, machine - 0.12, pixel);
                picture = Over(picture, machineColor, abs(machine) - 0.055, pixel);
                picture = Over(picture, machineColor, abs(length(toMachine) - 0.13) - 0.04, pixel);

                float2 toBall = (i.place - float2(-0.29, 0.27)) / (0.74 + 0.26 * _Balls + 0.04 * pulse * _Balls);
                float ball = length(toBall) - 0.31;
                float3 ballColor = lerp(_OffColor.rgb, _BallColor.rgb, _Balls);
                picture = Over(picture, 0.0, ball - 0.14, pixel);
                picture = Over(picture, ballColor, abs(ball) - 0.07, pixel);
                return fixed4(picture.rgb, picture.a * i.color.a);
            }
            ENDCG
        }
    }
}
