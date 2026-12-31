// The black dust under the score: one pool for the number, the sign of the wish and the notice. It joins a round box around each of them,
// and frays all around into the same grains as the menus. PowderPool gives the boxes in the channels of the mesh.
Shader "OutOfNothing/UIPowderPool"
{
    Properties
    {
        [HideInInspector] _MainTex ("Sprite", 2D) = "white" {}
        _Flow ("Speed of the largest grains (units per second)", Float) = 6
    }
    SubShader
    {
        Tags { "Queue" = "Transparent" "RenderType" = "Transparent" "IgnoreProjector" = "True" }
        Cull Off
        ZWrite Off
        ZTest [unity_GUIZTestMode]
        Blend One OneMinusSrcAlpha

        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.0
            #include "UnityCG.cginc"

            static const float Corner = 34;
            static const float Blend = 46; // Two boxes that are nearer than this melt into each other
            static const float EdgeOpacity = 0.9;
            static const float CoreOpacity = 0.975; // A white wall can be under the text
            static const float2 Drift = float2(-0.83, -0.56); // Away from the corner of the screen

            // Light of the parts, from the color of the mesh, as in the dust of the menus
            static const float DustLight = 0.0016;
            static const float SmokeLight = 0.024;

            // The boxes of this pool. xy: center, zw: half size, negative for a closed one
            static float4 Number;
            static float4 Sign;
            static float4 Notice;
            static float Reach;

            float GetBox (float2 place, float4 box)
            {
                float round = clamp(min(box.z, box.w), 0, Corner);
                float2 corner = abs(place - box.xy) - box.zw + round;
                return length(max(corner, 0)) + min(max(corner.x, corner.y), 0) - round;
            }

            float Join (float one, float other)
            {
                float part = saturate(0.5 + 0.5 * (other - one) / Blend);
                return lerp(other, one, part) - Blend * part * (1 - part);
            }

            // How far a place is out of the pool. Its edge breathes slowly
            float GetClearness (float2 place)
            {
                float swell = sin(place.x * 0.031 + _Time.y * 0.37) + sin(place.y * 0.043 - place.x * 0.017 - _Time.y * 0.29);
                return Join(Join(GetBox(place, Number), GetBox(place, Sign)), GetBox(place, Notice)) + swell * Reach * 0.11;
            }

            #include "Powder.cginc"

            struct appdata
            {
                float4 vertex : POSITION;
                fixed4 color : COLOR;
                float4 shape : TEXCOORD0; // xy: place, z: length of the fraying
                float4 number : TEXCOORD1;
                float4 sign : TEXCOORD2;
                float4 notice : TEXCOORD3;
            };

            struct v2f
            {
                float4 pos : SV_POSITION;
                fixed4 color : COLOR;
                float3 shape : TEXCOORD0;
                float4 number : TEXCOORD1;
                float4 sign : TEXCOORD2;
                float4 notice : TEXCOORD3;
            };

            float _Flow;

            v2f vert (appdata v)
            {
                v2f o;
                o.pos = UnityObjectToClipPos(v.vertex);
                o.color = v.color;
                o.shape = v.shape.xyz;
                o.number = v.number;
                o.sign = v.sign;
                o.notice = v.notice;
                return o;
            }

            fixed4 frag (v2f i) : SV_Target
            {
                Number = i.number;
                Sign = i.sign;
                Notice = i.notice;
                Reach = i.shape.z;
                float2 place = i.shape.xy;
                float clearness = GetClearness(place);
                clip(Reach * 2.2 - clearness);

                float thick = AllGrains(place, Drift * (_Time.y * _Flow), Reach, 1, 7);
                float solid = 1 - smoothstep(-Reach * 0.62, Reach * 0.22, clearness);
                float alpha = smoothstep(0.03, 0.5, thick + solid * 1.2) * lerp(EdgeOpacity, CoreOpacity, solid) * i.color.a;

                float veins = Veins(GetScreenPlace(i.pos), _Time.y);
                float light = DustLight + SmokeLight * veins * veins * solid;
                return fixed4(i.color.rgb * (light * alpha), alpha);
            }
            ENDCG
        }
    }
}
