// A soft light inside the dust of the menus: it falls off from its center, leans to the pointer, and the veins of the smoke catch it. See PowderLight.cs.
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
                float2 light : TEXCOORD1; // x: strength, y: how much it breathes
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
                // The light shows finer veins than the ones of the dust: it is close to them
                float clear;
                float veins = Fold(Part(GetScreenPlace(i.pos), clear) * 0.0085, _Time.y * 1.2, 4);

                // The smoke bends its edge, but never past the rectangle
                float2 place = i.shape.xy / i.shape.zw;
                float far = dot(place, place);
                float edge = saturate(1 - far) * saturate(1 - far * (1.25 - 0.6 * veins));

                // A heart that stays, and the smoke that catches the light around it
                float light = exp(-4 * far) * (0.08 + 0.07 * veins) + exp(-1.2 * far) * 0.17 * veins * veins;
                light *= edge * lerp(1, 0.62 + 0.38 * sin(_Time.y * 2.1), i.light.y);
                return fixed4(i.color.rgb * (i.color.a * i.light.x * light), 0);
            }
            ENDCG
        }
    }
}
