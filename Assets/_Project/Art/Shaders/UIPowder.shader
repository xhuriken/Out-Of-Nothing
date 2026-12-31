// The black dust behind the menus. It is solid under the text, and its front breaks into grains of every size, from large to tiny:
// they leave it all the time, drift away and shrink to nothing. PowderGraphic gives the front in the channels of the mesh.
// The grains belong to the ground, not to the front. When the front comes, the small ones appear ahead of it, then each one grows in place
// until they all join: the dust gains ground. A hole with round corners can stay clear in the middle of the dust, and frays in the same way.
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

            // The hole has less room for its edge: it frays this many times shorter
            static const float HoleSharpness = 2.2;
            static const float HoleCorner = 46;

            // The dust of this pixel. "place" is the way from the edge of the screen, then along it
            static float Front;
            static float2 HoleCenter;
            static float2 HoleHalf;

            // How far a place is out of the dust, past its front or in its hole
            float GetClearness (float2 place)
            {
                float2 corner = abs(place - HoleCenter) - HoleHalf + HoleCorner;
                float toHole = length(max(corner, 0)) + min(max(corner.x, corner.y), 0) - HoleCorner;
                return max(place.x - Front, -toHole * HoleSharpness);
            }

            #include "Powder.cginc"

            struct appdata
            {
                float4 vertex : POSITION;
                fixed4 color : COLOR;
                float4 shape : TEXCOORD0; // xy: place from the center, zw: half size
                float4 dust : TEXCOORD1;  // x: how far the front has come, 1 in place, y: length of the fraying, z: rumble, w: seed
                float4 drift : TEXCOORD2; // xy: where the grains go, z: way to do to be hidden
                float4 hole : TEXCOORD3;  // xy: center of the hole from the center of the dust, zw: its half size, negative without a hole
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

            // Tongues of the front, from -1 to 1
            float Tongues (float side, float time)
            {
                return sin(side * 0.0071 + time * 0.31) * 0.5 + sin(side * 0.0173 - time * 0.47) * 0.32 + sin(side * 0.041 + time * 0.83) * 0.18;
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
                HoleCenter = float2(dot(i.hole.xy, drift) + depth, dot(i.hole.xy, across));
                HoleHalf = abs(drift.x) > 0.5 ? i.hole.zw : i.hole.wz;

                // On its way the front is wide and goes by tongues
                float loose = 1 + 0.5 * rumble;
                Front = depth * 2 - (1 - i.dust.x) * i.drift.z;
                Front += Tongues(place.y + seed * 97, _Time.y) * reach * (0.3 + 0.9 * rumble);
                float clearness = GetClearness(place);
                clip(reach * 2.2 * loose - clearness);

                // Under the text the dust is flat
                if (clearness < -reach) return fixed4(i.color.rgb, 1) * i.color.a;

                float thick = AllGrains(place, float2(_Time.y * _Flow, 0), reach, loose, seed);
                float solid = 1 - smoothstep(-reach * 0.9, reach * 0.1, clearness);
                float alpha = smoothstep(0.03, 0.5, thick + solid * 1.2) * i.color.a;
                clip(alpha - 0.2);
                return fixed4(i.color.rgb * alpha, alpha);
            }
            ENDCG
        }
    }
}
