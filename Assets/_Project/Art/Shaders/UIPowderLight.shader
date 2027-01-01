// A soft light inside the dust of the menus: it falls off from its center, leans to the pointer, and shows the smoke that the dust hides.
// It stays around the ball or the machine it lights: the inside is as clean as without it. See PowderLight.cs.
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
                float3 light : TEXCOORD1; // x: strength, y: how much it breathes, z: radius of the corners of the core
                float4 core : TEXCOORD2;  // What it goes around. xy: center from the center of the light, zw: half size, negative without a core
            };

            struct v2f
            {
                float4 pos : SV_POSITION;
                fixed4 color : COLOR;
                float4 shape : TEXCOORD0;
                float3 light : TEXCOORD1;
                float4 core : TEXCOORD2;
                float4 screen : TEXCOORD3;
            };

            float _StencilMask;

            v2f vert (appdata v)
            {
                v2f o;
                o.pos = UnityObjectToClipPos(v.vertex);
                o.color = v.color;
                o.shape = v.shape;
                o.light = v.light;
                o.core = v.core;
                o.screen = ComputeScreenPos(o.pos);
                return o;
            }

            fixed4 frag (v2f i) : SV_Target
            {
                // The same smoke as in the dust, seen closer
                float2 screenPlace = GetPlace(i.screen);
                float clear;
                float veins = Mist(Unblow(Part(screenPlace, clear), 1) * 1.7, _PowderClock.x * 1.2);

                // The smoke bends its edge, but never past the rectangle
                float2 place = i.shape.xy / i.shape.zw;
                float far = dot(place, place);
                float edge = saturate(1 - far) * saturate(1 - far * (1.25 - 0.6 * veins));

                // A heart that stays, and the smoke that catches the light around it
                float light = exp(-4 * far) * (0.05 + 0.08 * veins) + exp(-1.2 * far) * 0.2 * veins * veins;

                // The smoke leaves some room around what it lights
                float2 past = abs(i.shape.xy - i.core.xy) - i.core.zw + i.light.z;
                float toCore = length(max(past, 0)) + min(max(past.x, past.y), 0) - i.light.z;
                if (i.core.z > 0) light *= smoothstep(0, 0.6 * min(i.core.z, i.core.w), toCore);
                light *= edge * lerp(1, 0.62 + 0.38 * sin(_Time.y * 2.1), i.light.y);

                // Like the smoke, it stays out of the edges of the mist, but it can go nearer. The one that draws everywhere is not on it
                if (_StencilMask > 0) light *= smoothstep(0, max(_PowderRise.x * 2, 1), -ReadField(screenPlace).x) * _PowderMotes.w;
                return fixed4(i.color.rgb * (i.color.a * i.light.x * light), 0);
            }
            ENDCG
        }
    }
}
