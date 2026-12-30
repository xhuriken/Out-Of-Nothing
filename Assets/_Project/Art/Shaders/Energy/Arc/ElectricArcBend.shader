// Bends what is behind an electric arc, like the hot air around it. It follows the same path as the arc: it is a second material on its mesh.
Shader "OutOfNothing/ElectricArcBend"
{
    Properties
    {
        // The path is the one of the arc: these three are the same as in its material
        _Drift ("How fast the path moves", Range(0, 4)) = 1
        _StrikeRate ("New paths per second", Range(0, 6)) = 0.9
        _Calm ("How much an arc moves while it waits for a spark, compared to a lit one", Range(0, 1)) = 0.35
        _Width ("Width, compared to the ribbon of the arc", Range(0.2, 4)) = 2.4
        _Bend ("How far it moves what is behind", Range(0, 0.5)) = 0.3
        _Gain ("Light it gives to what is behind", Range(0, 8)) = 2.5
    }
    SubShader
    {
        // Under the arc
        Tags { "Queue" = "Transparent-1" "RenderType" = "Transparent" "IgnoreProjector" = "True" }
        Cull Off
        ZWrite Off
        Blend SrcAlpha OneMinusSrcAlpha

        GrabPass { "_ArcBackground" }

        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.0
            #include "UnityCG.cginc"
            #include "ElectricArc.cginc"

            struct v2f
            {
                float4 pos : SV_POSITION;
                float4 grab : TEXCOORD0;
                float2 light : TEXCOORD1; // x: place across the ribbon (-1 to 1), y: strength of the arc
            };

            sampler2D _ArcBackground;
            float _Width;
            float _Bend;
            float _Gain;

            v2f vert (appdata v)
            {
                ArcPoint p = GetArcPoint(v, _Width);
                float side = sign(v.place.y);

                v2f o;
                o.pos = mul(UNITY_MATRIX_VP, float4(p.world, 0.0, 1.0));
                o.light = float2(side, v.color.a * p.lit * (1.0 - _Simplicity));

                // What is behind an edge of the ribbon comes from the other side of the arc
                o.grab = ComputeGrabScreenPos(mul(UNITY_MATRIX_VP, float4(p.world - p.normal * (side * _Bend * o.light.y), 0.0, 1.0)));
                return o;
            }

            fixed4 frag (v2f i) : SV_Target
            {
                float edge = 1.0 - i.light.x * i.light.x;
                float3 color = tex2Dproj(_ArcBackground, i.grab).rgb;

                // What is already bright keeps its light
                color += color * (_Gain * i.light.y / (1.0 + 12.0 * max(color.r, max(color.g, color.b))));
                return fixed4(color, edge * edge * i.light.y);
            }
            ENDCG
        }
    }
}
