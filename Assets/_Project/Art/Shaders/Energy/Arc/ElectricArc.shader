// Draws the electric arcs. ElectricArc.cginc gives them their shape and moves it.
Shader "OutOfNothing/ElectricArc"
{
    Properties
    {
        _Drift ("How fast the path moves", Range(0, 4)) = 1
        _StrikeRate ("New paths per second", Range(0, 6)) = 0.9
        _StrikeLight ("Light of a new path", Range(0, 4)) = 0.75
        _PulseSpeed ("Speed of the energy along the arc", Range(0, 20)) = 7
        _PulseGap ("Distance between two pulses of energy", Range(0.5, 10)) = 3.5
        [HDR] _Hot ("Color where the energy is", Color) = (1, 0.9, 0.5, 1)
        _Core ("Thickness of the main thread (part of the ribbon)", Range(0, 1)) = 0.11
        _Thread ("Thickness of the thin thread (part of the ribbon)", Range(0, 1)) = 0.045
        _Glow ("Light around the main thread", Range(0, 1)) = 0.3
    }
    SubShader
    {
        Tags { "Queue" = "Transparent" "RenderType" = "Transparent" "IgnoreProjector" = "True" }
        Cull Off
        ZWrite Off
        Blend One OneMinusSrcAlpha

        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.0
            #include "UnityCG.cginc"
            #include "ElectricArc.cginc"

            struct v2f
            {
                float4 pos : SV_POSITION;
                fixed4 color : COLOR;
                float3 light : TEXCOORD0; // x: place across the ribbon (-1 to 1), y: heat (0 to 1), z: 1 if energy flows
                float2 path : TEXCOORD1;  // x: distance along the arc, y: seed
            };

            float _StrikeLight;
            float _PulseSpeed;
            float _PulseGap;
            fixed4 _Hot;
            float _Core;
            float _Thread;
            float _Glow;

            v2f vert (appdata v)
            {
                ArcPoint p = GetArcPoint(v, 1.0);

                // Energy runs from one end to the other
                float pulse = frac((p.distance - _Time.y * _PulseSpeed) / _PulseGap + Random(p.seed));
                pulse = saturate(1.0 - abs(pulse - 0.5) * 5.0);
                float heat = saturate(exp(-p.age * 9.0) * _StrikeLight + pulse * pulse * 0.6);

                v2f o;
                o.pos = mul(UNITY_MATRIX_VP, float4(p.world, 0.0, 1.0));
                o.color = v.color;
                o.light = float3(sign(v.place.y), heat, v.end.w);
                o.path = float2(p.distance, p.seed);
                return o;
            }

            // Light of a thread that crackles inside the ribbon
            float DrawThread (float across, float offset, float thickness, float blur)
            {
                return 1.0 - smoothstep(thickness - blur, thickness + blur, abs(across - offset));
            }

            fixed4 frag (v2f i) : SV_Target
            {
                float across = i.light.x;
                float heat = i.light.y;
                float isActive = i.light.z;
                float blur = fwidth(across);

                // The sharp details are drawn here, so they do not need more points in the mesh
                float time = _Time.y * _Drift;
                float mainOffset = Zigzag(i.path.x * 6.5 + time * 9.0 + i.path.y) * 0.3 * isActive;
                float thinOffset = Zigzag(i.path.x * 3.1 - time * 7.0 + i.path.y * 2.3) * 0.9;

                float core = DrawThread(across, mainOffset, _Core * (1.0 + 0.6 * heat), blur);
                float thread = DrawThread(across, thinOffset, _Thread, blur) * isActive * (0.35 + 0.65 * heat);
                float edge = saturate(1.0 - abs(across));
                float glow = saturate(1.0 - abs(across - mainOffset)) * edge * edge * _Glow * isActive * (0.5 + heat);

                // Yellow turns to white where the energy is. The glow adds its light to what is behind it
                float3 color = lerp(i.color.rgb, _Hot.rgb, max(core * heat, thread * 0.5) * isActive);
                float light = saturate(core + thread) + glow;
                return fixed4(color * (i.color.a * light * (1.0 + 0.5 * heat * isActive)), i.color.a * core);
            }
            ENDCG
        }
    }
}
