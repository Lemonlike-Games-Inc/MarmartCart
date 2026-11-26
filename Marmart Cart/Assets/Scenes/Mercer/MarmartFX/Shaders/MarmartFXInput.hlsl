#ifndef MARMARTFX_INPUT_INCLUDED
#define MARMARTFX_INPUT_INCLUDED

// Shared material inputs for every MarmartFX/* shader. All shaders use the exact same
// UnityPerMaterial layout so materials can switch between styles and stay SRP-Batcher friendly.

#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

CBUFFER_START(UnityPerMaterial)
    float4 _BaseMap_ST;
    half4 _BaseColor;
    half _Cutoff;
    half4 _ShadowColor;
    half4 _DeepShadowColor;
    half _ShadeThreshold;
    half _DeepShadeThreshold;
    half _ShadeSoftness;
    half _ReceiveShadowStrength;
    half _AmbientStrength;
    half _AddLightBands;
    half4 _SpecularColor;
    half _SpecularSize;
    half _SpecularSoftness;
    half4 _RimColor;
    half _RimThreshold;
    half _RimSoftness;
    half _RimLightAlign;
    float4 _EmissionMap_ST;
    half4 _EmissionColor;
    half4 _OutlineColor;
    float _OutlineWidth;
    half _OutlineAlbedoMix;

    // Candy Pop
    half _CandySaturation;
    half4 _CandyTopTint;
    half4 _CandyBottomTint;
    half _CandyGradientHeight;
    half _CandyGradientStrength;
    half4 _CandySheenColor;
    half _CandySheenWidth;

    // Toy Plastic
    half _ToyRampSteps;
    half _ToyGloss;
    half _ToyReflection;
    half4 _ToySecondSpecColor;

    // Comic Halftone
    half _ComicDotScale;
    half4 _ComicDotColor;
    half _ComicDotStrength;
    half _ComicHatchStrength;
    half _ComicFlatten;

    // Art styles (hand drawn, oil, watercolor, scribble, retro, pixel, poster, neon)
    half _ArtScale;
    half _ArtStrength;
    half4 _ArtColor;
    half _ArtParam;
    half _ArtFps;
CBUFFER_END

TEXTURE2D(_BaseMap);     SAMPLER(sampler_BaseMap);
TEXTURE2D(_EmissionMap); SAMPLER(sampler_EmissionMap);

void ApplyAlphaClip(float2 uv)
{
    #if defined(_ALPHATEST_ON)
    half a = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, uv).a * _BaseColor.a;
    clip(a - _Cutoff);
    #endif
}

// Global "store closed" darkness set by MarmartFXLightMood (0 = unchanged). Dims ambient, reflections and fog.
float _MarmartFXDarken;
half HS_AmbDim() { return 1.0h - saturate((half)_MarmartFXDarken); }
// Set to 1 by MarmartFXLightMood to switch reflections off (0 = unchanged).
float _MarmartFXNoReflections;
half HS_ReflDim() { return HS_AmbDim() * (1.0h - saturate((half)_MarmartFXNoReflections)); }
// 0 = hard toon bands for point/spot lights, 1 = smooth round falloff.
float _MarmartFXLightSoftness;

// World-space light mask set by MarmartFXLightMood: slow drifting value noise that breaks up the
// pools of the store lamps so lit areas have soft uneven patches (strength 0 = off).
float _MarmartFXLightMaskStrength;
float _MarmartFXLightMaskScale;
float _MarmartFXLightMaskSpeed;
float HS_Hash21(float2 p) { p = frac(p * float2(123.34, 456.21)); p += dot(p, p + 45.32); return frac(p.x * p.y); }
float HS_ValueNoise(float2 p)
{
    float2 i = floor(p); float2 f = frac(p); f = f * f * (3.0 - 2.0 * f);
    float a = HS_Hash21(i), b = HS_Hash21(i + float2(1, 0)), c = HS_Hash21(i + float2(0, 1)), d = HS_Hash21(i + float2(1, 1));
    return lerp(lerp(a, b, f.x), lerp(c, d, f.x), f.y);
}
half HS_LightMask(float3 positionWS)
{
    float k = saturate(_MarmartFXLightMaskStrength);
    if (k <= 0.0) return 1.0h;
    float2 p = positionWS.xz / max(_MarmartFXLightMaskScale, 0.5);
    float t = _Time.y * _MarmartFXLightMaskSpeed;
    float n = HS_ValueNoise(p + float2(t, t * 0.6)) * 0.6
            + HS_ValueNoise(p * 2.3 - float2(t * 0.7, -t)) * 0.3
            + HS_ValueNoise(p * 5.1 + t * 0.4) * 0.1;
    n = smoothstep(0.2, 0.8, n);
    return (half)lerp(1.0, lerp(0.15, 1.35, n), k);
}

#endif
