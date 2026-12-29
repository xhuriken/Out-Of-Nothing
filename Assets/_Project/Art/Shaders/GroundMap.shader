// Draws the heavy bodies in the two textures of the ground map: one square for each body, all in one draw. See ElasticGround.cs.
// Everything only adds up, so the order of the bodies does not matter. The background makes the average (ReadGroundMap in ElasticGround.hlsl).
Shader "OutOfNothing/GroundMap"
{
    SubShader
    {
        Cull Off
        ZWrite Off
        ZTest Always
        Blend One One

        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 4.5
            #include "UnityCG.cginc"
            #include "ElasticGround.hlsl"

            struct v2f
            {
                float4 pos : SV_POSITION;
                float2 world : TEXCOORD0;
                nointerpolation uint body : TEXCOORD1;
            };

            struct GroundMap
            {
                float4 bend : SV_Target0;
                float4 light : SV_Target1;
            };

            StructuredBuffer<GroundBody> _GroundBodies;

            static const float2 Corners[6] = { float2(0, 0), float2(0, 1), float2(1, 1), float2(0, 0), float2(1, 1), float2(1, 0) };

            // The square holds the body and the way it just made
            v2f vert (uint corner : SV_VertexID, uint index : SV_InstanceID)
            {
                GroundBody body = _GroundBodies[index];
                float2 center = body.place.xy;
                float2 wayEnd = center - body.place.zw;
                float radius = body.shape.x;

                v2f o;
                o.world = lerp(min(center, wayEnd) - radius, max(center, wayEnd) + radius, Corners[corner]);
                o.pos = float4((o.world - _GroundArea.xy) * _GroundArea.zw * 2 - 1, 0.5, 1);
                #if UNITY_UV_STARTS_AT_TOP
                o.pos.y = -o.pos.y;
                #endif
                o.body = index;
                return o;
            }

            GroundMap frag (v2f i)
            {
                GroundMap o;
                FeelBody(i.world, _GroundBodies[i.body], o.bend, o.light);
                o.light *= o.bend.w;
                o.bend.xyz *= o.bend.w;
                return o;
            }
            ENDCG
        }
    }
}
