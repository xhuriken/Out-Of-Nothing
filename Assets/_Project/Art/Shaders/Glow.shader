// The bloom of the game. It takes the place of the one of the Post Processing package, with the same passes and the same settings: only what glows changes.
// Every hue gives the same amount of light. White and yellow are the brightest for the eye: with the rule of the package they flooded the screen,
// and a color a bit less vivid, like the brown one, did not glow at all. The threshold of the settings is not used.
Shader "Hidden/OutOfNothing/Glow"
{
    HLSLINCLUDE

        #include "Packages/com.unity.postprocessing/PostProcessing/Shaders/StdLib.hlsl"
        #include "Packages/com.unity.postprocessing/PostProcessing/Shaders/Colors.hlsl"
        #include "Packages/com.unity.postprocessing/PostProcessing/Shaders/Sampling.hlsl"

        // Glow of a pure red. The others are measured from it
        #define COLOR_GLOW 0.12
        #define RED_LIGHT 0.2126
        #define EVENNESS 0.8
        #define MAX_GLOW 0.16

        // Part of it that white keeps: texts and frames are there to be read, not to light
        #define WHITE_SHARE 0.4

        // The ground does not glow under the first one. A color has all its glow from the second one
        #define DARK 0.05
        #define VIVID 0.7

        // How much of the glow goes to the next size, twice as wide. It stays around what glows: the package adds every size whole, which veils the whole screen
        #define SPREAD 0.6

        // The suns, the flashes and the shocks go over 1
        #define HDR_GLOW 0.6

        TEXTURE2D_SAMPLER2D(_MainTex, sampler_MainTex);
        TEXTURE2D_SAMPLER2D(_BloomTex, sampler_BloomTex);

        float4 _MainTex_TexelSize;
        float _SampleScale;
        float4 _Params; // x: the most a color can have

        half4 GetGlow(half4 color)
        {
            color = min(_Params.x, SafeHDR(color));
            half peak = max(max(color.r, color.g), max(color.b, 1e-4));
            half3 hue = color.rgb / peak;
            half vividness = 1.0 - min(hue.r, min(hue.g, hue.b));

            half glow = min(MAX_GLOW, COLOR_GLOW * pow(RED_LIGHT / Luminance(hue), EVENNESS)) * lerp(WHITE_SHARE, 1.0, vividness);
            return half4(hue * (glow * smoothstep(DARK, VIVID, peak) + HDR_GLOW * max(0.0, peak - 1.0)), 1.0);
        }

        half4 FragGlow13(VaryingsDefault i) : SV_Target
        {
            return GetGlow(DownsampleBox13Tap(TEXTURE2D_PARAM(_MainTex, sampler_MainTex), i.texcoord, _MainTex_TexelSize.xy));
        }

        half4 FragGlow4(VaryingsDefault i) : SV_Target
        {
            return GetGlow(DownsampleBox4Tap(TEXTURE2D_PARAM(_MainTex, sampler_MainTex), i.texcoord, _MainTex_TexelSize.xy));
        }

        half4 FragDownsample13(VaryingsDefault i) : SV_Target
        {
            return DownsampleBox13Tap(TEXTURE2D_PARAM(_MainTex, sampler_MainTex), i.texcoord, _MainTex_TexelSize.xy);
        }

        half4 FragDownsample4(VaryingsDefault i) : SV_Target
        {
            return DownsampleBox4Tap(TEXTURE2D_PARAM(_MainTex, sampler_MainTex), i.texcoord, _MainTex_TexelSize.xy);
        }

        half4 FragUpsampleTent(VaryingsDefault i) : SV_Target
        {
            half4 wide = UpsampleTent(TEXTURE2D_PARAM(_MainTex, sampler_MainTex), i.texcoord, _MainTex_TexelSize.xy, _SampleScale);
            return wide * SPREAD + SAMPLE_TEXTURE2D(_BloomTex, sampler_BloomTex, i.texcoordStereo);
        }

        half4 FragUpsampleBox(VaryingsDefault i) : SV_Target
        {
            half4 wide = UpsampleBox(TEXTURE2D_PARAM(_MainTex, sampler_MainTex), i.texcoord, _MainTex_TexelSize.xy, _SampleScale);
            return wide * SPREAD + SAMPLE_TEXTURE2D(_BloomTex, sampler_BloomTex, i.texcoordStereo);
        }

    ENDHLSL

    // The package calls the passes by their numbers
    SubShader
    {
        Cull Off ZWrite Off ZTest Always

        Pass // 0
        {
            HLSLPROGRAM
            #pragma vertex VertDefault
            #pragma fragment FragGlow13
            ENDHLSL
        }

        Pass // 1
        {
            HLSLPROGRAM
            #pragma vertex VertDefault
            #pragma fragment FragGlow4
            ENDHLSL
        }

        Pass // 2
        {
            HLSLPROGRAM
            #pragma vertex VertDefault
            #pragma fragment FragDownsample13
            ENDHLSL
        }

        Pass // 3
        {
            HLSLPROGRAM
            #pragma vertex VertDefault
            #pragma fragment FragDownsample4
            ENDHLSL
        }

        Pass // 4
        {
            HLSLPROGRAM
            #pragma vertex VertDefault
            #pragma fragment FragUpsampleTent
            ENDHLSL
        }

        Pass // 5
        {
            HLSLPROGRAM
            #pragma vertex VertDefault
            #pragma fragment FragUpsampleBox
            ENDHLSL
        }
    }
}
