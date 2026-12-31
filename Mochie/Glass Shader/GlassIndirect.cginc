#ifndef GLASS_INDIRECT_INCLUDED
#define GLASS_INDIRECT_INCLUDED

#ifndef TEXTURE2D_ARGS
#define TEXTURE2D_ARGS(textureName, samplerName) Texture2D textureName, SamplerState samplerName
#define TEXTURE2D_PARAM(textureName, samplerName) textureName, samplerName
#define SAMPLE_TEXTURE2D(textureName, samplerName, coord2) textureName.Sample(samplerName, coord2)
#endif

// The lightmap's sampler only works where the lightmap is read
#if defined(BAKERY_RNM) || !defined(LIGHTMAP_ON)
    SamplerState sampler_linear_clamp;
    #define GLASS_LIGHTMAP_SAMPLER sampler_linear_clamp
#else
    #define GLASS_LIGHTMAP_SAMPLER samplerunity_Lightmap
#endif
Texture2D _RNM0, _RNM1, _RNM2;
float4 _RNM0_TexelSize;

#define GRAYSCALE float3(0.2125, 0.7154, 0.0721)

#include "../Common/Bicubic.cginc"

float4 SampleShadowMaskBicubic(float2 uv){
    #ifdef SHADER_API_D3D11
        return SampleLightmapTexBicubic(TEXTURE2D_PARAM(unity_ShadowMask, samplerunity_ShadowMask), uv);
    #else
        return SAMPLE_TEXTURE2D(unity_ShadowMask, samplerunity_ShadowMask, uv);
    #endif
}

float4 SampleLightmapBicubic(float2 uv){
    #ifdef SHADER_API_D3D11
        return SampleLightmapTexBicubic(TEXTURE2D_PARAM(unity_Lightmap, samplerunity_Lightmap), uv);
    #else
        return SAMPLE_TEXTURE2D(unity_Lightmap, samplerunity_Lightmap, uv);
    #endif
}

float4 SampleLightmapDirBicubic(float2 uv){
    #ifdef SHADER_API_D3D11
        return SampleLightmapTexBicubic(TEXTURE2D_PARAM(unity_LightmapInd, samplerunity_Lightmap), uv);
    #else
        return SAMPLE_TEXTURE2D(unity_LightmapInd, samplerunity_Lightmap, uv);
    #endif
}

float4 SampleDynamicLightmapBicubic(float2 uv){
    #ifdef SHADER_API_D3D11
        return SampleLightmapTexBicubic(TEXTURE2D_PARAM(unity_DynamicLightmap, GLASS_LIGHTMAP_SAMPLER), uv);
    #else
        return SAMPLE_TEXTURE2D(unity_DynamicLightmap, GLASS_LIGHTMAP_SAMPLER, uv);
    #endif
}

float4 SampleDynamicLightmapDirBicubic(float2 uv){
    #ifdef SHADER_API_D3D11
        return SampleLightmapTexBicubic(TEXTURE2D_PARAM(unity_DynamicDirectionality, GLASS_LIGHTMAP_SAMPLER), uv);
    #else
        return SAMPLE_TEXTURE2D(unity_DynamicDirectionality, GLASS_LIGHTMAP_SAMPLER, uv);
    #endif
}

void BakeryRNMLightmapAndSpecular(inout half3 lightMap, float2 lightmapUV, inout half3 directSpecular, float3 normalTS, float3 viewDirTS, float3 viewDir, half roughness)
{
    // normalTS.g *= -1; // might not be needed anymore
    float3 rnm0 = DecodeLightmap(_RNM0.SampleLevel(GLASS_LIGHTMAP_SAMPLER, lightmapUV, 0));
    float3 rnm1 = DecodeLightmap(_RNM1.SampleLevel(GLASS_LIGHTMAP_SAMPLER, lightmapUV, 0));
    float3 rnm2 = DecodeLightmap(_RNM2.SampleLevel(GLASS_LIGHTMAP_SAMPLER, lightmapUV, 0));

    const float3 rnmBasis0 = float3(0.816496580927726f, 0.0f, 0.5773502691896258f);
    const float3 rnmBasis1 = float3(-0.4082482904638631f, 0.7071067811865475f, 0.5773502691896258f);
    const float3 rnmBasis2 = float3(-0.4082482904638631f, -0.7071067811865475f, 0.5773502691896258f);

    lightMap =    saturate(dot(rnmBasis0, normalTS)) * rnm0
                + saturate(dot(rnmBasis1, normalTS)) * rnm1
                + saturate(dot(rnmBasis2, normalTS)) * rnm2;

    #if defined(BAKERY_LMSPEC)
        float3 viewDirT = -normalize(viewDirTS);
        float3 dominantDirT = rnmBasis0 * dot(rnm0, GRAYSCALE) +
                                rnmBasis1 * dot(rnm1, GRAYSCALE) +
                                rnmBasis2 * dot(rnm2, GRAYSCALE);

        float3 dominantDirTN = normalize(dominantDirT);
        half3 specColor = saturate(dot(rnmBasis0, dominantDirTN)) * rnm0 +
                            saturate(dot(rnmBasis1, dominantDirTN)) * rnm1 +
                            saturate(dot(rnmBasis2, dominantDirTN)) * rnm2;

        half3 halfDir = Unity_SafeNormalize(dominantDirTN - viewDirT);
        half NoH = saturate(dot(normalTS, halfDir));
        half spec = GGXTerm(NoH, roughness);
        directSpecular += spec * specColor;
    #endif
}

void BakerySHLightmapAndSpecular(inout half3 lightMap, float2 lightmapUV, inout half3 directSpecular, float3 normalWS, float3 viewDir, half roughness)
{
    half3 L0 = lightMap;
    float3 nL1x = _RNM0.SampleLevel(GLASS_LIGHTMAP_SAMPLER, lightmapUV, 0) * 2.0 - 1.0;
    float3 nL1y = _RNM1.SampleLevel(GLASS_LIGHTMAP_SAMPLER, lightmapUV, 0) * 2.0 - 1.0;
    float3 nL1z = _RNM2.SampleLevel(GLASS_LIGHTMAP_SAMPLER, lightmapUV, 0) * 2.0 - 1.0;
    float3 L1x = nL1x * L0 * 2.0;
    float3 L1y = nL1y * L0 * 2.0;
    float3 L1z = nL1z * L0 * 2.0;

    lightMap = L0 + normalWS.x * L1x + normalWS.y * L1y + normalWS.z * L1z;

    #ifdef BAKERY_LMSPEC
        float3 dominantDir = float3(dot(nL1x, GRAYSCALE), dot(nL1y, GRAYSCALE), dot(nL1z, GRAYSCALE));
        float3 halfDir = Unity_SafeNormalize(normalize(dominantDir) + viewDir);
        half NoH = saturate(dot(normalWS, halfDir));
        half spec = GGXTerm(NoH, roughness);
        half3 sh = L0 + dominantDir.x * L1x + dominantDir.y * L1y + dominantDir.z * L1z;
        dominantDir = normalize(dominantDir);

        directSpecular += max(spec * sh, 0.0);
    #endif
}

void BakeryMonoSH(inout half3 diffuseColor, inout half3 specularColor, float3 dominantDir, float3 normalWorld, float3 viewDir, half roughness)
{
    half3 L0 = diffuseColor;

    float3 nL1 = dominantDir * 2 - 1;
    float3 L1x = nL1.x * L0 * 2;
    float3 L1y = nL1.y * L0 * 2;
    float3 L1z = nL1.z * L0 * 2;
    half3 sh;

    sh = L0 + normalWorld.x * L1x + normalWorld.y * L1y + normalWorld.z * L1z;

    diffuseColor = max(sh, 0.0);

    specularColor = 0;
    #ifdef BAKERY_LMSPEC
        dominantDir = nL1;
        float focus = saturate(length(dominantDir));
        half3 halfDir = Unity_SafeNormalize(normalize(dominantDir) + viewDir);
        half nh = saturate(dot(normalWorld, halfDir));
        half spec = GGXTerm(nh, roughness);

        sh = L0 + dominantDir.x * L1x + dominantDir.y * L1y + dominantDir.z * L1z;
        
        specularColor = max(spec * sh, 0.0);
    #endif
}

float3 GetUnitySH(float3 normal){
    #if IS_OPAQUE
        return max(0, ShadeSH9(float4(normal, 1)));
    #else
        return 1;
    #endif
}

#if defined(_LIGHTVOLUMES_ON)
float3 GetLightVolumeHighlight(float3 normal, float3 viewDir, float3 f0, float roughness){
    float3 highlight = 0;
    [branch]
    if (_LightVolumeSpecularity != 0)
        highlight = LightVolumeSpecularDominant(f0, 1-roughness, normal, viewDir, lightVolumeL0, lightVolumeL1r, lightVolumeL1g, lightVolumeL1b);
    return highlight;
}
#endif

float3 GetSH(float3 worldPos, float3 normal, float3 viewDir, float3 f0, float roughness, float3 vNormal){
    #if defined(_LIGHTVOLUMES_ON)
        [branch]
        if (_UdonLightVolumeEnabled == 1 && _LightVolumesToggle == 1){
            #if defined(_LIGHTVOLUMES_PERLIGHT_ON)
                LightVolumeSHSpecular(worldPos, lightVolumeL0, lightVolumeL1r, lightVolumeL1g, lightVolumeL1b, lvSpec, f0, 1-roughness, normal, viewDir, vNormal*_LightVolumeBias, 1);
            #else
                LightVolumeSH(worldPos, lightVolumeL0, lightVolumeL1r, lightVolumeL1g, lightVolumeL1b, vNormal*_LightVolumeBias, normal, 1);
                lvSpec = GetLightVolumeHighlight(normal, viewDir, f0, roughness);
            #endif
            [branch]
            if (_LightVolumeStrength < 1){
                float3 lvSH = LightVolumeEvaluate(normal, lightVolumeL0, lightVolumeL1r, lightVolumeL1g, lightVolumeL1b);
                float3 unitySH = GetUnitySH(normal);
                return lerp(unitySH, lvSH, _LightVolumeStrength);
            }
            else {
                return LightVolumeEvaluate(normal, lightVolumeL0, lightVolumeL1r, lightVolumeL1g, lightVolumeL1b);
            }
        }
        else {
            return GetUnitySH(normal);
        }
    #else
        return GetUnitySH(normal);
    #endif
}

float3 GetRealtimeIndirectLighting(float3 worldPos, float3 normal, float3 viewDir, float3 f0, float roughness, float3 vNormal){
    float3 indirectCol = 0;
    #if UNITY_LIGHT_PROBE_PROXY_VOLUME
        if (unity_ProbeVolumeParams.x == 1){
            indirectCol = max(0, SHEvalLinearL0L1_SampleProbeVolume(float4(normal, 1), worldPos));
        }
        else {
            indirectCol = GetSH(worldPos, normal, viewDir, f0, roughness, vNormal);
        }
    #else
        indirectCol = GetSH(worldPos, normal, viewDir, f0, roughness, vNormal);
    #endif
    return indirectCol;
}

void GetIndirectLighting(out float3 indirectCol, out float3 lmSpec, float4 lightmapUV, float3 normal, float3 normalts, float3 worldPos, float3 viewDir, float3 tangentViewDir, float roughness, float3 f0, float3 vNormal, float atten) {
    indirectCol = 1;
    lmSpec = 0;

    #if defined(LIGHTMAP_ON) || defined(DYNAMICLIGHTMAP_ON)
        #if defined(LIGHTMAP_ON)
            #if defined(_BICUBIC_SAMPLING_ON)
                indirectCol = DecodeLightmap(SampleLightmapBicubic(lightmapUV));
                #if defined(DIRLIGHTMAP_COMBINED) || defined(BAKERY_MONOSH)
                    float4 lightmapDir = SampleLightmapDirBicubic(lightmapUV);
                #endif
            #else
                indirectCol = DecodeLightmap(UNITY_SAMPLE_TEX2D(unity_Lightmap, lightmapUV));
                #if defined(DIRLIGHTMAP_COMBINED) || defined(BAKERY_MONOSH)
                    float4 lightmapDir = UNITY_SAMPLE_TEX2D_SAMPLER(unity_LightmapInd, unity_Lightmap, lightmapUV);
                #endif
            #endif

            float bakeryLMSpecRough = saturate(roughness + _BakeryLMSpecRoughness);
            bakeryLMSpecRough = max(0.004, bakeryLMSpecRough * bakeryLMSpecRough);
            #if defined(BAKERY_MONOSH)
                BakeryMonoSH(indirectCol, lmSpec, lightmapDir, normal, viewDir, bakeryLMSpecRough);
            #elif defined(BAKERY_RNM)
                BakeryRNMLightmapAndSpecular(indirectCol, lightmapUV, lmSpec, normalts, tangentViewDir, viewDir, bakeryLMSpecRough);
            #elif defined(BAKERY_SH)
                BakerySHLightmapAndSpecular(indirectCol, lightmapUV, lmSpec, normal, viewDir, bakeryLMSpecRough);
            #else
                #if defined(DIRLIGHTMAP_COMBINED)
                    indirectCol = DecodeDirectionalLightmap(indirectCol, lightmapDir, normal);
                #endif
            #endif

            #if defined(LIGHTMAP_SHADOW_MIXING) && !defined(SHADOWS_SHADOWMASK) && defined(SHADOWS_SCREEN)
                indirectCol = SubtractMainLightWithRealtimeAttenuationFromLightmap(indirectCol, atten, 0, normal);
            #endif
        #else
            indirectCol = 0;
        #endif

        #if defined(DYNAMICLIGHTMAP_ON)
            if (_IgnoreRealtimeGI != 1){
                #if defined(_BICUBIC_SAMPLING_ON)
                    float4 realtimeColorTex = SampleDynamicLightmapBicubic(lightmapUV.zw);
                #else
                    float4 realtimeColorTex = unity_DynamicLightmap.Sample(GLASS_LIGHTMAP_SAMPLER, lightmapUV.zw);
                #endif
                float3 realtimeColor = DecodeRealtimeLightmap(realtimeColorTex);
                #if defined(DIRLIGHTMAP_COMBINED)
                    #if defined(_BICUBIC_SAMPLING_ON)
                        float4 realtimeDirTex = SampleDynamicLightmapDirBicubic(lightmapUV.zw);
                    #else
                        float4 realtimeDirTex = unity_DynamicDirectionality.Sample(GLASS_LIGHTMAP_SAMPLER, lightmapUV.zw);
                    #endif
                    indirectCol += DecodeDirectionalLightmap(realtimeColor, realtimeDirTex, normal);
                #else
                    indirectCol += realtimeColor;
                #endif
            }
        #endif

        #if defined(_LIGHTVOLUMES_ON)
            [branch]
            if (_UdonLightVolumeEnabled == 1 && _AdditiveLightVolumesToggle == 1 && _LightVolumesToggle == 1){
                #if defined(_LIGHTVOLUMES_PERLIGHT_ON)
                    LightVolumeAdditiveSHSpecular(worldPos, lightVolumeL0, lightVolumeL1r, lightVolumeL1g, lightVolumeL1b, lvSpec, f0, 1-roughness, normal, viewDir, vNormal*_LightVolumeBias, 1);
                #else
                    LightVolumeAdditiveSH(worldPos, lightVolumeL0, lightVolumeL1r, lightVolumeL1g, lightVolumeL1b, vNormal*_LightVolumeBias, normal, 1);
                    lvSpec = GetLightVolumeHighlight(normal, viewDir, f0, roughness);
                #endif
                indirectCol += LightVolumeEvaluate(normal, lightVolumeL0, lightVolumeL1r, lightVolumeL1g, lightVolumeL1b) * _AdditiveLightVolumeStrength;
            }
        #endif
        
    #else
        indirectCol = GetRealtimeIndirectLighting(worldPos, normal, viewDir, f0, roughness, vNormal);
    #endif
}

#endif // GLASS_INDIRECT_INCLUDED