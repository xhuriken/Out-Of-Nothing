// A straight part of a laser beam: a white core and two threads that turn around it. The quad is along x. See LaserMachine.cs.
Shader "OutOfNothing/LaserBeam"
{
    Properties
    {
        _BallColor ("Color", Color) = (1, 0.5, 0.04, 1)
        _Shape ("x: length, y: half width of the quad, z: strength of the beam, w: length before this part", Vector) = (10, 1, 1, 0)
        _Fade ("Brightness. x: of the beam, y: length of the fade at the end", Vector) = (1, 0, 0, 0)
    }
    SubShader
    {
        Tags { "Queue" = "Transparent" "RenderType" = "Transparent" "IgnoreProjector" = "True" }
        Cull Off
        ZWrite Off
        Blend One One

        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.0
            #include "UnityCG.cginc"

            struct v2f
            {
                float4 pos : SV_POSITION;
                float2 place : TEXCOORD0;
            };

            float4 _BallColor;
            float4 _Shape;
            float4 _Fade;

            v2f vert (appdata_base v)
            {
                v2f o;
                o.pos = UnityObjectToClipPos(v.vertex);
                o.place = float2(v.texcoord.x * _Shape.x, (v.texcoord.y * 2 - 1) * _Shape.y);
                return o;
            }

            fixed4 frag (v2f i) : SV_Target
            {
                float width = _Shape.z;
                float along = i.place.x + _Shape.w;
                float across = i.place.y;
                float d = abs(across);
                float thread = 0.16 * width * sin(along * 3.1 - _Time.y * 16);
                float pulse = 0.75 + 0.25 * sin(along - _Time.y * 11);

                float3 color = _BallColor.rgb * (1.1 * exp(-d * 8 / width) * pulse + 0.2 * exp(-d * 3 / width));
                color += 0.9 * exp(-d * d * 360 / (width * width));
                color += lerp(_BallColor.rgb, 1, 0.25) * (0.8 * (exp(-abs(across - thread) * 38 / width) + exp(-abs(across + thread) * 38 / width)));

                // The glow is gone at the sides of the quad, and at the end of a beam that hits nothing
                color *= _Fade.x * smoothstep(1, 0.7, d / _Shape.y);
                if (_Fade.y > 0) color *= smoothstep(0, _Fade.y, _Shape.x - i.place.x);
                return fixed4(GammaToLinearSpace(saturate(color)), 1);
            }
            ENDCG
        }
    }
}
