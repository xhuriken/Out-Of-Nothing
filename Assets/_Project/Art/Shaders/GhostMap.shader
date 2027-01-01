// Draws the trips of the ghosts in two small textures that the ground reads (ReadGhosts in ElasticGround.hlsl). See GhostMap.cs.
// Only the strongest part shows in each pixel, so the order does not matter.
Shader "OutOfNothing/GhostMap"
{
    SubShader
    {
        Cull Off
        ZWrite Off
        ZTest Always
        Blend One One
        BlendOp Max

        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 4.5
            #include "UnityCG.cginc"

            struct GhostPart
            {
                float4 place; // xy: start, zw: end
                float4 shape; // x: seconds since the ball was at the start, y: at the end, z: strength, w: 0 for a way, 1 for a knot, 2 for a ball
                float4 color; // rgb: color of the ball, a: how much the past of a way shows
            };

            struct v2f
            {
                float4 pos : SV_POSITION;
                float2 world : TEXCOORD0;
                nointerpolation uint part : TEXCOORD1;
            };

            struct GhostMap
            {
                float4 map : SV_Target0;  // r: how much the ground remembers the way, g: how close a ball is, b: strength of this ball
                float4 tint : SV_Target1; // rgb: color of the ball times a, a: how much the ground takes this color
            };

            StructuredBuffer<GhostPart> _GhostParts;
            float4 _GhostArea; // Part of the world in the map. xy: its corner, zw: 1 / its size
            float _GhostScale; // Above 1 from far: everything gets larger

            static const float2 Corners[6] = { float2(0, 0), float2(0, 1), float2(1, 1), float2(0, 0), float2(1, 1), float2(1, 0) };

            v2f vert (uint corner : SV_VertexID, uint index : SV_InstanceID)
            {
                GhostPart part = _GhostParts[index];
                float reach = (part.shape.w > 1.5 ? 1.2 : 0.65) * _GhostScale;
                v2f o;
                o.world = lerp(min(part.place.xy, part.place.zw) - reach, max(part.place.xy, part.place.zw) + reach, Corners[corner]);
                o.pos = float4((o.world - _GhostArea.xy) * _GhostArea.zw * 2 - 1, 0.5, 1);
                #if UNITY_UV_STARTS_AT_TOP
                o.pos.y = -o.pos.y;
                #endif
                o.part = index;
                return o;
            }

            GhostMap frag (v2f i)
            {
                GhostPart part = _GhostParts[i.part];
                float2 path = part.place.zw - part.place.xy;
                float2 offset = i.world - part.place.xy;
                float along = saturate(dot(offset, path) / max(dot(path, path), 0.0001));
                float2 side = (offset - path * along) / _GhostScale;
                float away = dot(side, side);

                GhostMap o;
                o.map = 0;
                o.tint = 0;
                if (part.shape.w > 1.5)
                {
                    // The distance itself: the ground makes a sharp ring out of it
                    float close = saturate(1 - sqrt(away) / 1.2);
                    o.map.gb = float2(close, close > 0 ? part.shape.z : 0);
                    o.tint = float4(part.color.rgb, 1) * (part.shape.z * close * close);
                    return o;
                }

                // Barely what comes, clearly where the ball just went
                float since = lerp(part.shape.x, part.shape.y, along);
                float past = since < 0 ? 0 : exp(-since * 2.1);
                float fade = saturate(1 - away / 0.4);
                if (part.shape.w > 0.5) o.map.r = part.shape.z * (0.85 + 0.4 * past) * exp(-away * 30) * fade;
                else o.map.r = part.shape.z * (0.45 + 0.55 * past * part.color.a) * (0.75 * exp(-away * 24) + 0.25 * exp(-away * 8)) * fade;
                return o;
            }
            ENDCG
        }
    }
}
