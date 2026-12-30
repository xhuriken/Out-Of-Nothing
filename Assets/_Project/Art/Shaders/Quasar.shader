// The black hole eats a Sun, then it is a quasar: the fire it tears off, the disc around it and the ray. See QuasarScreen.cs.
// One quad over the whole view, above the black hole, which stays visible in the middle. The result is already multiplied by its alpha.
// Places are in units of the hole: the script divides everything by the same size, so a large hole has the same look as a small one.
Shader "OutOfNothing/Quasar"
{
    Properties
    {
        _Center ("Center. z: size of a unit", Vector) = (0, 0, 1, 0)
        _Hole ("Hole. x: radius, y: how hot it is", Vector) = (1.65, 1, 0, 0)
        _Sun ("Sun. x: distance, y: angle, z: radius, w: heat", Vector) = (4, 0, 1.5, 0.5)
        _Meal ("Meal. x: fire, y: length of the fire, z: eaten, w: pulled like a drop", Vector) = (0, 0, 0, 0)
        _Phase ("x: dark, y: time since the birth or -1, z: strength of the quasar, w: 1 if the Sun is drawn here", Vector) = (0, -1, 0, 0)
        _Jet ("Ray. x: angle, y: length, z: half of its width, w: warning", Vector) = (0, 0, 0, 0)
        _Flash ("Strength of the flashes", Range(0, 1)) = 1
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
            #include "SunInk.hlsl"

            struct v2f
            {
                float4 pos : SV_POSITION;
                float2 place : TEXCOORD0;
            };

            float4 _Center;
            float4 _Hole;
            float4 _Sun;
            float4 _Meal;
            float4 _Phase;
            float4 _Jet;
            float _Flash;

            v2f vert (appdata_base v)
            {
                v2f o;
                o.pos = UnityObjectToClipPos(v.vertex);
                o.place = (mul(unity_ObjectToWorld, v.vertex).xy - _Center.xy) / _Center.z;
                return o;
            }

            // Paints over what is already there. The result is multiplied by its alpha
            void Paint (inout float4 result, float3 color, float strength)
            {
                strength = saturate(strength);
                result = lerp(result, float4(GammaToLinearSpace(saturate(color)), 1), strength);
            }

            // Same as Hard, with a known width: loops and branches cannot measure it
            float Step (float value, float limit, float width)
            {
                return saturate((value - limit) / max(width, 0.02) + 0.5);
            }

            // Place seen from something turned by this angle
            float2 Turn (float2 p, float angle)
            {
                float c = cos(angle);
                float s = sin(angle);
                return float2(c * p.x + s * p.y, c * p.y - s * p.x);
            }

            float Strands (float2 p)
            {
                return InkNoise(float2(p.x * 3.2 + 7, p.y)) * 0.65 + InkNoise(float2(p.x * 8, p.y * 1.7 + 4)) * 0.35;
            }

            // The fire torn off the Sun: a band that winds around the hole
            void ShowFire (inout float4 result, float2 p, float pixel, float time)
            {
                float near = _Hole.x * 1.1;
                float far = max(_Sun.x - _Sun.z * 0.8, near * 1.02);
                float width = (0.09 + 0.4 * _Meal.x) * (1 - 0.45 * _Meal.z);
                float whole = (1.15 + 0.95 * _Meal.x + 1.1 * _Meal.z) * 2 * PI;
                float r = length(p);
                float angle = atan2(p.y, p.x);
                angle += step(angle, 0) * 2 * PI;

                float free = 1;
                [unroll]
                for (int i = 0; i < 4; i++)
                {
                    float turned = angle + 2 * PI * i;
                    float part = saturate(turned / whole);
                    float u = pow(part, 0.62);
                    float left = 1 - u;
                    float path = near + (far - near) * pow(left, 2.6);
                    float slope = (far - near) * 2.6 * pow(left, 1.6) * 0.62 * u / max(turned, 0.02);
                    float wide = lerp(width, 0.13 + 0.1 * width, smoothstep(0, 0.75, u)) * (0.92 + 0.08 * sin(turned * 5 - time * 6));
                    wide *= smoothstep(0, 0.2, _Meal.y - part);

                    // At the end of its way, it dives into the hole, which hides its tip
                    path -= smoothstep(0.62, 0.97, part) * (near - _Hole.x + width + 0.35);
                    float across = (r - path) / sqrt(1 + slope * slope / (r * r));
                    float isThere = step(turned, whole * _Meal.y) * step(0.004, wide);

                    float edge = abs(across) - wide;
                    float v = across / max(wide, 0.004);
                    float inner = 1 - abs(v);
                    float strands = Strands(float2(v, u * 17 - time * 2.6));
                    float blur = pixel * 3 / max(wide, 0.02);
                    float3 color = lerp(float3(0.8, 0.18, 0), float3(1, 0.5, 0.03), u) * Step(strands + inner * 0.55, 0.44, blur);
                    color = lerp(color, lerp(float3(1, 0.5, 0.04), float3(1, 0.8, 0.26), u), Step(strands + inner * 0.45, 0.7, blur));
                    color = lerp(color, float3(1, 0.95, 0.78), Step(strands + inner * 0.4 + u * 0.12, 0.93, blur));

                    // A black band around it, like everything in the game. The first turn is above the next ones
                    float cover = Inside(edge - 0.1, pixel) * isThere * free;
                    Paint(result, color * Inside(edge, pixel), cover);
                    free *= 1 - cover;
                }
            }

            // The fire that turns around the hole
            void ShowDisc (inout float4 result, float r, float angle, float pixel, float time)
            {
                float touched = smoothstep(0.55, 1, _Meal.y);
                float collapse = smoothstep(0.84, 1, _Meal.z);
                float wide = lerp(0.08 + 0.12 * _Meal.x * touched + 1.05 * smoothstep(0, 0.7, _Meal.z), 0.65, _Phase.z);
                wide = max(wide * (1 - 0.93 * collapse), 0.04);

                float s = (r - _Hole.x) / wide;
                float turned = angle - time * (2.6 + 2.5 * _Meal.z) + s * (1.2 + 2.6 * _Meal.z);
                float2 around = float2(cos(turned), sin(turned));
                float strands = InkNoise(around * 2.2 + float2(s * 4, 3)) * 0.6 + InkNoise(around * 5 + float2(s * 9, 9)) * 0.4;
                float inner = 1 - saturate(s);
                float edge = r - _Hole.x - wide * (0.72 + 0.5 * strands);
                float isThere = step(0, s) * smoothstep(0, 0.25, _Hole.y);
                float blur = pixel * 6 / wide;

                float3 color = lerp(float3(0.95, 0.38, 0.02), float3(1, 0.74, 0.18), Step(strands + inner * 0.5, 0.62, blur));
                color = lerp(color, float3(1, 0.96, 0.82), Step(strands + inner * 0.6, 0.88, blur));
                Paint(result, color * Inside(edge, pixel), Inside(edge - 0.12, pixel) * isThere);
            }

            // First a thin line that shows where the ray will come out, then the ray. It ends on the shield
            void ShowJet (inout float4 result, float2 p, float pixel, float time)
            {
                float2 q = Turn(p, _Jet.x);
                float isAhead = step(0, q.x) * step(q.x, _Jet.y);
                float dashes = step(0.45, frac(q.x * 0.9 - time * 3));
                Paint(result, float3(1, 0.8, 0.3), Stroke(q.y, max(0.07, pixel * 1.5), pixel) * dashes * isAhead * _Jet.w);

                float wide = _Jet.z * (0.96 + 0.04 * sin(q.x * 3 - time * 22));
                float isOn = step(0.005, _Jet.z);
                float edge = abs(q.y) - wide;
                float v = q.y / max(wide, 0.01);
                float inner = 1 - abs(v);
                float strands = InkNoise(float2(v * 3 + 5, q.x * 0.55 - time * 13)) * 0.6 + InkNoise(float2(v * 7 + 2, q.x - time * 23)) * 0.4;
                float blur = pixel * 5 / max(wide, 0.02);

                float3 color = lerp(float3(0.95, 0.36, 0.02), float3(1, 0.72, 0.16), Step(strands + inner * 0.5, 0.52, blur));
                color = lerp(color, float3(1, 0.97, 0.86), Step(strands + inner * 0.75, 0.9, blur));
                color = lerp(color, float3(1, 0.86, 0.5), Stroke(edge + 0.03, 0.07, pixel));
                result.rgb += GammaToLinearSpace(float3(1, 0.72, 0.2) * 0.3 * exp(-max(edge, 0) * 1.6)) * isAhead * isOn;
                Paint(result, color * Inside(edge, pixel), Inside(edge - 0.14, pixel) * isAhead * isOn);

                // It splashes where something stops it
                float2 splash = q - float2(_Jet.y, 0);
                float size = wide * (1.1 + 0.5 * InkNoise(float2(atan2(splash.y, splash.x) * 2.5 + 9, time * 14)));
                float drop = length(splash * float2(1.7, 0.8)) - size;
                Paint(result, float3(1, 0.72, 0.16), Inside(drop, pixel) * isOn);
                Paint(result, float3(1, 0.97, 0.86), Inside(drop + wide * 0.35, pixel) * isOn);
            }

            // The Sun while it is eaten: a drop, then a crescent that breaks
            void ShowSun (inout float4 result, float2 p, float pixel, float time)
            {
                float radius = _Sun.z;
                float eaten = _Meal.z;
                float2 o = p - float2(_Sun.x, 0);
                float r = length(p);
                float angle = atan2(p.y, p.x);

                float away = max(length(o), 0.001);
                float bent = smoothstep(0, 0.28, eaten);
                float tip = _Meal.w * 0.7 * (1 - bent);
                float2 drop = o / (1 + tip * pow(max(0, -o.x / away), 8));
                drop *= 1 + 0.01 * _Meal.w * sin(atan2(o.y, o.x) * 5 + time * 5);
                float lead = angle * 0.55 * eaten * (angle > 0 ? 1.0 : -0.8);
                float2 crescent = float2((r - _Sun.x + lead) * (1 + 0.35 * eaten), angle * _Sun.x / (1 + 7.5 * pow(eaten, 0.75)));
                float2 q = lerp(drop, crescent, bent);
                float broken = smoothstep(0.42, 0.8, eaten) * radius * (0.25 + 0.75 * sin(angle * 5 + 1));

                // The shape is stretched: its edge must stay as thin everywhere
                float d = length(q) / radius;
                float edge = (d - 1) * radius + broken;
                edge /= clamp(length(float2(ddx(edge), ddy(edge))) * 1.3 / pixel, 0.12, 3);

                float heat = _Sun.w;
                float3 light = GetHeatColor(heat);
                float3 bright = lerp(light, float3(1, 0.985, 0.93), 0.72);
                float3 deep = lerp(float3(0.62, 0.06, 0), float3(0.85, 0.24, 0), smoothstep(0.2, 0.5, heat));
                float scale = pow(radius, 0.45);
                float edgeInk = 0.1 * (Ink(q * 0.8 / scale, 5, time * 0.05 + 4) - 0.45);
                float core = 0.3 + 0.42 * smoothstep(0.35, 0.9, heat);
                float3 color = lerp(deep, light, Hard(edgeInk * 1.3 - d, -0.96));
                color = lerp(color, lerp(light, bright, 0.55), Hard(edgeInk - d, -core - 0.13));
                color = lerp(color, bright, Hard(edgeInk - d, -core));
                float2 lace = Lace(q, radius, time * 0.04, 0.36);
                color = lerp(color, float3(0.01, 0.006, 0.004), lace.y);
                color = lerp(color, lerp(deep, bright, 0.15), lace.x);
                color *= Inside(edge, pixel);
                color = lerp(color, lerp(light, bright, 0.35), Stroke(edge + 0.02, 0.085, pixel));
                Paint(result, color, Inside(edge - 0.13, pixel));
            }

            // Flat rings and a white flash: the quasar is born
            void ShowBirth (inout float4 result, float r, float pixel)
            {
                float time = _Phase.y;
                float left = exp(-time * 1.5);
                float grown = 1 - exp(-time * 1.15);
                float isOut = step(_Hole.x, r);
                Paint(result, 1, isOut * Stroke(r - _Hole.x - 24 * grown, 2.2 * left, pixel) * left * 1.6);
                Paint(result, float3(1, 0.72, 0.16), isOut * Stroke(r - _Hole.x - 17 * grown, 1.3 * left, pixel) * left * 1.5);
                Paint(result, float3(0.95, 0.28, 0.02), isOut * Stroke(r - _Hole.x - 12 * grown, 0.7 * left, pixel) * left * 1.4);
                Paint(result, 1, 1.25 * exp(-time * 7) * _Flash);
            }

            float4 frag (v2f i) : SV_Target
            {
                float2 p = i.place;
                float time = _Time.y;
                float r = length(p);
                float pixel = max(fwidth(p.x) * 1.3, 0.0001);
                float2 seen = Turn(p, _Sun.y);
                float collapse = smoothstep(0.84, 1, _Meal.z) * step(_Phase.y, 0);
                float4 result = 0;

                if (_Jet.z + _Jet.w > 0) ShowJet(result, p, pixel, time);
                if (_Meal.x > 0) ShowFire(result, seen, pixel, time);
                if (_Hole.y > 0) ShowDisc(result, r, atan2(p.y, p.x), pixel, time);
                if (_Phase.w > 0.5) ShowSun(result, seen, pixel, time);
                else if (_Meal.x > 0) result *= 1 - Inside(length(seen - float2(_Sun.x, 0)) - _Sun.z - 0.05, pixel);

                // The hole itself is under this picture
                result *= 1 - Inside(r - _Hole.x, pixel);
                Paint(result, lerp(float3(0.8, 0.5, 0.7), float3(1, 0.88, 0.6), _Hole.y), Stroke(r - _Hole.x + 0.02, 0.07 + 0.07 * _Hole.y, pixel) * smoothstep(0, 0.3, _Hole.y));

                // All the fire falls at once
                if (collapse > 0)
                {
                    for (int k = 0; k < 3; k++)
                    {
                        float fall = frac(collapse * 1.6 + k / 3.0);
                        float circle = lerp(8, _Hole.x, fall * fall * (3 - 2 * fall));
                        Paint(result, float3(1, 0.8, 0.36), step(_Hole.x, r) * Stroke(r - circle, 0.03 + 0.1 * fall, pixel) * fall * smoothstep(0, 0.5, collapse) * 0.8);
                    }
                }
                if (_Phase.x > 0)
                {
                    Paint(result, 0, _Phase.x);
                    Paint(result, 1, Inside(r - 0.05 - 0.02 * sin(time * 40), pixel) * _Phase.x);
                }
                if (_Phase.y >= 0) ShowBirth(result, r, pixel);
                return result;
            }
            ENDCG
        }
    }
}
