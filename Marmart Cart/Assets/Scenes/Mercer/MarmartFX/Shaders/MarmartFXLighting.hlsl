#ifndef MARMARTFX_LIGHTING_INCLUDED
#define MARMARTFX_LIGHTING_INCLUDED

// Shared forward-pass plumbing for the party shaders (include after MarmartFXInput.hlsl).

#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

struct HSAttributes
{
    float4 positionOS : POSITION;
    float3 normalOS   : NORMAL;
    float2 uv         : TEXCOORD0;
    UNITY_VERTEX_INPUT_INSTANCE_ID
};

struct HSVaryings
{
    float4 positionCS : SV_POSITION;
    float2 uv         : TEXCOORD0;
    float3 positionWS : TEXCOORD1;
    float3 normalWS   : TEXCOORD2;
    half   fogFactor  : TEXCOORD3;
    UNITY_VERTEX_INPUT_INSTANCE_ID
    UNITY_VERTEX_OUTPUT_STEREO
};

HSVaryings HSVert(HSAttributes v)
{
    HSVaryings o = (HSVaryings)0;
    UNITY_SETUP_INSTANCE_ID(v);
    UNITY_TRANSFER_INSTANCE_ID(v, o);
    UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
    VertexPositionInputs pos = GetVertexPositionInputs(v.positionOS.xyz);
    o.positionCS = pos.positionCS;
    o.positionWS = pos.positionWS;
    o.normalWS = TransformObjectToWorldNormal(v.normalOS);
    o.uv = TRANSFORM_TEX(v.uv, _BaseMap);
    o.fogFactor = ComputeFogFactor(pos.positionCS.z);
    return o;
}

half4 HS_SampleBase(float2 uv)
{
    half4 c = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, uv) * _BaseColor;
    #if defined(_ALPHATEST_ON)
    clip(c.a - _Cutoff);
    #endif
    return c;
}

Light HS_MainLight(float3 positionWS)
{
    float4 shadowCoord = TransformWorldToShadowCoord(positionWS);
    return GetMainLight(shadowCoord, positionWS, half4(1, 1, 1, 1));
}

half HS_ReceivedShadow(Light light)
{
    return lerp(1.0h, smoothstep(0.4h, 0.6h, light.shadowAttenuation), _ReceiveShadowStrength) * light.distanceAttenuation;
}

half HS_Step(half x, half threshold, half softness)
{
    return smoothstep(threshold - softness, threshold + softness, x);
}

half HS_Rim(half3 N, half3 V, half3 L)
{
    half rim = HS_Step(1.0h - saturate(dot(N, V)), _RimThreshold, _RimSoftness);
    half side = saturate(dot(N, L) * 0.5h + 0.5h);
    return rim * lerp(1.0h, side, _RimLightAlign);
}

half HS_Spec(half3 N, half3 V, half3 L)
{
    half3 H = SafeNormalize(L + V);
    half edge = 1.0h - _SpecularSize * _SpecularSize;
    return HS_Step(saturate(dot(N, H)), edge, _SpecularSoftness) * step(0.001h, _SpecularSize);
}

half3 HS_BandedLight(Light light, half3 N, half3 albedo)
{
    // Band on the light actually arriving (intensity x attenuation), not on attenuation alone:
    // URP's inverse-square falloff makes attenuation tiny for lights placed high up, so a strong
    // ceiling spot used to fall below the first band and never lit the floor.
    half lum = max(max(light.color.r, light.color.g), max(light.color.b, 1e-4h));
    half3 hue = light.color / lum;
    half energy = saturate(dot(N, light.direction)) * light.distanceAttenuation * light.shadowAttenuation * lum;
    half bands = (smoothstep(0.03h, 0.06h, energy) + smoothstep(0.3h, 0.36h, energy) + smoothstep(0.8h, 0.9h, energy)) / 3.0h;
    // Smooth alternative: soft round pool that fades out gradually and saturates instead of clipping.
    half smoothE = 1.0h - exp(-energy * 1.6h);
    bands = lerp(bands, smoothE, saturate((half)_MarmartFXLightSoftness));
    return albedo * hue * bands * 1.2h * _AddLightBands;
}

// Point / spot (and extra directional) lights, banded.
float _MarmartFXZoneMask;   // 1 = lamps act as a mask over the original lighting
float _MarmartFXDarkLevel;  // brightness kept where no lamp reaches (mask mode)
float _MarmartFXMaskGain;   // how quickly a lamp's pool saturates to full brightness
float _MarmartFXMaskTint;   // how much the lamp colour tints the lit area

half3 HS_AdditionalLights(float3 positionWS, float4 positionCS, half3 N, half3 albedo)
{
    half3 c = 0;
    if (_MarmartFXZoneMask > 0.5) return c;
    // URP 17 Forward+ does not set _ADDITIONAL_LIGHTS, so also accept the Forward+/cluster paths.
    #if defined(_ADDITIONAL_LIGHTS) || defined(USE_FORWARD_PLUS) || defined(USE_CLUSTER_LIGHT_LOOP)
    half4 shadowMask = half4(1, 1, 1, 1);
    InputData inputData = (InputData)0;
    inputData.positionWS = positionWS;
    inputData.normalWS = N;
    inputData.normalizedScreenSpaceUV = GetNormalizedScreenSpaceUV(positionCS);
    uint pixelLightCount = GetAdditionalLightsCount();

    #if defined(USE_FORWARD_PLUS) || defined(USE_CLUSTER_LIGHT_LOOP)
    #if defined(URP_FP_DIRECTIONAL_LIGHTS_COUNT)
    for (uint dirIndex = 0; dirIndex < min(URP_FP_DIRECTIONAL_LIGHTS_COUNT, MAX_VISIBLE_LIGHTS); dirIndex++)
    {
        Light dirLight = GetAdditionalLight(dirIndex, positionWS, shadowMask);
        c += HS_BandedLight(dirLight, N, albedo);
    }
    #endif
    #endif

    LIGHT_LOOP_BEGIN(pixelLightCount)
        Light addLight = GetAdditionalLight(lightIndex, positionWS, shadowMask);
        addLight.distanceAttenuation *= HS_LightMask(positionWS);
        c += HS_BandedLight(addLight, N, albedo);
    LIGHT_LOOP_END
    #endif
    return c;
}

// "Special" lights (MarmartFXSpecialLight, or lights named Special*): uploaded as arrays by
// MarmartFXLightMood and added AFTER the darkening, so they glow in their own colour in dark areas.
#define MFX_MAX_SPECIAL 16
float4 _MFXSpecialPos[MFX_MAX_SPECIAL];   // xyz position, w range
float4 _MFXSpecialCol[MFX_MAX_SPECIAL];   // rgb colour * intensity
float4 _MFXSpecialDir[MFX_MAX_SPECIAL];   // xyz spot direction, w cos(outer angle) (-2 = point light)
float4 _MFXSpecialCone[MFX_MAX_SPECIAL];  // x cos(inner angle)
float _MFXSpecialCount;

half3 HS_SpecialLights(float3 positionWS)
{
    half3 acc = 0;
    int n = (int)min(_MFXSpecialCount, MFX_MAX_SPECIAL);
    for (int i = 0; i < n; i++)
    {
        float3 d = positionWS - _MFXSpecialPos[i].xyz;
        float r = max(_MFXSpecialPos[i].w, 0.01);
        float a = saturate(1.0 - dot(d, d) / (r * r));
        a *= a;                                                    // smooth round falloff
        if (_MFXSpecialDir[i].w > -1.5)
        {
            float c = dot(normalize(d), _MFXSpecialDir[i].xyz);
            a *= smoothstep(_MFXSpecialDir[i].w, max(_MFXSpecialCone[i].x, _MFXSpecialDir[i].w + 0.001), c);
        }
        acc += _MFXSpecialCol[i].rgb * a;
    }
    return acc;
}

// Mask mode: the scene keeps its original (daytime) shading inside the lamp pools and fades
// smoothly to _MarmartFXDarkLevel outside them. Pools are round (point/spot attenuation).
half3 HS_ApplyZoneMask(half3 color, float3 positionWS, float4 positionCS)
{
    if (_MarmartFXZoneMask < 0.5) return color;
    half sum = 0; half3 tintAcc = 0;
    #if defined(_ADDITIONAL_LIGHTS) || defined(USE_FORWARD_PLUS) || defined(USE_CLUSTER_LIGHT_LOOP)
    half4 shadowMask = half4(1, 1, 1, 1);
    InputData inputData = (InputData)0;
    inputData.positionWS = positionWS;
    inputData.normalizedScreenSpaceUV = GetNormalizedScreenSpaceUV(positionCS);
    uint pixelLightCount = GetAdditionalLightsCount();
    LIGHT_LOOP_BEGIN(pixelLightCount)
        Light l = GetAdditionalLight(lightIndex, positionWS, shadowMask);
        half lum = max(max(l.color.r, l.color.g), max(l.color.b, 1e-4h));
        half e = l.distanceAttenuation * lum;
        sum += e;
        tintAcc += (l.color / lum) * e;
    LIGHT_LOOP_END
    #endif
    half lit = 1.0h - exp(-sum * max((half)_MarmartFXMaskGain, 0.01h));
    half3 tint = sum > 1e-4h ? tintAcc / sum : half3(1, 1, 1);
    tint = lerp(half3(1, 1, 1), tint, saturate((half)_MarmartFXMaskTint) * lit);
    half3 baseCol = color;
    color = color * lerp((half)_MarmartFXDarkLevel, 1.0h, lit) * tint;
    return color + baseCol * HS_SpecialLights(positionWS);
}

half3 HS_Emission(float2 uv)
{
    return SAMPLE_TEXTURE2D(_EmissionMap, sampler_EmissionMap, uv).rgb * _EmissionColor.rgb;
}

#endif
