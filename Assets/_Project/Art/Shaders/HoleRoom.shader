// The room of the black hole: a breath of light on the ground, soft on its edge, that fades toward the hole in slow ripples.
// It gets brighter when the hole lacks room. See BlackHolePush.cs.
Shader "OutOfNothing/HoleRoom"
{
    Properties
    {
        [PerRendererData] _Color ("Color", Color) = (0.62, 0.52, 1, 1)
        [PerRendererData] _Size ("Radius, half of the quad, scale of the view", Vector) = (4, 6, 1, 0)
        [PerRendererData] _Light ("Light", Range(0, 1)) = 0.3
        [PerRendererData] _Close ("How close the next push is", Range(0, 1)) = 0
    }
    SubShader
    {
        Tags { "Queue" = "Transparent" "RenderType" = "Transparent" "IgnoreProjector" = "True" }
        Cull Off
        ZWrite Off
        Blend SrcAlpha One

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
                float2 place : TEXCOORD0;
            };

            fixed4 _Color;
            float4 _Size;
            float _Light;
            float _Close;

            v2f vert(appdata_base v)
            {
                v2f o;
                o.pos = UnityObjectToClipPos(v.vertex);
                o.place = (v.texcoord.xy - 0.5) * 2.0 * _Size.y;
                return o;
            }

            fixed4 frag(v2f i) : SV_Target
            {
                float scale = _Size.z;
                float time = _Time.y;
                float r = length(i.place);
                float d = (r - _Size.x) / scale;
                if (d > 1.2) return 0;

                // The light flows along the edge: wide waves that cross each other, without any grain
                float angle = atan2(i.place.y, i.place.x);
                float flow = 0.5 + 0.25 * sin(angle * 2.0 + time * 0.31) + 0.25 * sin(angle * 3.0 - time * 0.23);
                d += 0.014 * sin(angle * 5.0 + time * 0.4) + 0.01 * sin(angle * 8.0 - time * 0.33);

                float width = lerp(0.07, 0.1, _Close);
                float edge = exp(-d * d / (width * width)) * (0.35 + 0.65 * flow);
                float halo = exp(-abs(d) * 5.0) * (0.3 + 0.7 * flow);

                // Inside, slow ripples go to the hole and die on the way
                float deep = max(-d, 0.0);
                float ripple = 0.5 + 0.5 * sin(deep * 7.0 - time * 1.1);
                float inside = exp(-deep / lerp(0.5, 0.85, _Close)) * (d < 0.0 ? 1.0 : exp(-d * d * 60.0)) * (0.65 + 0.35 * ripple);

                float alpha = (edge * 0.3 + halo * 0.1 + inside * 0.1) * _Light;

                // Without it, such a soft light would show its steps
                float grain = frac(52.9829189 * frac(dot(i.pos.xy, float2(0.06711056, 0.00583715)))) - 0.5;
                return fixed4(lerp(_Color.rgb, 1.0, 0.25 * edge * _Close), saturate(alpha + grain / 255.0 * step(0.002, alpha)));
            }
            ENDCG
        }
    }
}
