// The shield: a piece of the Sun that got cold and hard. A crescent with a black heart and thin cracks. See ShieldMachine.cs.
// The cracks shine when it comes out of the Sun, and when the ray hits it.
Shader "OutOfNothing/Shield"
{
    Properties
    {
        _Shape ("x: radius of the arc, y: half of its angle, z: half of its thickness, w: half of the quad", Vector) = (3.4, 0.9, 0.4, 3.2)
        _Heat ("Heat", Range(0, 1)) = 0
        _Hit ("Hit by the ray", Range(0, 1)) = 0
        _Ghost ("Only yellow dashes, to show a place", Range(0, 1)) = 0
    }
    SubShader
    {
        Tags { "Queue" = "Transparent" "RenderType" = "Transparent" "IgnoreProjector" = "True" }
        Cull Off
        ZWrite Off
        Blend SrcAlpha OneMinusSrcAlpha

        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.0
            #include "UnityCG.cginc"
            #include "SunInk.hlsl"

            struct v2f
            {
                float4 pos : SV_POSITION;
                float2 place : TEXCOORD0;
            };

            float4 _Shape;
            float _Heat;
            float _Hit;
            float _Ghost;

            v2f vert (appdata_base v)
            {
                v2f o;
                o.pos = UnityObjectToClipPos(v.vertex);
                o.place = (v.texcoord.xy * 2 - 1) * _Shape.w;
                return o;
            }

            fixed4 frag (v2f i) : SV_Target
            {
                float2 p = i.place;
                float time = _Time.y;
                float pixel = max(fwidth(p.x) * 1.3, 0.0001);

                // Place along the arc, from -1 to 1, and across it. The middle of the crescent is the center of the object
                float2 q = p - float2(0, _Shape.x);
                float along = atan2(q.x, -q.y) / _Shape.y;
                float across = length(q) - _Shape.x;
                float wide = _Shape.z * saturate(1 - along * along) + 0.06;
                float edge = max(abs(across) - wide, (abs(along) - 1) * _Shape.x * _Shape.y - 0.02);
                float alpha = Inside(edge - 0.1, pixel);
                clip(alpha - 0.002);

                if (_Ghost > 0)
                {
                    float dashes = step(0.4, frac(along * 7 - time * 0.8 * sign(across)));
                    return fixed4(GammaToLinearSpace(float3(1, 0.85, 0.1)), Stroke(edge + 0.02, 0.1, pixel) * dashes * _Ghost);
                }

                float2 stone = float2(along * 3.1, across);
                float cracks = Ink(stone, 5, 2 + time * 0.01);
                float lines = saturate(1.6 - abs(cracks - 0.42) / max(fwidth(cracks), 0.003));
                float glow = saturate(_Heat + _Hit * (0.75 + 0.25 * sin(time * 30)));
                float3 hot = GetHeatColor(0.3 + 0.38 * glow);

                float3 color = lerp(0.012, hot * 0.85, smoothstep(0.35, 1, _Heat) * Hard(cracks, 0.3));
                color = lerp(color, lerp(float3(0.62, 0.5, 0.44), lerp(hot, 1, 0.35 * glow), glow), lines * (0.45 + 0.55 * glow));

                // The face that takes the ray is brighter
                float face = Stroke(across - wide + 0.12, 0.05, pixel) * step(abs(along), 0.86);
                color = lerp(color, lerp(float3(0.42, 0.36, 0.34), float3(1, 0.95, 0.8), glow), face);
                color *= Inside(edge, pixel);
                float3 ring = lerp(float3(0.76, 0.66, 0.58), lerp(hot, 1, 0.4), glow);
                color = lerp(color, ring, Stroke(edge + 0.05, 0.12, pixel));
                return fixed4(GammaToLinearSpace(saturate(color)), alpha);
            }
            ENDCG
        }
    }
}
