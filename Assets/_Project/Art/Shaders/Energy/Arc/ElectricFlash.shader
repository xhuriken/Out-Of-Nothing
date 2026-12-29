// Light of an electric burst: a glow and a thin ring that opens around it. One particle for each burst, see ElectricBursts.cs.
Shader "OutOfNothing/ElectricFlash"
{
    Properties
    {
        _Ring ("Light of the ring", Range(0, 2)) = 0.6
    }
    SubShader
    {
        Tags { "Queue" = "Transparent" "RenderType" = "Transparent" "IgnoreProjector" = "True" }
        Cull Off
        ZWrite Off
        Blend One One

        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"

            struct appdata
            {
                float4 vertex : POSITION;
                fixed4 color : COLOR; // a: force of the burst, down to 0 at the end of its life
                float2 uv : TEXCOORD0;
            };

            struct v2f
            {
                float4 pos : SV_POSITION;
                fixed4 color : COLOR;
                float2 place : TEXCOORD0; // From -1 to 1
            };

            float _Ring;

            v2f vert (appdata v)
            {
                v2f o;
                o.pos = UnityObjectToClipPos(v.vertex);
                o.color = v.color;
                o.place = v.uv * 2.0 - 1.0;
                return o;
            }

            fixed4 frag (v2f i) : SV_Target
            {
                float distance = length(i.place);
                float glow = pow(saturate(1.0 - distance), 3.0);
                float ring = saturate(1.0 - abs(distance - 0.88) / 0.1);
                return fixed4(i.color.rgb * i.color.a * (glow + ring * ring * i.color.a * _Ring), 0.0);
            }
            ENDCG
        }
    }
}
