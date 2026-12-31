// The mist of the menus. There is only one, over the whole screen: PowderGraphic draws its shape in a small texture, and this shader only looks how far each pixel is out of it.
// Its edges break into grains of every size, from large to tiny. They always go out of the mist, whatever its shape is, and shrink to nothing.
// The grains belong to the ground, not to the edge. When the mist comes, the small ones appear ahead of it, then each one grows in place until they all join: the mist gains ground.
// Only black dust touches the edges. The smoke is farther inside and hardly there: slow pools and the lights of the menu show it, see UIPowderLight.
// The same mist is drawn a second time over the texts, only where they come or leave. It is the same at each pixel, so they are what seems to dissolve.
Shader "OutOfNothing/UIPowder"
{
    Properties
    {
        [HideInInspector] _MainTex ("Sprite", 2D) = "white" {}
        [Toggle] _IsVeil ("Over the texts, where they dissolve", Float) = 0
        // The texts and the shapes of the menus only draw on this mark. The veil leaves it as it is
        _Stencil ("Mark of the mist", Float) = 1
        _StencilMask ("Bits of the mark", Float) = 1
    }
    SubShader
    {
        Tags { "Queue" = "Transparent" "RenderType" = "Transparent" "IgnoreProjector" = "True" }
        Cull Off
        ZWrite Off
        ZTest [unity_GUIZTestMode]
        Blend One OneMinusSrcAlpha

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

            // Light of the parts, from the light of the mist. The texts stay easy to read: only the motes are bright
            static const float DustLight = 0.0012;

            // The grains start again after this long, in seconds
            static const float GrainLife = 2.6;

            // The way out is measured over this distance, so it turns slowly around a corner
            static const float WayStep = 36;

            float _IsVeil;
            float4 _PowderLight; // rgb: light of the smoke, with the tint of the item
            float4 _PowderGrain; // x: length of the fraying, y: speed, z: size, w: how many
            float4 _PowderLook;  // x: opacity, y: veil under the grains, z: how agitated the edges are, w: length of the grains that eat the texts

            float GetClearness (float2 place);

            #include "Powder.cginc"

            // While the veil is drawn, its grains ask how far it is from hiding a place
            static bool IsEating;

            float GetClearness (float2 place)
            {
                float2 field = ReadField(place);
                if (!IsEating) return field.x;

                float patch = Noise(place * 0.012 + 19.3) - 0.5;
                return _PowderLook.w * (2.9 - 5.4 * field.y + 1.4 * patch);
            }

            struct appdata
            {
                float4 vertex : POSITION;
            };

            struct v2f
            {
                float4 pos : SV_POSITION;
                float4 screen : TEXCOORD0;
            };

            v2f vert (appdata v)
            {
                v2f o;
                o.pos = UnityObjectToClipPos(v.vertex);
                o.screen = ComputeScreenPos(o.pos);
                return o;
            }

            // The grains cannot go out forever without a stretch: two layers take turns, and each one starts again while the other hides it
            float LeavingGrains (float2 place, float2 way, float reach, float loose)
            {
                float thick = 0;
                for (int i = 0; i < 2; i++)
                {
                    float turn = _PowderClock.z / GrainLife + i * 0.5;
                    float age = frac(turn);
                    float2 gone = way * (_PowderGrain.y * GrainLife * (age - 0.5));
                    thick += AllGrains(place, gone, reach, loose, 30 + i * 5.3 + fmod(floor(turn), 32) * 7.9) * saturate(1.5 - 3 * abs(age - 0.5));
                }
                return thick;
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
                return smoothstep(radius + 0.7, radius - 0.7, length(toMote)) * twinkle * step(1 - _PowderMotes.x, random.y);
            }

            fixed4 frag (v2f i) : SV_Target
            {
                float2 place = GetPlace(i.screen);
                float2 field = ReadField(place);
                float clearness = field.x;
                float reach = _PowderGrain.x;
                float loose = 1 + 0.5 * _PowderLook.z;

                // The mist never goes farther than this: the rest of the screen costs nothing
                bool isOut = clearness > reach * loose * 2.2 || (_IsVeil > 0 && field.y <= 0);
                clip(isOut ? -1 : 1);

                GrainScale = _PowderGrain.z;
                GrainShare = _PowderGrain.w;
                float alpha = _PowderLook.x;
                if (clearness > -reach)
                {
                    float2 way = float2(
                        ReadField(place + float2(WayStep, 0)).x - ReadField(place - float2(WayStep, 0)).x,
                        ReadField(place + float2(0, WayStep)).x - ReadField(place - float2(0, WayStep)).x);
                    way /= max(length(way), WayStep * 0.5);
                    float thick = LeavingGrains(place, way, reach, loose);
                    float solid = 1 - smoothstep(-reach * 0.9, reach * 0.1, clearness);

                    // A thin veil under the grains, so nothing cuts them from what is behind
                    float veil = 1 - smoothstep(-reach * 0.5, reach * 0.9, clearness);
                    float grains = smoothstep(0.03, 0.5, thick + solid * 1.2) * (1 - smoothstep(0, reach * loose * 2.1, clearness));
                    alpha *= max(grains, veil * veil * _PowderLook.y);
                }
                if (_IsVeil > 0)
                {
                    IsEating = true;
                    float hidden = GetClearness(place);
                    float eaten = 1 - smoothstep(-_PowderLook.w * 0.9, _PowderLook.w * 0.1, hidden);
                    if (hidden > -_PowderLook.w)
                    {
                        GrainScale = GrainShare = 1;
                        eaten = smoothstep(0.03, 0.5, AllGrains(place, 0, _PowderLook.w, 1, 64) + eaten * 1.2);
                    }
                    alpha *= eaten;
                }
                clip(alpha - 0.04);

                // Black dust first. The smoke rises at the same distance from every edge, and follows their shape
                float rise = GetRise(clearness);
                float light = 0;
                if (rise > 0)
                {
                    // The layer behind is larger and slower: that gives the depth
                    float clear;
                    float2 moved = Part(place, clear);
                    float near = Mist(Unblow(moved, 1), _PowderClock.x);
                    float behind = Mist(Unblow(moved, 0.55) * 0.5 + 700, _PowderClock.x * 0.6);

                    // It is hardly there, but in a few slow pools
                    float pool = smoothstep(0.42, 0.8, Noise(Unblow(place, 0.3) * 0.0022 / _PowderClouds.y + float2(_PowderClock.y * 0.035, 0)));
                    float shown = lerp(1 - _PowderSmoke.z, 1, pool);
                    light = _PowderSmoke.x * (0.25 + near) * behind * shown;
                    light += _PowderMotes.y * Motes(Unblow(moved, 1.2), _PowderClock.x) * (0.15 + near * pool);
                    light *= 1 - clear;
                }
                return fixed4(_PowderLight.rgb * ((DustLight + light * rise) * alpha), alpha);
            }
            ENDCG
        }
    }
}
