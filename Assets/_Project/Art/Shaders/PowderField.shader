// Draws the shape of the mist in a small texture, once a frame: how far each place is out of it, and how much it hides what is written on it.
// The shape is made of contours, whose points PowderGraphic moves. All the rest of the menus reads this texture, so there is only one mist.
Shader "Hidden/OutOfNothing/PowderField"
{
    Properties
    {
        _MainTex ("Last frame", 2D) = "black" {}
    }
    SubShader
    {
        Cull Off
        ZWrite Off
        ZTest Always

        Pass
        {
            CGPROGRAM
            #pragma vertex vert_img
            #pragma fragment frag
            #pragma target 3.0
            #include "UnityCG.cginc"

            float GetClearness (float2 place) { return 0; }

            #include "Powder.cginc"

            // The same as in PowderGraphic
            static const uint Points = 12;
            static const int Left = 0;
            static const int Right = 1;
            static const int Sheet = 2;
            static const int Hole = 3;
            static const float Nowhere = 5000;

            // Two parts of the mist that are nearer than this melt into each other
            static const float Blend = 70;

            // A cover starts this far around what it hides
            static const float CoverEdge = 50;

            // Part of the time of a cover that one place takes to hide, and part of its order that is random
            static const float CoverSoft = 0.45;
            static const float CoverNoise = 0.35;

            // A point pushes the smoke this far around, and the smoke goes no farther than this
            static const float PushReach = 170;
            static const float MaxPush = 320;

            sampler2D _MainTex;

            float4 _PowderPoints[48]; // xy: place, zw: speed
            float4 _PowderBodies; // How far each contour goes past its points
            float4 _PowderCovers[4]; // xy: lower left corner, zw: upper right corner
            float4 _PowderCoverAmounts;
            float4 _PowderCoverWays[4]; // Where what they hide goes, zero for nowhere
            float4 _PowderFlow; // x: how far a speed pushes the smoke in this frame, y: what is left of the last push
            float4 _PowderEdge; // x: how far the edges wave, y: size of the waves, z: how much of the mist has left, w: size of the holes it leaves

            // How far a place is out of a contour, negative inside
            float GetContour (float2 place, int body)
            {
                float nearest = 1e10;
                float side = 1;
                for (uint i = 0; i < Points; i++)
                {
                    float2 from = _PowderPoints[body * Points + i].xy;
                    float2 way = _PowderPoints[body * Points + (i + 1) % Points].xy - from;
                    float2 toPlace = place - from;
                    float2 away = toPlace - way * saturate(dot(toPlace, way) / max(dot(way, way), 0.001));
                    nearest = min(nearest, dot(away, away));
                    bool isOver = place.y >= from.y;
                    bool isUnder = place.y < from.y + way.y;
                    bool isLeft = way.x * toPlace.y > way.y * toPlace.x;
                    if ((isOver && isUnder && isLeft) || (!isOver && !isUnder && !isLeft)) side = -side;
                }
                return side * sqrt(nearest) - _PowderBodies[body];
            }

            float Join (float one, float other)
            {
                float part = saturate(0.5 + 0.5 * (other - one) / Blend);
                return lerp(other, one, part) - Blend * part * (1 - part);
            }

            // How much a cover hides a place. It dissolves by patches, from a side to the other if it has a way
            float GetCover (float2 place, int k, float patches)
            {
                float4 area = _PowderCovers[k];
                float2 way = _PowderCoverWays[k].xy;
                float2 past = max(area.xy - place, place - area.zw);
                float along = saturate(0.5 + dot((place - (area.xy + area.zw) * 0.5) / max(area.zw - area.xy, 1), way));
                float order = lerp(patches, along, dot(way, way) > 0 ? 1 - CoverNoise : 0);
                float hidden = saturate((_PowderCoverAmounts[k] * (1 + CoverSoft) - order) / CoverSoft);
                return hidden * (1 - saturate(max(past.x, past.y) / CoverEdge));
            }

            // Speed of the contours around a place
            float2 GetSpeed (float2 place)
            {
                float2 speed = 0;
                float total = 0.4;
                for (uint i = 0; i < Points * 4; i++)
                {
                    float2 away = (place - _PowderPoints[i].xy) / PushReach;
                    float near = 1 / (1 + dot(away, away));
                    near *= near;
                    speed += _PowderPoints[i].zw * near;
                    total += near;
                }
                return speed / total;
            }

            float4 frag (v2f_img i) : SV_Target
            {
                float2 place = i.uv * _PowderSize.xy;
                float sheet = max(GetContour(place, Sheet), -GetContour(place, Hole));
                float clearness = Join(Join(GetContour(place, Left), GetContour(place, Right)), sheet);

                // The edges wave slowly, with large billows and small tongues
                float2 wave = place / _PowderEdge.y;
                float billow = Fold(wave * 0.0034 + 3.1, _PowderClock.w, 3) - 0.36;
                float tongue = Noise(wave * 0.021 + float2(_PowderClock.w * 0.11, 7.3)) - 0.5;
                clearness += _PowderEdge.x * (1.7 * billow + 0.7 * tongue);

                // It leaves from its edges, and by holes that grow everywhere
                float left = _PowderEdge.z;
                if (left > 0)
                {
                    float hole = Mist(place / _PowderEdge.w + 340, _PowderClock.w * 0.3) - 0.5;
                    clearness += left * _PowderClouds.z + left * (1 - left) * 4 * 330 * hole;
                }

                float cover = 0;
                if (any(_PowderCoverAmounts > 0))
                {
                    float patches = saturate((Mist(place / _PowderEdge.w + 910, _PowderClock.w * 0.3) - 0.25) * 2);
                    for (int k = 0; k < 4; k++) cover = max(cover, GetCover(place, k, patches));
                }

                float2 push = (tex2Dlod(_MainTex, float4(i.uv, 0, 0)).zw + GetSpeed(place) * _PowderFlow.x) * _PowderFlow.y;
                push *= min(1, MaxPush / max(length(push), 1));
                return float4(clamp(clearness, -Nowhere, Nowhere), cover, push);
            }
            ENDCG
        }
    }
}
