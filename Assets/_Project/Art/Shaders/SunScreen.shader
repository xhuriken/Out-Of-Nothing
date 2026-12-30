// The big moments of the Sun, over the whole screen: the circle of danger, the ignition and the explosion. See SunScreen.cs.
// The result is already multiplied by its alpha, so it can both light and hide the game. Places are in units of the world, from the Sun.
Shader "OutOfNothing/SunScreen"
{
    Properties
    {
        _Center ("Center", Vector) = (0, 0, 0, 0)
        _Radius ("Radius of the Sun", Float) = 2
        _Light ("Light", Color) = (1, 0.6, 0.1, 1)
        _Danger ("Circle of danger. x: radius, y: strength", Vector) = (14, 0, 0, 0)
        _Charge ("Charge", Range(0, 1)) = 0
        _Dark ("Dark", Range(0, 1)) = 0
        _Ignition ("Time since the ignition, under 0 without one", Float) = -1
        _Burst ("Time since the explosion, under 0 without one", Float) = -1
        _Flash ("Strength of the flashes", Range(0, 1)) = 1
    }
    SubShader
    {
        Tags { "Queue" = "Transparent" "RenderType" = "Transparent" "IgnoreProjector" = "True" }
        Cull Off
        ZWrite Off
        ZTest Always
        Blend One OneMinusSrcAlpha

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

            float4 _Center;
            float _Radius;
            float4 _Light;
            float4 _Danger;
            float _Charge;
            float _Dark;
            float _Ignition;
            float _Burst;
            float _Flash;

            v2f vert (appdata_base v)
            {
                v2f o;
                o.pos = UnityObjectToClipPos(v.vertex);
                o.place = mul(unity_ObjectToWorld, v.vertex).xy - _Center.xy;
                return o;
            }

            // Paints over what is already there. The result is multiplied by its alpha
            void Paint (inout float4 result, float3 color, float strength)
            {
                strength = saturate(strength);
                result = lerp(result, float4(GammaToLinearSpace(color), 1), strength);
            }

            void AddLight (inout float4 result, float3 color)
            {
                result.rgb += GammaToLinearSpace(saturate(color));
            }

            // Circles that fall into the Sun, faster and faster
            void ShowCharge (inout float4 result, float r, float pixel)
            {
                for (int i = 0; i < 3; i++)
                {
                    float fall = frac(_Charge * _Charge * 4.5 + i / 3.0);
                    float circle = lerp(20, _Radius, fall * fall * (3 - 2 * fall));
                    Paint(result, _Light.rgb, Stroke(r - circle, 0.06 + 0.18 * fall, pixel) * fall * _Charge * 0.8);
                }
            }

            void ShowIgnition (inout float4 result, float2 p, float r, float pixel)
            {
                float time = _Ignition;
                float2 direction = p / max(r, 0.001);
                float rays = 4 * pow(InkNoise(direction * 6 + 3), 5) + 4 * pow(InkNoise(direction * 13 + 9), 6);
                AddLight(result, lerp(_Light.rgb, 1, 0.6) * (rays * exp(-time * 2.6) * step(_Radius, r) * 1.2));

                // Three flat rings leave the edge of the Sun
                float left = exp(-time * 1.5);
                float grown = 1 - exp(-time * 1.15);
                float isOut = step(_Radius, r);
                Paint(result, 1, isOut * Stroke(r - _Radius - 48 * grown, 4 * left, pixel) * left * 1.6);
                Paint(result, float3(1, 0.72, 0.16), isOut * Stroke(r - _Radius - 34 * grown, 2.4 * left, pixel) * left * 1.5);
                Paint(result, float3(0.95, 0.28, 0.02), isOut * Stroke(r - _Radius - 24 * grown, 1.3 * left, pixel) * left * 1.4);
                Paint(result, 1, 1.25 * exp(-time * 7) * _Flash);
            }

            void ShowBurst (inout float4 result, float2 p, float r, float pixel)
            {
                float time = _Burst;
                float2 direction = p / max(r, 0.001);
                float size = _Danger.x * 1.15 * (1 - exp(-time * 1.8));
                float jagged = 0.28 * (InkNoise(direction * 5 + time) - 0.5);
                float outer = r - size * (1 + jagged * 0.25);
                float inside = Inside(outer, pixel);

                // Ink in fire, which goes away with the smoke
                float ink = Hard(Ink(p * (0.72 / (1 + time * 1.3)), 3, time * 0.03), 0.3 + time * 0.055);
                Paint(result, 0.01, inside * 0.75 * exp(-time * 0.8));
                Paint(result, lerp(float3(1, 0.42, 0.03), float3(0.45, 0.05, 0), smoothstep(0, 1.6, time)), ink * inside * exp(-time * 0.8) * step(r, size * 0.92));

                float width = 2.4 * exp(-time * 1.5);
                Paint(result, float3(0.36, 0.68, 1), Stroke(r - size * 0.55 * (1 + jagged), width * 0.35, pixel) * exp(-time * 0.8));
                Paint(result, float3(1, 0.62, 0.08), Stroke(r - size * 0.8 * (1 + jagged * 0.5), width * 0.55, pixel) * exp(-time * 0.7));
                Paint(result, 1, Stroke(outer, width, pixel) * exp(-time * 0.6));
                Paint(result, 1, exp(-time * 9) * _Flash);
            }

            float4 frag (v2f i) : SV_Target
            {
                float2 p = i.place;
                float r = length(p);
                float pixel = max(fwidth(p.x) * 1.3, 0.0001);
                float4 result = 0;

                if (_Danger.y > 0)
                {
                    float dashes = step(0.45, frac(atan2(p.y, p.x) / (2 * PI) * 72 + _Time.y * 0.15));
                    Paint(result, float3(0.35, 0.66, 1), Stroke(r - _Danger.x, max(0.12, pixel * 1.5), pixel) * dashes * _Danger.y * (0.65 + 0.35 * sin(_Time.y * 7)));
                }
                if (_Charge > 0) ShowCharge(result, r, pixel);
                if (_Dark > 0)
                {
                    Paint(result, 0, _Dark);
                    Paint(result, 1, Inside(r - 0.1 - 0.03 * sin(_Time.y * 40), pixel) * _Dark);
                }
                if (_Ignition >= 0) ShowIgnition(result, p, r, pixel);
                if (_Burst >= 0) ShowBurst(result, p, r, pixel);
                return result;
            }
            ENDCG
        }
    }
}
