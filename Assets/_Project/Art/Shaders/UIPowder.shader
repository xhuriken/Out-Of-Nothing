// The black dust behind the menus. Inside, a dark smoke flows on two layers with a few motes in it, and the light comes from the front and from the hole.
// Its front breaks into grains of every size, from large to tiny:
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

            // Light of the parts, from the color of the mesh. The texts stay easy to read: without a tint the smoke is under 0.035, only the motes are over
            static const float DustLight = 0.0016;
            static const float SmokeLight = 0.075;
            static const float MoteLight = 0.14;
            static const float FrontLight = 0.002;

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
                float4 dust : TEXCOORD1;  // x: where the front is, y: length of the fraying, z: rumble, w: seed
                float4 drift : TEXCOORD2; // xy: where the grains go, z: how far the wave has come, w: how strong it is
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

            // Tiny lights that drift in the smoke, one at most in each cell of a grid
            float Motes (float2 place, float time)
            {
                place += float2(time * 3.1, time * 5.3);
                place += sin(place.yx * 0.013 + time * 0.21) * 16;
                float2 cell = floor(place / 74);
                float3 random = Hash(cell + 31.7);
                float2 toMote = place - (cell + 0.15 + 0.7 * random.xy) * 74;
                float radius = 0.7 + 1.5 * random.z * random.z;
                float twinkle = 0.5 + 0.5 * sin(time * (0.35 + 0.5 * random.x) + random.y * 40);
                return smoothstep(radius + 0.7, radius - 0.7, length(toMote)) * twinkle * step(0.45, random.y);
            }

            // Light of the smoke inside. "inside" is the way from the front or from the hole
            float Smoke (float2 place, float2 screenPlace, float inside, float reach, float2 wave)
            {
                float clear;
                float2 moved = Part(screenPlace, clear);

                // A wide wave leaves the hole, or the middle: it pushes the smoke and lights it, and its shape is the one of the smoke
                float2 fromWave = place - HoleCenter;
                float far = length(fromWave);
                float2 waved = fromWave / (far + 260); // Soft in the middle, where it turns
                float veins = Fold((moved - waved * wave.y * 60) * 0.0045, _Time.y, 4);
                float crest = (far - wave.x * 1500 + (veins - 0.4) * 340) / 210;
                crest = exp(-crest * crest) * wave.y;

                // The layer behind is larger and slower: that gives the depth
                float behind = Fold(screenPlace * 0.0021 + 7.3, _Time.y * 0.55, 2);
                float light = 0.14 * behind + veins * veins * (0.3 + 0.7 * behind);

                // The light of the game comes in by the edges
                float edge = exp(-inside / (reach * 3));
                light *= 0.6 + 0.6 * edge + 1.3 * crest;
                light *= 1 - 0.8 * clear;
                light += Motes(moved, _Time.y) * (MoteLight / SmokeLight) * (0.2 + veins) * (1 - clear);
                return light * smoothstep(reach * 0.7, reach * 1.6, inside);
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
                Front = i.dust.x + Tongues(place.y + seed * 97, _Time.y) * reach * (0.3 + 0.9 * rumble);
                float clearness = GetClearness(place);
                clip(reach * 2.2 * loose - clearness);

                float alpha = i.color.a;
                float light = DustLight;
                if (clearness > -reach)
                {
                    float thick = AllGrains(place, float2(_Time.y * _Flow, 0), reach, loose, seed);
                    float solid = 1 - smoothstep(-reach * 0.9, reach * 0.1, clearness);
                    alpha *= smoothstep(0.03, 0.5, thick + solid * 1.2);
                    clip(alpha - 0.2);
                    light += FrontLight * saturate(1 - solid) * saturate(thick);
                }
                if (clearness < -reach * 0.7) light += SmokeLight * Smoke(place, GetScreenPlace(i.pos), -clearness, reach, i.drift.zw);
                return fixed4(i.color.rgb * (light * alpha), alpha);
            }
            ENDCG
        }
    }
}
