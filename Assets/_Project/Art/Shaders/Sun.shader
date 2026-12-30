// The Sun, the opposite of the black hole: the same thin ring, the same black band and the same filaments, but full of light.
// Cold, it is black. The light starts from its heart and fills the disc. The ground makes its rays (see GroundWeight). One quad, see SunMachine.cs.
Shader "OutOfNothing/Sun"
{
    Properties
    {
        _Heat ("Heat", Range(0, 1)) = 0.54
        _Radius ("Radius (units)", Float) = 2.2
        _Reach ("Half of the quad (units)", Float) = 2.7
        _White ("White", Range(0, 1)) = 0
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

            float _Heat;
            float _Radius;
            float _Reach;
            float _White;

            v2f vert (appdata_base v)
            {
                v2f o;
                o.pos = UnityObjectToClipPos(v.vertex);
                o.place = (v.texcoord.xy * 2 - 1) * _Reach;
                return o;
            }

            fixed4 frag (v2f i) : SV_Target
            {
                float2 p = i.place;
                float time = _Time.y;
                float pixel = max(fwidth(p.x) * 1.3, 0.0001);
                float edge = length(p) - _Radius;

                // A black band around the ring, like the black hole
                float alpha = Inside(edge - 0.13, pixel);
                clip(alpha - 0.002);

                float d = length(p) / _Radius;
                float on = smoothstep(0.08, 0.4, _Heat);
                float3 light = GetHeatColor(_Heat);
                float3 bright = lerp(light, float3(1, 0.985, 0.93), 0.72);
                float3 deep = lerp(float3(0.62, 0.06, 0), float3(0.85, 0.24, 0), smoothstep(0.2, 0.5, _Heat));
                deep = lerp(deep, float3(0.05, 0.22, 0.95), smoothstep(0.72, 0.84, _Heat));

                // Flat layers of light, with edges of ink
                float scale = pow(_Radius, 0.45);
                float edgeInk = 0.1 * (Ink(p * 0.8 / scale, 5, time * 0.05 + 4) - 0.45);
                float filled = lerp(-0.2, 1.12, on);
                float core = (0.3 + 0.42 * smoothstep(0.35, 0.9, _Heat) + 0.02 * sin(time * 2.1)) * on;
                float isLight = Hard(edgeInk * 1.3 - d, -filled * 0.86);
                float3 color = 0.006;
                color = lerp(color, deep, Hard(edgeInk * 1.6 - d, -filled));
                color = lerp(color, light, isLight);
                color = lerp(color, lerp(light, bright, 0.55), Hard(edgeInk - d, -core - 0.13) * saturate(on * 8));
                color = lerp(color, bright, Hard(edgeInk - d, -core) * saturate(on * 8));

                // Filaments on the edge. In a cold Sun, they still glow
                float2 lace = Lace(p, _Radius, time * 0.04, lerp(0.5, 0.34, on));
                color = lerp(color, float3(0.01, 0.006, 0.004), lace.y * on);
                float3 ember = float3(0.75, 0.16, 0.02) * (0.65 + 0.35 * sin(time * 1.4));
                color = lerp(color, lerp(ember, lerp(deep, bright, 0.15), on), lace.x);

                // Thin lines that boil on the surface
                float boil = Ink(p * 0.7 / scale, 6, time * 0.035 + 9);
                float width = max(fwidth(boil), 0.003);
                float lines = saturate(1.3 - abs(boil - 0.37) / width) * step(width, 0.25);
                color = lerp(color, lerp(deep, light, 0.25), lines * 0.55 * isLight * smoothstep(core - 0.05, core + 0.2, d) * (1 - lace.y));

                color = lerp(color, 1, _White);
                color *= Inside(edge, pixel);
                float3 ring = lerp(float3(0.3, 0.27, 0.32), lerp(light, bright, 0.35), on);
                color = lerp(color, lerp(ring, 1, _White), Stroke(edge + 0.02, 0.085, pixel));
                return fixed4(GammaToLinearSpace(saturate(color)), alpha);
            }
            ENDCG
        }
    }
}
