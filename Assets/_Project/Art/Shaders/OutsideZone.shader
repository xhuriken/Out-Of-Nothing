// What is around the zone: the same ground as the background, but nobody filled it. Only its contour lines are left, like on a
// map. They wrap around the walls, move away slowly, and break into dots until there is nothing.
Shader "OutOfNothing/OutsideZone"
{
    Properties
    {
        [HideInInspector] _MainTex ("Sprite", 2D) = "white" {}
        _Color ("Lines", Color) = (0.16, 0.19, 0.34, 1)
        _FillColor ("Ground between the lines", Color) = (0.028, 0.03, 0.05, 1)
        _VoidColor ("Far from the zone", Color) = (0.006, 0.006, 0.012, 1)
        _Scale ("Size of the hills, for a zone 20 high", Float) = 5
        _LinesPerHill ("Lines in the height of a hill", Float) = 7
        _LinesPerUnit ("Lines for each unit away from the walls, for a zone 20 high", Float) = 0.35
        _Drift ("Lines that leave the zone each second", Float) = 0.12
        _LineWidth ("Width of the lines (pixels)", Float) = 1.3
        _Reach ("Where the lines are all gone (part of the zone height)", Float) = 0.75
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

            struct v2f
            {
                float4 pos : SV_POSITION;
                float2 world : TEXCOORD0;
            };

            float2 _ZoneHalfSize; // Set by GameZone
            fixed4 _Color;
            fixed4 _FillColor;
            fixed4 _VoidColor;
            float _Scale;
            float _LinesPerHill;
            float _LinesPerUnit;
            float _Drift;
            float _LineWidth;
            float _Reach;

            v2f vert (float4 vertex : POSITION)
            {
                v2f o;
                o.pos = UnityObjectToClipPos(vertex);
                o.world = mul(unity_ObjectToWorld, vertex).xy;
                return o;
            }

            float Random (float2 p)
            {
                float3 q = frac(p.xyx * float3(0.1031, 0.1030, 0.0973));
                q += dot(q, q.yzx + 33.33);
                return frac((q.x + q.y) * q.z);
            }

            float Noise (float2 p)
            {
                float2 cell = floor(p);
                float2 t = frac(p);
                t = t * t * (3 - 2 * t);
                return lerp(
                    lerp(Random(cell), Random(cell + float2(1, 0)), t.x),
                    lerp(Random(cell + float2(0, 1)), Random(cell + float2(1, 1)), t.x), t.y);
            }

            // Threshold of a 4x4 dither, from 0 to 1
            float Dither (float2 pixel)
            {
                float2 p = floor(fmod(pixel, 4));
                float2 low = fmod(p, 2);
                float2 high = floor(p / 2);
                return (4 * (2 * low.x + 3 * low.y - 4 * low.x * low.y) + 2 * high.x + 3 * high.y - 4 * high.x * high.y + 0.5) / 16;
            }

            fixed4 frag (v2f i) : SV_Target
            {
                // Distance to the walls, with round corners
                float2 past = abs(i.world) - _ZoneHalfSize;
                float away = length(max(past, 0));
                clip(max(past.x, past.y));

                // A large zone is seen from farther: its hills are larger, but not as much as the zone
                float zoneScale = sqrt(_ZoneHalfSize.y / 10);
                float hill = _Scale * zoneScale;
                float2 place = i.world / hill;
                float ground = Noise(place + _Time.y * 0.02) * 0.7 + Noise(place * 2.3 - _Time.y * 0.015) * 0.3;

                // Near the walls, only the distance counts: the first lines follow the zone
                float height = ground * _LinesPerHill * smoothstep(0, hill, away) + away * _LinesPerUnit / zoneScale - _Time.y * _Drift;
                float slope = max(fwidth(height), 0.0001);
                float level = round(height);
                float width = _LineWidth * (fmod(abs(level), 4) < 0.5 ? 1.8 : 1); // One line out of four is larger, like on a map
                float contour = 1 - smoothstep(width * 0.5, width * 0.5 + 1, abs(height - level) / slope);
                contour *= saturate(1.5 - slope * 1.5); // From too far, the lines would touch each other

                float presence = saturate(1 - away / (_ZoneHalfSize.y * 2 * _Reach));
                float shown = step(Dither(floor(i.pos.xy / 2)), presence * 1.1);

                float3 color = lerp(_VoidColor.rgb, _FillColor.rgb * (0.7 + 0.6 * Random(floor(height).xx)), presence * presence);
                color += _Color.rgb * contour * shown * lerp(0.35, 1, presence);
                return fixed4(color, 1);
            }
            ENDCG
        }
    }
}
