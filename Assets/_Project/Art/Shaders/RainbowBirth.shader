// The birth of the Rainbow Hole, over the whole view: the colors that push through the cracks, the seven parts of the circle that the clicks open,
// the white point, then the seven rings and the rays. It also darkens the rest, and lights the side of the black hole that faces her. See RainbowBirth.cs.
// What shines is added, what is dark covers: the result is already multiplied by its alpha.
Shader "OutOfNothing/RainbowBirth"
{
    Properties
    {
        _Her ("Her. xy: place, z: radius of the circle, w: radius of the hole, 0 before it opens", Vector) = (0, 0, 1.28, 0)
        _Hole ("The black hole. xy: place, z: radius, w: how much it feels her", Vector) = (0, 0, 1, 0)
        _Push ("x: parts open, of 7, y: how hard it pushes, z: white point, w: dark", Vector) = (0, 0, 0, 0)
        _Burst ("x: time since the burst or -1, y: rays, z: rings inside her, w: white flash", Vector) = (-1, 0, 0, 0)
        _Click ("x: part that just opened, y: time since, or -1", Vector) = (0, -1, 0, 0)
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

            #define TURN 6.2831853

            struct v2f
            {
                float4 pos : SV_POSITION;
                float2 world : TEXCOORD0;
            };

            float4 _Her;
            float4 _Hole;
            float4 _Push;
            float4 _Burst;
            float4 _Click;

            v2f vert (appdata_base v)
            {
                v2f o;
                o.pos = UnityObjectToClipPos(v.vertex);
                o.world = mul(unity_ObjectToWorld, v.vertex).xy;
                return o;
            }

            float3 Hue (float h)
            {
                return saturate(abs(frac(h + float3(0, 0.6667, 0.3333)) * 6 - 3) - 1);
            }

            static const float3 Parts[7] =
            {
                float3(1, 0.04, 0.04), float3(1, 0.3, 0.02), float3(1, 0.82, 0.03), float3(0.03, 0.85, 0.1), float3(0.02, 0.5, 1), float3(0.08, 0.1, 1), float3(0.5, 0.06, 1)
            };

            fixed4 frag (v2f i) : SV_Target
            {
                float2 d = i.world - _Her.xy;
                float l = length(d);
                float a = atan2(d.y, d.x);
                float pixel = fwidth(l);
                float open = _Push.x;
                float push = _Push.y;
                float big = _Her.z;
                float hole = _Her.w;
                float3 light = 0;

                // Clockwise from the top, in sevenths
                float turn = frac(0.25 - a / TURN) * 7;
                int part = (int)clamp(floor(turn), 0, 6);

                if (hole <= 0 && push > 0)
                {
                    float done = open / 7;
                    float reach = (0.85 + done * 0.7) * (1 + 0.12 * push);
                    float cracks = InkNoise(d * 1.7 + 3 + InkNoise(d * 3.1) * 0.5);
                    float thinCracks = InkNoise(d * 3.9 + 11);
                    float seam = smoothstep(0.05, 0, abs(cracks - 0.5)) + 0.55 * smoothstep(0.045, 0, abs(thinCracks - 0.5));
                    float near = smoothstep(reach * 1.15, reach * 0.25, l) * big / 1.28;
                    float3 color = lerp(Parts[part], 1, 0.12);
                    light += color * seam * near * (0.3 + 0.7 * push + done * 0.9);
                    light += color * near * near * (0.03 + 0.05 * push + done * 0.16);
                }

                if (hole <= 0 && open > 0)
                {
                    float along = frac(turn);
                    float rough = (InkNoise(float2(turn * 5.7, _Time.y * 1.4)) - 0.5) * 0.14;
                    float edge = abs(l - big + rough);
                    float on = saturate(open - part);
                    float ends = smoothstep(0, 0.05, along) * smoothstep(1, 0.95, along) * step(along, on * 1.02);
                    light += Parts[part] * on * ends * (smoothstep(0.075, 0.02, edge) * 1.3 + 0.45 * exp(-edge * 5));
                }

                // The ring that leaves with each click
                if (_Click.y >= 0)
                {
                    float age = saturate(_Click.y / 0.6);
                    float gap = abs(l - 1.3 - age * 1.7);
                    light += Parts[(int)_Click.x] * (smoothstep(0.04 * (1 - age) + pixel, 0, gap) + 0.15 * exp(-gap * 6)) * (1 - age) * 0.8;
                }

                if (_Burst.x >= 0)
                {
                    for (int n = 0; n < 7; n++)
                    {
                        float radius = (_Burst.x - n * 0.1) * 10.5;
                        if (radius <= 0) continue;
                        float gap = abs(l - radius);
                        float width = 0.05 + radius * 0.006;
                        light += Parts[n] * (exp(-gap * gap / (width * width)) * 1.5 + exp(-gap * 3.2) * 0.16) * exp(-radius * 0.07);
                    }
                }

                if (_Burst.y > 0)
                {
                    float3 rays = 0;
                    for (int n = 0; n < 14; n++)
                    {
                        float angle = n / 14.0 * TURN + (n % 2 == 0 ? 1 : -0.7) * _Time.y * 0.35 + n * 0.37;
                        float side = abs(frac((a - angle) / TURN + 0.5) - 0.5) * TURN;
                        float width = 0.011 + 0.007 * sin(n * 4.1);
                        rays += Parts[n % 7] * (exp(-side * side / (width * width)) * 0.85 + exp(-side * 26) * 0.16);
                    }
                    light += rays * _Burst.y * smoothstep(hole * 0.95, hole + 0.6, l) * exp(-l * 0.07);
                }

                // Seven circles still turn inside her
                if (_Burst.z > 0.01 && l < hole)
                {
                    for (int n = 0; n < 7; n++) light += Parts[n] * _Burst.z * 0.5 * smoothstep(0.05, 0, abs(l - hole * frac(n / 7.0 + _Time.y * 0.5)));
                }

                // The black hole feels her: the side that faces her takes her colors, and threads reach for her
                if (_Hole.w > 0)
                {
                    float2 b = i.world - _Hole.xy;
                    float r = length(b);
                    float2 way = normalize(_Her.xy - _Hole.xy);
                    float side = saturate(0.5 + 0.5 * dot(b / max(r, 0.001), way));
                    float angle = atan2(b.y, b.x);
                    float edge = abs(r - _Hole.z);
                    float3 color = Hue(angle / TURN + _Time.y * 0.2);
                    light += color * _Hole.w * side * side * (smoothstep(0.07, 0.02, edge) + 0.35 * exp(-edge * 5));
                    float far = (r - _Hole.z) / (1.2 + 3.2 * pow(side, 6));
                    float threads = smoothstep(0.62, 0.9, InkNoise(float2(angle * 14, r * 0.35 - _Time.y * 1.5)));
                    light += color * _Hole.w * threads * pow(side, 5) * step(0, far) * saturate(1 - far) * 0.6;
                }

                light += _Push.z * (smoothstep(0.09, 0.03, l) + 0.5 * exp(-l * 7));
                light += _Burst.w * exp(-l * 0.17) * 1.7;
                light = light / (1 + max(light - 0.8, 0) * 0.5);

                // She and the sides of the circle stay out of the dark
                float dark = _Push.w * 0.93 * smoothstep(hole * 0.98, hole + 0.05 + pixel, l);
                return fixed4(saturate(light), saturate(dark));
            }
            ENDCG
        }
    }
}
