// The laser: a round tank where its balls wait, then a barrel whose coils light up to the tip. It points to the right. One quad, see LaserMachine.cs.
Shader "OutOfNothing/Laser"
{
    Properties
    {
        _BallColor ("Color of the balls", Color) = (1, 0.5, 0.04, 1)
        _Count ("Balls in the tank", Range(0, 6)) = 5
        _Fire ("Fire", Range(0, 1)) = 1
        _Energy ("Energy", Range(0, 1)) = 1
        _IsFed ("Receives energy", Range(0, 1)) = 1
        _Ghost ("Only a gray shape", Range(0, 1)) = 0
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

            // Same numbers as in LaserMachine.cs: half of the quad, place of the tank
            #define REACH 3.1
            #define TANK 1.1

            // The quad is scaled so that this is the size of a real ball
            #define BALL 0.232

            static const float3 FRAME = float3(0.6, 0.62, 0.7);

            struct v2f
            {
                float4 pos : SV_POSITION;
                float2 place : TEXCOORD0;
            };

            float4 _BallColor;
            float _Count;
            float _Fire;
            float _Energy;
            float _IsFed;
            float _Ghost;

            v2f vert (appdata_base v)
            {
                v2f o;
                o.pos = UnityObjectToClipPos(v.vertex);
                o.place = (v.texcoord.xy * 2 - 1) * REACH;
                return o;
            }

            // Joins two shapes without a corner
            float SmoothMin (float a, float b, float k)
            {
                float h = saturate(0.5 + 0.5 * (b - a) / k);
                return lerp(b, a, h) - k * h * (1 - h);
            }

            fixed4 frag (v2f i) : SV_Target
            {
                float2 p = i.place;
                float time = _Time.y;
                float pixel = max(fwidth(p.x) * 1.3, 0.0001);

                // Outline: the tank, the barrel, its two fins and the lens
                float2 q = p + float2(TANK, 0);
                float r = length(q);
                float tank = r - 1;
                float halfWidth = lerp(0.46, 0.27, saturate((p.x + 0.1) / 2.6));
                float barrel = max(abs(p.y) - halfWidth, max(-p.x - 0.4, p.x - 2.45));
                float fins = max(abs(abs(p.y) - 0.5 + 0.22 * (p.x - 0.5)) - 0.16, abs(p.x - 0.62) - 0.34 + 0.9 * (abs(p.y) - 0.5));
                float body = min(SmoothMin(tank, barrel, 0.16), fins);
                float lens = abs(p.x - 2.62) * 0.9 + abs(p.y) * 0.62 - 0.34;
                float alpha = Inside(min(body, lens), pixel);
                clip(alpha - 0.002);

                // Coils: the charge runs to the tip
                float place = (p.x - 0.1) / 0.36;
                float coil = floor(place);
                float isCoil = step(0, coil) * step(coil, 5) * step(abs(p.y), halfWidth - 0.12);
                float run = max(0, 1 - 2 * abs(frac(time * 1.1 - coil * 0.14) - 0.5));
                float lit = _Fire * (0.35 + 0.65 * run * run);
                float3 color = lerp(float3(0.13, 0.13, 0.16), _BallColor.rgb * 1.15, lit) * (isCoil * Stroke((frac(place) - 0.5) * 0.36, 0.15, pixel));
                color += _BallColor.rgb * (_Fire * 0.35 * exp(-abs(p.y) * 9) * step(0, p.x));

                // Tank: energy around, then the balls that turn
                color *= smoothstep(-0.02, 0.05, tank);
                float angle = atan2(q.y, q.x);
                float dashes = step(frac(angle / (2 * PI) * 18 + time * 0.05), max(_Energy, 0.12) * 0.62);
                color += lerp(float3(0.5, 0.5, 0.5), float3(1, 0.9, 0), _IsFed) * (0.85 * Stroke(r - 0.8, 0.055, pixel) * dashes);
                for (int k = 0; k < 6; k++)
                {
                    float turn = k * PI / 3 + time * 0.5;
                    float ball = length(q - 0.47 * float2(cos(turn), sin(turn))) - BALL;
                    color += _BallColor.rgb * (Stroke(ball + 0.039, 0.077, pixel) * step(k + 0.5, _Count));
                }
                color += _BallColor.rgb * (_Fire * Inside(r - 0.17, pixel) * (0.85 + 0.25 * sin(time * 9)));
                color += FRAME * (0.5 * Stroke(r - 0.17, 0.05, pixel));

                color = lerp(color, FRAME * (0.8 + 0.2 * _Fire), Stroke(body + 0.055, 0.11, pixel));

                // Contacts around the tank: the arcs of the network land there. Yellow when the energy comes in
                float contactPlace = abs(frac(angle / (2 * PI) * 8 + 0.5) - 0.5) * 2 * PI / 8;
                float contact = max(abs(r - 0.93) - 0.07, contactPlace - 0.17) * step(0.35, abs(angle)) + 10 * step(abs(angle), 0.35);
                float3 contactColor = lerp(float3(0.3, 0.3, 0.33), float3(1, 0.9, 0), _IsFed);
                color *= 1 - Inside(contact - 0.045, pixel);
                color = lerp(color, contactColor, Inside(contact, pixel));
                color += float3(1, 0.9, 0) * (_IsFed * 0.22 * smoothstep(0.75, 0.9, r) * step(r, 1) * step(0.35, abs(angle)) * (0.6 + 0.4 * sin(time * 6 - angle * 3)));

                color = lerp(color, lerp(float3(0.16, 0.16, 0.2), lerp(_BallColor.rgb, 1, 0.55), _Fire), Inside(lens, pixel));
                color = lerp(color, FRAME, Stroke(lens + 0.03, 0.06, pixel) * (1 - 0.7 * _Fire));

                color = saturate(color);
                float gray = 0.62 * saturate(1.4 * max(color.r, max(color.g, color.b)));
                color = lerp(color, gray, _Ghost);
                alpha *= lerp(1, saturate(gray * 1.6), _Ghost);
                return fixed4(GammaToLinearSpace(color), alpha);
            }
            ENDCG
        }
    }
}
