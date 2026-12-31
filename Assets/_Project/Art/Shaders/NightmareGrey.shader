// Takes the colors away from all that is behind it. See NightmareBall.cs.
Shader "OutOfNothing/NightmareGrey"
{
    Properties
    {
        [PerRendererData] _Strength ("Strength", Range(0, 1)) = 0
    }
    SubShader
    {
        Tags { "Queue" = "Transparent" "RenderType" = "Transparent" "IgnoreProjector" = "True" }
        GrabPass { "_NightmareBackground" }
        Cull Off
        ZWrite Off
        ZTest Always

        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"

            sampler2D _NightmareBackground;
            float _Strength;

            struct v2f
            {
                float4 pos : SV_POSITION;
                float4 grab : TEXCOORD0;
            };

            v2f vert(appdata_base v)
            {
                v2f o;
                o.pos = UnityObjectToClipPos(v.vertex);
                o.grab = ComputeGrabScreenPos(o.pos);
                return o;
            }

            float4 frag(v2f i) : SV_Target
            {
                float3 color = tex2Dproj(_NightmareBackground, i.grab).rgb;
                return float4(lerp(color, dot(color, float3(0.2126, 0.7152, 0.0722)), _Strength), 1);
            }
            ENDCG
        }
    }
}
