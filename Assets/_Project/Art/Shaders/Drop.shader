// The drops a ball throws: long with a thin tail while they are fast, then small balls, full or with a hole. See BallParticles.cs.
Shader "OutOfNothing/Drop"
{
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

            // Light of the inner edge of a ring, like the balls
            #define INNER_LIGHT 0.7

            // Longer than this many times its width, a drop has no hole
            #define OPEN_LENGTH 1.55

            struct appdata
            {
                float4 vertex : POSITION;
                fixed4 color : COLOR; // a: part of the radius the ring takes once it is open, 1 for a full drop
                float2 uv : TEXCOORD0;
            };

            struct v2f
            {
                float4 pos : SV_POSITION;
                fixed4 color : COLOR;
                float2 place : TEXCOORD0; // -1 to 1. x: along its way, the head is at 1
            };

            v2f vert (appdata v)
            {
                v2f o;
                o.pos = UnityObjectToClipPos(v.vertex);
                o.color = v.color;
                o.place = float2(1 - v.uv.x * 2, v.uv.y * 2 - 1); // A stretched particle has the left of its picture ahead
                return o;
            }

            fixed4 frag (v2f i) : SV_Target
            {
                // The sides of the square on the screen tell how long the drop is. One pixel is left for the smooth edge
                float2 side = 1 / max(float2(length(float2(ddx(i.place.x), ddy(i.place.x))), length(float2(ddx(i.place.y), ddy(i.place.y)))), 1e-5);
                float2 place = i.place * side;
                float radius = max(side.y - 1, 0.5);
                float reach = max(side.x - 1, radius);

                // Two circles and what is between them: the head, and a tail that gets thinner with the length
                float tail = radius * radius / reach;
                float gap = max(2 * reach - radius - tail, 1e-4);
                float slope = min((radius - tail) / gap, 0.999);
                float rise = sqrt(1 - slope * slope);
                float2 fromHead = float2(reach - radius - place.x, abs(place.y));
                float along = dot(fromHead, float2(rise, -slope));
                float edge = along < 0 ? length(fromHead) - radius
                    : along > rise * gap ? length(fromHead - float2(gap, 0)) - tail
                    : dot(fromHead, float2(slope, rise)) - radius;

                // The head opens like a ball that is born, once the drop is slow and round
                float head = length(fromHead);
                float hole = radius * (1 - i.color.a) * smoothstep(OPEN_LENGTH, 1, reach / radius);
                float alpha = saturate(0.5 - edge) * (hole > 0 ? saturate(0.5 + head - hole) : 1);
                float light = i.color.a < 0.99 ? lerp(1, INNER_LIGHT, saturate((radius - head) / (radius - hole))) : 1;
                return fixed4(i.color.rgb * light, alpha);
            }
            ENDCG
        }
    }
}
