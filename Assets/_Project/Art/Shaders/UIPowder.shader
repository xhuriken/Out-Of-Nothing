// The black dust behind the menus. It is solid under the text, and its front breaks into grains of every size, from large to tiny:
// they leave it all the time, drift away and shrink to nothing. PowderGraphic gives the front in the channels of the mesh.
// The grains belong to the ground, not to the front. When the front comes, the small ones appear ahead of it, then each one grows in place
// until they all join: the dust gains ground. A round hole can stay clear in the middle of the dust, and frays in the same way.
Shader "OutOfNothing/UIPowder"
{
    Properties
    {
        [HideInInspector] _MainTex ("Sprite", 2D) = "white" {}
        // Each tab has its mark, and the last dust on a pixel gives its own: the texts of two tabs never mix. The column has another bit, as it stays beside them
        _Stencil ("Mark of the dust", Float) = 1
        _StencilMask ("Bits of the mark", Float) = 1
        _Flow ("Speed of the largest grains (units per second)", Float) = 16
    }
    SubShader
    {
        Tags { "Queue" = "Transparent" "RenderType" = "Transparent" "IgnoreProjector" = "True" }
        Cull Off
        ZWrite Off
        ZTest [unity_GUIZTestMode]
        Blend One OneMinusSrcAlpha

        // The texts and the shapes of the menus only draw on this mark
        Stencil
        {
            Ref [_Stencil]
            WriteMask [_StencilMask]
            Pass Replace
        }

        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.0
            #include "UnityCG.cginc"

            struct appdata
            {
                float4 vertex : POSITION;
                fixed4 color : COLOR;
                float4 shape : TEXCOORD0; // xy: place from the center, zw: half size
                float4 dust : TEXCOORD1;  // x: how far the front has come, 1 in place, y: length of the fraying, z: rumble, w: seed
                float4 drift : TEXCOORD2; // xy: where the grains go, z: way to do to be hidden
                float4 hole : TEXCOORD3;  // xy: center of the hole from the center of the dust, z: its radius
            };

            struct v2f
            {
                float4 pos : SV_POSITION;
                fixed4 color : COLOR;
                float4 shape : TEXCOORD0;
                float4 dust : TEXCOORD1;
                float4 drift : TEXCOORD2;
                float4 hole : TEXCOORD3;
            };

            // The hole has less room for its edge: it frays this many times shorter
            static const float HoleSharpness = 2.2;

            float _Flow;

            v2f vert (appdata v)
            {
                v2f o;
                o.pos = UnityObjectToClipPos(v.vertex);
                o.color = v.color;
                o.shape = v.shape;
                o.dust = v.dust;
                o.drift = v.drift;
                o.hole = v.hole;
                return o;
            }

            float3 Hash (float2 cell)
            {
                float3 p = frac(cell.xyx * float3(0.1031, 0.1030, 0.0973));
                p += dot(p, p.yxz + 33.33);
                return frac((p.xxy + p.yzz) * p.zyx);
            }

            // Tongues of the front, from -1 to 1
            float Tongues (float side, float time)
            {
                return sin(side * 0.0071 + time * 0.31) * 0.5 + sin(side * 0.0173 - time * 0.47) * 0.32 + sin(side * 0.041 + time * 0.83) * 0.18;
            }

            // How far a place is out of the dust, past its front or in its hole. "place" is the way from the edge of the screen, then along it
            float GetClearness (float2 place, float front, float3 hole)
            {
                return max(place.x - front, (hole.z - length(place - hole.xy)) * HoleSharpness);
            }

            // How thick one size of grains is. The grid that holds them is turned, or its lines would show
            float Grains (float2 place, float front, float3 hole, float size, float speed, float reach, float share, float2 turn, float seed)
            {
                float2 moved = float2(_Time.y * _Flow * speed, 0);
                float2x2 turned = float2x2(turn.x, -turn.y, turn.y, turn.x);
                float2 inGrid = mul(turned, place - moved) / size;
                float2 home = floor(inGrid - 0.5);
                float thick = 0;
                for (int x = 0; x <= 1; x++)
                for (int y = 0; y <= 1; y++)
                {
                    float2 cell = home + float2(x, y);
                    float3 random = Hash(cell + seed);
                    float3 more = Hash(cell.yx + seed + 71.7);
                    float2 center = cell + 0.5 + (random.xy - 0.5) * 0.5;

                    // Each grain has its own size, and ends at its own distance from the dust
                    float clearness = GetClearness(mul(center * size, turned) + moved, front, hole);
                    float age = saturate(clearness / (reach * (0.2 + 0.8 * random.z)));
                    float radius = (0.3 + 0.45 * more.y * more.y) * (1 - age * age);
                    float2 toGrain = inGrid - center;
                    float inside = saturate(1 - dot(toGrain, toGrain) / max(radius * radius, 0.0001));
                    thick += inside * inside * step(more.x, share);
                }
                return thick;
            }

            fixed4 frag (v2f i) : SV_Target
            {
                float2 drift = i.drift.xy;
                float2 across = float2(-drift.y, drift.x);
                float reach = i.dust.y;
                float rumble = i.dust.z;
                float seed = i.dust.w;

                float depth = dot(i.shape.zw, abs(drift));
                float2 place = float2(dot(i.shape.xy, drift) + depth, dot(i.shape.xy, across));
                float3 hole = float3(dot(i.hole.xy, drift) + depth, dot(i.hole.xy, across), i.hole.z);

                // On its way the front is wide and goes by tongues
                float loose = 1 + 0.5 * rumble;
                float front = depth * 2 - (1 - i.dust.x) * i.drift.z;
                front += Tongues(place.y + seed * 97, _Time.y) * reach * (0.3 + 0.9 * rumble);
                float clearness = GetClearness(place, front, hole);
                clip(reach * 2.2 * loose - clearness);

                // Under the text the dust is flat
                if (clearness < -reach) return fixed4(i.color.rgb, 1) * i.color.a;

                float ahead = reach * loose;
                float thick = Grains(place, front, hole, reach * 0.5, 1, ahead * 0.9, 0.8, float2(0.921, 0.389), seed);
                thick += Grains(place, front, hole, reach * 0.33, 1.3, ahead * 1.2, 0.75, float2(0.071, 0.997), seed + 13);
                thick += Grains(place, front, hole, reach * 0.21, 1.6, ahead * 1.5, 0.65, float2(-0.857, 0.516), seed + 26);
                thick += Grains(place, front, hole, reach * 0.135, 2, ahead * 1.8, 0.5, float2(-0.848, -0.53), seed + 39);
                thick += Grains(place, front, hole, reach * 0.085, 2.4, ahead * 2.1, 0.35, float2(0.088, -0.996), seed + 52);

                float solid = 1 - smoothstep(-reach * 0.9, reach * 0.1, clearness);
                float alpha = smoothstep(0.03, 0.5, thick + solid * 1.2) * i.color.a;
                clip(alpha - 0.2);
                return fixed4(i.color.rgb * alpha, alpha);
            }
            ENDCG
        }
    }
}
