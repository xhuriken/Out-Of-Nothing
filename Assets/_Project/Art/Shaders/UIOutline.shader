// The round shapes of the menus, like the balls and the machines: rings, dots and lines are one round rectangle, filled or not.
// It can also change from a ball to a machine: the ball splits in four, and the four balls weld into the corners of the machine.
Shader "OutOfNothing/UIOutline"
{
    Properties
    {
        [HideInInspector] _MainTex ("Sprite", 2D) = "white" {}
        _Stencil ("Mark of the dust under it", Float) = 1
        _StencilMask ("Bits of the mark", Float) = 1
    }
    SubShader
    {
        Tags { "Queue" = "Transparent" "RenderType" = "Transparent" "IgnoreProjector" = "True" }
        Cull Off
        ZWrite Off
        ZTest [unity_GUIZTestMode]
        Blend One OneMinusSrcAlpha

        // Only on the dust, like the texts
        Stencil
        {
            Ref [_Stencil]
            ReadMask [_StencilMask]
            Comp Equal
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
                float4 look : TEXCOORD1;  // x: radius of the corners, y: thickness, z: opacity of the inside, w: 0 for a ball, 1 for a machine, -1 for a plain shape
            };

            struct v2f
            {
                float4 pos : SV_POSITION;
                fixed4 color : COLOR;
                float4 shape : TEXCOORD0;
                float4 look : TEXCOORD1;
            };

            v2f vert (appdata v)
            {
                v2f o;
                o.pos = UnityObjectToClipPos(v.vertex);
                o.color = v.color;
                o.shape = v.shape;
                o.look = v.look;
                return o;
            }

            float Box (float2 place, float2 halfSize, float radius)
            {
                float2 past = abs(place) - halfSize + radius;
                return length(max(past, 0)) + min(max(past.x, past.y), 0) - radius;
            }

            // Joins two shapes like two drops
            float Weld (float a, float b, float k)
            {
                float h = max(k - abs(a - b), 0) / k;
                return min(a, b) - h * h * k * 0.25;
            }

            // Distance to the ball that becomes a machine. "size" is its half size
            float Change (float2 place, float size, float t, out float detail)
            {
                float split = smoothstep(0, 0.55, t);
                float weld = smoothstep(0.42, 0.95, t);
                float ball = lerp(size, size * 0.3, split);
                float corner = (size * 0.94 - size * 0.3) * split;
                float sticky = size * (0.02 + 1.6 * split * (1 - split));

                float d = length(place - corner) - ball;
                d = Weld(d, length(place + corner) - ball, sticky);
                d = Weld(d, length(place - float2(corner, -corner)) - ball, sticky);
                d = Weld(d, length(place - float2(-corner, corner)) - ball, sticky);

                float body = size * 0.94 * weld;
                d = Weld(d, Box(place, body, min(size * 0.3, body)) + (1 - weld) * size * 1.4, size * 0.02 + size * 0.5 * weld * (1 - weld));

                // The bolts of a machine, from its corners to its middle
                float2 bolt = abs(place);
                float along = clamp((bolt.x + bolt.y) * 0.5, size * 0.42, size * 0.66);
                detail = length(bolt - along) - size * 0.085 * smoothstep(0.8, 1, t);
                return d;
            }

            fixed4 frag (v2f i) : SV_Target
            {
                float2 place = i.shape.xy;
                float2 halfSize = i.shape.zw;
                float smallest = min(halfSize.x, halfSize.y);
                float pixel = max(length(ddy(place)), 0.0001);
                float thickness = i.look.y;
                float change = i.look.w;

                float detail = 1000;
                float side;
                if (change < -0.5) side = Box(place, halfSize, min(i.look.x, smallest));
                else
                {
                    side = Change(place, smallest, saturate(change), detail);
                    thickness = lerp(thickness, smallest * 0.17, smoothstep(0, 0.6, change));
                }

                float inside = saturate(0.5 - side / pixel);
                float ring = saturate(0.5 - (abs(side + thickness * 0.5) - thickness * 0.5) / pixel);
                float bolts = saturate(0.5 - detail / pixel) * (change > 0.8);

                float lit = max(max(ring, bolts), inside * i.look.z);
                // The changing one is dark inside, like the balls and the machines
                float alpha = (change < -0.5 ? lit : max(lit, inside)) * i.color.a;
                return fixed4(i.color.rgb * lit * i.color.a, alpha);
            }
            ENDCG
        }
    }
}
