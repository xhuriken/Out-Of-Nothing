// The end of a world, over the whole view: two lids shut on the dark, the line that is left shrinks to a point and goes out.
// Much later, a red light comes from very far in the dark, and becomes the First Ball.
// See NightmareTransitionHelper.cs. Everything counts from half of the height of the view.
Shader "OutOfNothing/NightmareScreen"
{
    Properties
    {
        [PerRendererData] _Half ("Half of the quad", Vector) = (2, 1.2, 0, 0)
        [PerRendererData] _Aspect ("Width of the view", Float) = 1.78
        [PerRendererData] _Dark ("Dark", Range(0, 1)) = 1
        [PerRendererData] _Lids ("How open the lids are, under 0 without them", Float) = -1
        [PerRendererData] _Line ("Half of the line, under 0 without it", Float) = -1
        [PerRendererData] _Point ("Radius of the point", Float) = 0
        [PerRendererData] _Glow ("How close the light is, 0 without it", Range(0, 1)) = 0
        [PerRendererData] _Halo ("Light around the ball", Range(0, 1)) = 1
        [PerRendererData] _Unit ("Size of one unit of the world", Float) = 0.1
        [PerRendererData] _Clock ("Real time", Float) = 0
        [PerRendererData] _Power ("Power of the eye while it swallows the world, 0 without it", Range(0, 1)) = 0
        [PerRendererData] _Meal ("How hard it just swallowed something", Range(0, 1)) = 0
        [PerRendererData] _Eye ("Eye. xy: place, z: radius", Vector) = (0, 0, 0.2, 0)
        _Heart ("Heart of the First Ball", Color) = (0.6886792, 0.04223035, 0.04223035, 1)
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
            #include "NightmareInk.hlsl"

            #define EDGE 0.018
            #define LAYERS 5
            #define FORMING 0.72

            struct v2f
            {
                float4 pos : SV_POSITION;
                float2 place : TEXCOORD0;
            };

            float4 _Half;
            float _Aspect;
            float _Dark;
            float _Lids;
            float _Line;
            float _Point;
            float _Glow;
            float _Halo;
            float _Unit;
            float _Clock;
            float _Power;
            float _Meal;
            float4 _Eye;
            float4 _Heart; // Already linear

            v2f vert(appdata_base v)
            {
                v2f o;
                o.pos = UnityObjectToClipPos(v.vertex);
                o.place = (v.texcoord.xy * 2 - 1) * _Half.xy;
                return o;
            }

            // The dark between the light and the eye: smoke that comes closer and closer, so the light seems very deep
            float Smoke(float2 p, float speed)
            {
                float smoke = 0;
                for (int i = 0; i < LAYERS; i++)
                {
                    float depth = frac(i / (float)LAYERS - _Clock * speed);
                    float2 q = p * lerp(2.5, 22, depth * depth) + i * 17.3;
                    q += InkNoise(q * 0.7 + 9) * 1.5;
                    smoke += (InkNoise(q) * 0.65 + InkNoise(q * 2.3) * 0.35) * sin(PI * depth);
                }
                return smoke / 3.1;
            }

            void DrawGlow(inout float4 result, float2 p, float pixel)
            {
                // Far away it is small, dim, and not quite in the middle
                float close = _Glow * _Glow;
                p -= float2(sin(_Clock * 0.7), cos(_Clock * 0.53)) * 0.03 * (1 - _Glow) * (1 - _Glow);
                float r = length(p);
                float forming = smoothstep(FORMING, 1, _Glow);

                // The light grows as it comes, then gathers in the ball
                float reach = lerp(lerp(0.03, 0.62, close), 0.16, forming);
                float smoke = smoothstep(0.3, 0.75, Smoke(p, 0.09 + 0.1 * _Glow));
                float beat = 1 + 0.16 * sin(_Clock * 2.1) * (1 - forming);
                float light = exp(-r * r / (reach * reach)) * lerp(0.25 + 0.75 * smoke, 1, 0.3 * forming);
                float core = exp(-r / (reach * 0.22));
                float strength = smoothstep(0, 0.3, _Glow) * beat * lerp(0.3, 1, close);
                float3 color = float3(0.42, 0.004, 0.004) * light + float3(0.9, 0.05, 0.02) * core * core * (1 - 0.85 * forming);

                // A few rings of the light that leave it, like in a well
                float ring = frac(r / max(reach, 0.01) * 1.3 - _Clock * 0.22);
                color += float3(0.25, 0.004, 0.004) * exp(-abs(ring - 0.5) * 26) * exp(-r / reach * 1.6) * (1 - forming) * smoke;
                result.rgb += color * strength * lerp(1, _Halo, forming);

                // The ring of the ball closes from the light, then its heart shows. Same colors as the real one
                float2 q = p / _Unit;
                float d = length(q);
                float unit = pixel / _Unit;
                float outer = lerp(1.1, 0.36, forming);
                float inner = lerp(0.5, 0.24, forming);
                float part = saturate((d - inner) / (outer - inner));
                float soft = lerp(0.5, unit, saturate(forming * 1.15));
                float3 ball = lerp(float3(0.45, 0, 0), float3(1, 0, 0), part);
                float body = Inside(max(d - outer, inner - d), soft) * forming * forming * lerp(0.7, 1, part);
                result = lerp(result, float4(ball * ball, 1), body);
                result = lerp(result, float4(_Heart.rgb, 1), Inside(d - 0.11 * forming, soft) * forming * forming);
            }

            // The eye takes the power: the dark closes on the map, the light itself is pulled in
            float4 DrawPower(float2 p)
            {
                float2 q = p - _Eye.xy;
                float r = max(length(q), 0.001);
                float past = max(r - _Eye.z, 0);
                float2 around = q / r;
                float outside = smoothstep(0, 0.25, past);
                float4 result = float4(0, 0, 0, _Power * (0.25 + 0.63 * smoothstep(0.05, 1.1, past)));

                // Thin rays that run to it, faster and faster
                float run = _Clock * 2.2;
                float side = InkNoise(around * 34 + 60);
                float ray = smoothstep(0.66, 0.88, side) * smoothstep(0.5, 0.85, InkNoise(float2(side * 50, log(r) * 4 + run)));
                float3 light = CRIMSON * CRIMSON * ray * outside * _Power * 0.85;

                // Circles that close on it
                float circle = frac(log(r) * 1.6 + run * 0.35);
                light += float3(0.4, 0.01, 0.03) * exp(-abs(circle - 0.5) * 34) * outside * _Power * _Power * 0.6;

                // Its own light, which jumps at each meal
                light += float3(1, 0.02, 0.07) * exp(-past / (0.04 + 0.09 * _Power)) * (0.25 * _Power + 0.4 * _Meal);
                light += float3(0.09, 0, 0.005) * smoothstep(0.9, 2, length(p)) * _Power * _Meal;
                return result + float4(light, 0);
            }

            float4 frag(v2f i) : SV_Target
            {
                float2 p = i.place;
                if (_Power > 0) return DrawPower(p);

                float pixel = max(fwidth(p.x), 0.0001);
                float4 result = float4(0, 0, 0, _Dark);
                if (_Lids >= 0) Paint(result, CRIMSON, Stroke(Almond(p, _Aspect * 1.25, 1.35 * _Lids), EDGE, pixel));
                if (_Line >= 0) Paint(result, CRIMSON, Inside(length(float2(max(abs(p.x) - _Line, 0), p.y)) - EDGE * 0.5, pixel));
                if (_Point > 0) Paint(result, CRIMSON, Inside(length(p) - _Point, pixel));
                if (_Glow > 0)
                {
                    DrawGlow(result, p, pixel);

                    // A weak light on black shows steps: a grain hides them
                    result.rgb = max(result.rgb + (InkRandom(i.pos.xy + frac(_Clock) * 61) - 0.5) * 0.002, 0);
                }
                return result;
            }
            ENDCG
        }
    }
}
