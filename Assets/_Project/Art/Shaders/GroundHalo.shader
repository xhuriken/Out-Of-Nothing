// The ground around a heavy body, for its icon in the menus: a round piece of the real background, bent and lit by this body alone.
// It goes on a square with UVs from 0 to 1, as wide as twice the size of the halo. The body stands in the center of the square.
Shader "OutOfNothing/GroundHalo"
{
    Properties
    {
        [HideInInspector] _HaloSize ("Radius that shows, up to the real one", Float) = 1.2
        // Both come from the GroundWeight of the body, the light in linear space
        [HideInInspector] _HaloShape ("Radius, pull, light fade, shade", Vector) = (1.2, 0.9, 0.9, 1)
        [HideInInspector] _HaloLight ("Light, strength", Vector) = (0.05, 0.05, 0.05, 0.7)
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
            #pragma target 3.5
            #include "UnityCG.cginc"
            #include "Packages/com.unity.render-pipelines.core/ShaderLibrary/Hashes.hlsl"
            #include "ElasticGround.hlsl"

            struct v2f
            {
                float4 pos : SV_POSITION;
                float2 place : TEXCOORD0;
            };

            float4 _GroundScroll; // Set by ElasticGround, from the material of the background: the two scroll speeds
            float4 _GroundHills;  // The same. x: noise tiling, y: intensity
            float _HaloSize;
            float4 _HaloShape;
            float4 _HaloLight;

            v2f vert (float4 vertex : POSITION, float2 uv : TEXCOORD0)
            {
                v2f o;
                o.pos = UnityObjectToClipPos(vertex);
                o.place = (uv * 2 - 1) * _HaloSize;
                return o;
            }

            float Random (float2 cell)
            {
                float value;
                Hash_Tchou_2_1_float(cell, value);
                return value;
            }

            float ValueNoise (float2 p)
            {
                float2 cell = floor(p);
                float2 t = frac(p);
                t = t * t * (3 - 2 * t);
                return lerp(
                    lerp(Random(cell), Random(cell + float2(1, 0)), t.x),
                    lerp(Random(cell + float2(0, 1)), Random(cell + float2(1, 1)), t.x), t.y);
            }

            // The Simple Noise node of Shader Graph
            float SimpleNoise (float2 p)
            {
                return ValueNoise(p) * 0.125 + ValueNoise(p / 2) * 0.25 + ValueNoise(p / 4) * 0.5;
            }

            // The nodes of TextureBackground.shadergraph. The numbers are typed in the nodes, the rest comes from the material
            float GetHills (float2 place)
            {
                float2 uv = (place / 1000 + 0.5) * _GroundHills.x;
                float4 scroll = _GroundScroll * _Time.y;
                return SimpleNoise((SimpleNoise((uv + scroll.xy) * 100) * SimpleNoise((uv + scroll.zw) * 100) * 30).xx);
            }

            fixed4 frag (v2f i) : SV_Target
            {
                GroundBody body;
                body.place = 0;
                body.shape = _HaloShape;
                body.light = _HaloLight;
                body.form = 0;
                float4 bend, light;
                FeelBody(i.place, body, bend, light);

                float hills = GetHills(i.place + bend.xy);
                float3 color = LightHills(smoothstep(1.26, -23.5, hills * _GroundHills.y).xxx, hills, bend.z, light);
                return fixed4(color, smoothstep(1, 0.7, length(i.place) / _HaloSize));
            }
            ENDCG
        }
    }
}
