// A soft light inside the dust of the menus: it falls off from its center, and the veins of the smoke catch it. See PowderLight.cs.
Shader "OutOfNothing/UIPowderLight"
{
    Properties
    {
        [HideInInspector] _MainTex ("Sprite", 2D) = "white" {}
        _Stencil ("Mark of the dust under it", Float) = 1
        _StencilMask ("Bits of the mark, 0 to draw everywhere", Float) = 1
    }
    SubShader
    {
        Tags { "Queue" = "Transparent" "RenderType" = "Transparent" "IgnoreProjector" = "True" }
        Cull Off
        ZWrite Off
        ZTest [unity_GUIZTestMode]
        Blend One One

        Stencil
        {
            Ref [_Stencil]
            ReadMask [_StencilMask]
            Comp Equal
        }

        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.0
            #include "UnityCG.cginc"

            // It has no grains
            float GetClearness (float2 place) { return 0; }

            #include "Powder.cginc"

            struct appdata
            {
                float4 vertex : POSITION;
                fixed4 color : COLOR;
                float4 shape : TEXCOORD0; // xy: place from the center, zw: half size
                float2 light : TEXCOORD1; // x: strength, y: 1 when it breathes
            };

            struct v2f
            {
                float4 pos : SV_POSITION;
                fixed4 color : COLOR;
                float4 shape : TEXCOORD0;
                float2 light : TEXCOORD1;
            };

            v2f vert (appdata v)
            {
                v2f o;
                o.pos = UnityObjectToClipPos(v.vertex);
                o.color = v.color;
                o.shape = v.shape;
                o.light = v.light;
                return o;
            }

            fixed4 frag (v2f i) : SV_Target
            {
                float fall = saturate(1 - length(i.shape.xy / i.shape.zw));
                fall *= fall;
                float breath = lerp(1, 0.55 + 0.45 * sin(_Time.y * 2.1), i.light.y);
                float veins = Veins(GetScreenPlace(i.pos), _Time.y);
                return fixed4(i.color.rgb * (i.color.a * i.light.x * breath * fall * (0.05 + 0.22 * veins * veins)), 0);
            }
            ENDCG
        }
    }
}
