#ifndef MOCHIE_SHADOWS_INCLUDED
#define MOCHIE_SHADOWS_INCLUDED

#include "UnityCG.cginc"

#if (defined(UNITY_PASS_FORWARDBASE) || defined(UNITY_PASS_FORWARDADD)) && defined(SHADOWS_SCREEN)
    #undef SHADOWS_SCREEN
    #define MOCHIE_SCREEN_SHADOWS
#endif

#if defined(UNITY_PASS_FORWARDBASE) || defined(UNITY_PASS_FORWARDADD)

#if defined(MOCHIE_SCREEN_SHADOWS)
    #if defined(UNITY_NO_SCREENSPACE_SHADOWS)
        UNITY_DECLARE_SHADOWMAP(_ShadowMapTexture);
    #elif defined(UNITY_STEREO_INSTANCING_ENABLED) || defined(UNITY_STEREO_MULTIVIEW_ENABLED)
        Texture2DArray _ShadowMapTexture;
        #define MOCHIE_SAMPLE_SCREEN_SHADOW(ss, uv) _ShadowMapTexture.SampleLevel(ss, float3(uv, (float)unity_StereoEyeIndex), 0).r
    #else
        Texture2D _ShadowMapTexture;
        #define MOCHIE_SAMPLE_SCREEN_SHADOW(ss, uv) _ShadowMapTexture.SampleLevel(ss, uv, 0).r
    #endif
#elif defined(SPOT)
    UNITY_DECLARE_SHADOWMAP(_ShadowMapTexture);
    float4 _ShadowOffsets[4];
    float4 _ShadowMapTexture_TexelSize;
    #define SHADOWMAPSAMPLER_DEFINED
    #define SHADOWMAPSAMPLER_AND_TEXELSIZE_DEFINED
#endif

#include "UnityShadowLibrary.cginc"

half GetShadowFade(float3 worldPos){
    float zDist = dot(_WorldSpaceCameraPos - worldPos, UNITY_MATRIX_V[2].xyz);
    float fadeDist = UnityComputeShadowFadeDistance(worldPos, zDist);
    return UnityComputeShadowFade(fadeDist);
}

half MixShadows(half realtime, half baked, half fade){
    #if defined(LIGHTMAP_SHADOW_MIXING)
        realtime = saturate(realtime + fade);
        return min(realtime, baked);
    #else
        return lerp(realtime, baked, fade);
    #endif
}

#if defined(MOCHIE_SCREEN_SHADOWS)
half SampleDirectionalShadow(float3 worldPos, float4 screenPos, SamplerState screenSampler){
    #if defined(UNITY_NO_SCREENSPACE_SHADOWS)
        float4 shadowCoord = mul(unity_WorldToShadow[0], float4(worldPos, 1));
        half shadow = UNITY_SAMPLE_SHADOW(_ShadowMapTexture, shadowCoord.xyz);
        return _LightShadowData.r + shadow * (1-_LightShadowData.r);
    #else
        return MOCHIE_SAMPLE_SCREEN_SHADOW(screenSampler, screenPos.xy / screenPos.w);
    #endif
}
#elif defined(SPOT)
half SampleSpotShadow(float4 shadowCoord){
    float3 coord = shadowCoord.xyz / shadowCoord.w;
    half shadow;
    [branch]
    if (SHADOWS_SOFT){
        #if defined(SHADER_API_MOBILE)
            half4 shadows;
            shadows.x = UNITY_SAMPLE_SHADOW(_ShadowMapTexture, coord + _ShadowOffsets[0].xyz);
            shadows.y = UNITY_SAMPLE_SHADOW(_ShadowMapTexture, coord + _ShadowOffsets[1].xyz);
            shadows.z = UNITY_SAMPLE_SHADOW(_ShadowMapTexture, coord + _ShadowOffsets[2].xyz);
            shadows.w = UNITY_SAMPLE_SHADOW(_ShadowMapTexture, coord + _ShadowOffsets[3].xyz);
            shadow = dot(shadows, 0.25f);
        #else
            float3 receiverPlaneDepthBias = UnityGetReceiverPlaneDepthBias(coord, 1.0f);
            shadow = UnitySampleShadowmap_PCF3x3(float4(coord, 1), receiverPlaneDepthBias);
        #endif
    }
    else {
        shadow = UNITY_SAMPLE_SHADOW(_ShadowMapTexture, coord);
    }
    return lerp(_LightShadowData.r, 1.0f, shadow);
}
#elif defined(SHADOWS_CUBE)
half SamplePointShadow(float3 vec){
    #if defined(SHADOWS_CUBE_IN_DEPTH_TEX)
        float3 absVec = abs(vec);
        float dominantAxis = max(max(absVec.x, absVec.y), absVec.z);
        dominantAxis = max(0.00001, dominantAxis - _LightProjectionParams.z);
        dominantAxis *= _LightProjectionParams.w;
        float mydist = -_LightProjectionParams.x + _LightProjectionParams.y/dominantAxis;
        #if defined(UNITY_REVERSED_Z)
            mydist = 1.0 - mydist;
        #endif
        half shadow;
        [branch]
        if (SHADOWS_SOFT){
            float z = 1.0/128.0;
            float4 shadowVals;
            shadowVals.x = UNITY_SAMPLE_TEXCUBE_SHADOW(_ShadowMapTexture, float4(vec+float3( z, z, z), mydist));
            shadowVals.y = UNITY_SAMPLE_TEXCUBE_SHADOW(_ShadowMapTexture, float4(vec+float3(-z,-z, z), mydist));
            shadowVals.z = UNITY_SAMPLE_TEXCUBE_SHADOW(_ShadowMapTexture, float4(vec+float3(-z, z,-z), mydist));
            shadowVals.w = UNITY_SAMPLE_TEXCUBE_SHADOW(_ShadowMapTexture, float4(vec+float3( z,-z,-z), mydist));
            shadow = dot(shadowVals, 0.25);
        }
        else {
            shadow = UNITY_SAMPLE_TEXCUBE_SHADOW(_ShadowMapTexture, float4(vec, mydist));
        }
        return lerp(_LightShadowData.r, 1.0, shadow);
    #else
        return UnitySampleShadowmap(vec);
    #endif
}
#endif

#if defined(SPOT) || defined(SHADOWS_CUBE)
half GetLocalLightShadows(float3 worldPos, half baked){
    half fade = GetShadowFade(worldPos);
    half realtime = 1;
    bool fadedOut = false;
    #if defined(UNITY_FAST_COHERENT_DYNAMIC_BRANCHING) && !defined(LIGHTMAP_SHADOW_MIXING)
        fadedOut = SHADOWS_SOFT && fade >= (1.0f - 1e-2f);
    #endif
    [branch]
    if (!fadedOut){
        #if defined(SPOT)
            realtime = SampleSpotShadow(mul(unity_WorldToShadow[0], float4(worldPos, 1)));
        #else
            realtime = SamplePointShadow(worldPos - _LightPositionRange.xyz);
        #endif
    }
    return MixShadows(realtime, baked, fade);
}
#endif

// UnityComputeForwardShadows
half GetForwardShadows(float2 lightmapUV, float3 worldPos, float4 screenPos, SamplerState screenSampler){
    half baked = UnitySampleBakedOcclusion(lightmapUV, worldPos);
    half shadows = baked;
    #if defined(MOCHIE_SCREEN_SHADOWS)
        shadows = MixShadows(SampleDirectionalShadow(worldPos, screenPos, screenSampler), baked, GetShadowFade(worldPos));
    #elif defined(SPOT)
        [branch]
        if (SHADOWS_DEPTH)
            shadows = GetLocalLightShadows(worldPos, baked);
    #elif defined(SHADOWS_CUBE)
        shadows = GetLocalLightShadows(worldPos, baked);
    #endif
    return shadows;
}

#if defined(MOCHIE_SCREEN_SHADOWS) && !defined(UNITY_NO_SCREENSPACE_SHADOWS)
    #if defined(SHADOWS_SHADOWMASK) && !defined(SHADER_API_GLES)
        #define MOCHIE_TRANSFER_SHADOW(a, coord) {a._ShadowCoord.xy = coord * unity_LightmapST.xy + unity_LightmapST.zw; a._ShadowCoord.zw = ComputeScreenPos(a.pos).xy;}
        #define MOCHIE_SHADOW_ATTENUATION(a, worldPos) GetForwardShadows(a._ShadowCoord.xy, worldPos, float4(a._ShadowCoord.zw, 0.0, UNITY_SHADOW_W(a.pos.w)), MOCHIE_SHADOW_SAMPLER)
    #else
        #define MOCHIE_TRANSFER_SHADOW(a, coord) a._ShadowCoord = ComputeScreenPos(a.pos);
        #define MOCHIE_SHADOW_ATTENUATION(a, worldPos) GetForwardShadows(0, worldPos, a._ShadowCoord, MOCHIE_SHADOW_SAMPLER)
    #endif
#else
    #define MOCHIE_TRANSFER_SHADOW(a, coord) UNITY_TRANSFER_SHADOW(a, coord)
    #if defined(SHADOWS_SHADOWMASK)
        #define MOCHIE_SHADOW_ATTENUATION(a, worldPos) GetForwardShadows(a._ShadowCoord.xy, worldPos, 0, MOCHIE_SHADOW_SAMPLER)
    #else
        #define MOCHIE_SHADOW_ATTENUATION(a, worldPos) GetForwardShadows(0, worldPos, 0, MOCHIE_SHADOW_SAMPLER)
    #endif
#endif

// UNITY_LIGHT_ATTENUATION
#if defined(POINT)
    #define MOCHIE_LIGHT_ATTENUATION(destName, input, worldPos) \
        unityShadowCoord3 lightCoord = mul(unity_WorldToLight, unityShadowCoord4(worldPos, 1)).xyz; \
        fixed shadow = MOCHIE_SHADOW_ATTENUATION(input, worldPos); \
        fixed destName = tex2D(_LightTexture0, dot(lightCoord, lightCoord).rr).r * shadow;
#elif defined(SPOT)
    #define MOCHIE_LIGHT_ATTENUATION(destName, input, worldPos) \
        DECLARE_LIGHT_COORD(input, worldPos); \
        fixed shadow = MOCHIE_SHADOW_ATTENUATION(input, worldPos); \
        fixed destName = (lightCoord.z > 0) * UnitySpotCookie(lightCoord) * UnitySpotAttenuate(lightCoord.xyz) * shadow;
#elif defined(POINT_COOKIE)
    #define MOCHIE_LIGHT_ATTENUATION(destName, input, worldPos) \
        DECLARE_LIGHT_COORD(input, worldPos); \
        fixed shadow = MOCHIE_SHADOW_ATTENUATION(input, worldPos); \
        fixed destName = tex2D(_LightTextureB0, dot(lightCoord, lightCoord).rr).r * texCUBE(_LightTexture0, lightCoord).w * shadow;
#elif defined(DIRECTIONAL_COOKIE)
    #define MOCHIE_LIGHT_ATTENUATION(destName, input, worldPos) \
        DECLARE_LIGHT_COORD(input, worldPos); \
        fixed shadow = MOCHIE_SHADOW_ATTENUATION(input, worldPos); \
        fixed destName = tex2D(_LightTexture0, lightCoord).w * shadow;
#else
    #define MOCHIE_LIGHT_ATTENUATION(destName, input, worldPos) fixed destName = MOCHIE_SHADOW_ATTENUATION(input, worldPos);
#endif

#else

#define MOCHIE_TRANSFER_SHADOW(a, coord) UNITY_TRANSFER_SHADOW(a, coord)
#define MOCHIE_SHADOW_ATTENUATION(a, worldPos) UNITY_SHADOW_ATTENUATION(a, worldPos)
#define MOCHIE_LIGHT_ATTENUATION(destName, input, worldPos) UNITY_LIGHT_ATTENUATION(destName, input, worldPos)

#endif // UNITY_PASS_FORWARDBASE || UNITY_PASS_FORWARDADD

#endif // MOCHIE_SHADOWS_INCLUDED
