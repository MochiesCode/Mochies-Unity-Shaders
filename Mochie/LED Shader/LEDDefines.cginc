#ifndef LED_DEFINES_INCLUDED
#define LED_DEFINES_INCLUDED

#if defined(_ALPHAPREMULTIPLY_ON)
    #undef SHADOWS_SCREEN
    #undef SHADOWS_DEPTH
    #undef SHADOWS_SOFT
    #undef SHADOWS_CUBE
    #undef SHADOWS_SHADOWMASK
    #if defined(UNITY_PASS_FORWARDADD)
        #undef LIGHTMAP_SHADOW_MIXING
    #endif
#endif

#include "UnityCG.cginc"
#include "Lighting.cginc"
#include "UnityPBSLighting.cginc"
#if defined(UNITY_PASS_META)
    #include "UnityMetaPass.cginc"
#else
    #include "AutoLight.cginc"
#endif
#include "../Common/Utilities.cginc"

#if defined(_FLIPBOOK_MODE)
    UNITY_DECLARE_TEX2DARRAY(_Flipbook);
    float4 _Flipbook_TexelSize;
    float _FPS;
#endif

sampler2D _MainTex;
sampler2D _RGBSubPixelTex;
sampler2D _SpecGlossMap;
sampler2D _MetallicGlossMap;
sampler2D _DFG;
float4 _MainTex_ST;
float4 _MainTex_TexelSize;
float4 _texcoord2_ST;
float4 _RGBSubPixelTex_ST;
float4 _SpecGlossMap_ST;
float4 _MetallicGlossMap_ST;
float2 _UVScroll;
float3 _Color;
float _Glossiness;
float _Metallic;
int _IsAVProInput;
int _ShadingModel;
int _SpecularHighlightsToggle;
int _ReflectionsToggle;
float _SpecularHighlightStrength;
float _ReflectionStrength;

float _EmissionIntensity;
float _LightmapEmissionScale;
float _BoostThreshold;
float _BoostAmount;
float _Backlight;
float _NaNLmao;

#include "RGBSubPixel.cginc"

struct appdata {
    float4 vertex : POSITION;
    float3 normal : NORMAL;
    float4 texcoord : TEXCOORD0;
    float4 texcoord1 : TEXCOORD1;
    float4 texcoord2 : TEXCOORD2;
    UNITY_VERTEX_INPUT_INSTANCE_ID
};

void GetScreenSurface(float4 uvSurface, inout SurfaceOutputStandard o){
    #if defined(_SPECGLOSSMAP)
        o.Smoothness = 1-(tex2D(_SpecGlossMap, uvSurface.xy).r * _Glossiness);
    #else
        o.Smoothness = 1-_Glossiness;
    #endif
    #if defined(_METALLICGLOSSMAP)
        o.Metallic = tex2D(_MetallicGlossMap, uvSurface.zw).r * _Metallic;
    #else
        o.Metallic = _Metallic;
    #endif
}

#if !defined(_SPECGLOSSMAP) && !defined(_METALLICGLOSSMAP) && !defined(SHADER_API_MOBILE)
    #define BRDF_TERMS_PER_VERTEX
#endif

#if defined(BRDF_TERMS_PER_VERTEX) && defined(UNITY_PBS_USE_BRDF1) && UNITY_BRDF_GGX && !defined(SHADER_TARGET_SURFACE_ANALYSIS)
    #define LED_UNITY_BRDF
#endif

// Unity_GlossyEnvironment's
half GetReflectionMip(half perceptualRoughness){
    return perceptualRoughnessToMipmapLevel(perceptualRoughness * (1.7 - 0.7 * perceptualRoughness));
}

float4 GetUnityBRDFTerms(half smoothness, half metallic){
    half perceptualRoughness = SmoothnessToPerceptualRoughness(smoothness);
    float roughness = max(PerceptualRoughnessToRoughness(perceptualRoughness), 0.002);
    float4 terms;
    terms.x = GetReflectionMip(perceptualRoughness);
    terms.y = GetHighlightRoughness(roughness);
    #if defined(UNITY_COLORSPACE_GAMMA)
        terms.z = 1.0 - 0.28 * roughness * perceptualRoughness;
    #else
        terms.z = 1.0 / (roughness * roughness + 1.0);
    #endif
    terms.w = saturate(smoothness + (1 - OneMinusReflectivityFromMetallic(metallic)));
    return terms;
}

float4 GetFilamentBRDFTerms(half smoothness){
    half perceptualRoughness = SmoothnessToPerceptualRoughness(smoothness);
    return float4(GetReflectionMip(perceptualRoughness), GetHighlightRoughness(perceptualRoughness * perceptualRoughness), perceptualRoughness, 0);
}

float4 GetBRDFTerms(half smoothness, half metallic){
    return _ShadingModel == 1 ? GetFilamentBRDFTerms(smoothness) : GetUnityBRDFTerms(smoothness, metallic);
}

float3 LEDBoxProjection(float3 worldRefl, float3 worldPos, float4 cubemapCenter, float4 boxMin, float4 boxMax){
    UNITY_BRANCH
    if (cubemapCenter.w > 0.0){
        float3 nrdir = normalize(worldRefl);
        float3 rbminmax = ((nrdir > 0.0f) ? (boxMax.xyz - worldPos) : (boxMin.xyz - worldPos)) / nrdir;
        float fa = min(min(rbminmax.x, rbminmax.y), rbminmax.z);
        worldPos -= cubemapCenter.xyz;
        worldRefl = worldPos + nrdir * fa;
    }
    return worldRefl;
}

half3 LEDIndirectSpecular(UnityGIInput data, half3 reflDir, half mip){
    #if defined(UNITY_SPECCUBE_BOX_PROJECTION)
        half3 reflUVW = LEDBoxProjection(reflDir, data.worldPos, data.probePosition[0], data.boxMin[0], data.boxMax[0]);
    #else
        half3 reflUVW = reflDir;
    #endif
    half3 specular = DecodeHDR(UNITY_SAMPLE_TEXCUBE_LOD(unity_SpecCube0, reflUVW, mip), data.probeHDR[0]);
    #if defined(UNITY_SPECCUBE_BLENDING)
        float blendLerp = data.boxMin[0].w;
        UNITY_BRANCH
        if (blendLerp < 0.99999){
            #if defined(UNITY_SPECCUBE_BOX_PROJECTION)
                reflUVW = LEDBoxProjection(reflDir, data.worldPos, data.probePosition[1], data.boxMin[1], data.boxMax[1]);
            #endif
            half3 env1 = DecodeHDR(UNITY_SAMPLE_TEXCUBE_SAMPLER_LOD(unity_SpecCube1, unity_SpecCube0, reflUVW, mip), data.probeHDR[1]);
            specular = lerp(env1, specular, blendLerp);
        }
    #endif
    return specular;
}

#if defined(LED_UNITY_BRDF)
half3 LEDUnityBRDF(half3 specColor, float4 terms, float3 normal, float3 viewDir, UnityLight light, UnityIndirect gi, bool highlights){
    half nv = abs(dot(normal, viewDir));
    half3 color = 0;
    [branch]
    if (highlights){
        float3 halfDir = Unity_SafeNormalize(float3(light.dir) + viewDir);
        float nl = saturate(dot(normal, light.dir));
        float nh = saturate(dot(normal, halfDir));
        half lh = saturate(dot(light.dir, halfDir));
        float specularTerm = SmithJointGGXVisibilityTerm(nl, nv, terms.y) * GGXTerm(nh, terms.y) * UNITY_PI;
        #if defined(UNITY_COLORSPACE_GAMMA)
            specularTerm = sqrt(max(1e-4h, specularTerm));
        #endif
        specularTerm = max(0, specularTerm * nl);
        specularTerm *= any(specColor) ? 1.0 : 0.0;
        color = specularTerm * light.color * FresnelTerm(specColor, lh);
    }
    color += terms.z * gi.specular * FresnelLerp(specColor, terms.w, nv);
    return color;
}
#endif

half3 FilamentLED(half3 specColor, float4 terms, float3 normal, float3 viewDir, UnityLight light, UnityIndirect gi, bool highlights){
    float NdotV = abs(dot(normal, viewDir));
    half2 dfg = tex2Dlod(_DFG, float4(NdotV, terms.z, 0, 0)).xy;
    half3 energyCompensation = 1.0 + specColor * (1.0 / dfg.y - 1.0);
    half3 color = gi.specular * lerp(dfg.xxx, dfg.yyy, specColor) * energyCompensation;
    [branch]
    if (highlights){
        float roughness = terms.y;
        float3 halfDir = Unity_SafeNormalize(float3(light.dir) + viewDir);
        float NdotL = saturate(dot(normal, light.dir));
        float NdotH = saturate(dot(normal, halfDir));
        half LdotH = saturate(dot(light.dir, halfDir));
        float specularTerm = SmithJointGGXVisibilityTerm(NdotL, NdotV, roughness) * GGXTerm(NdotH, roughness) * UNITY_PI;
        #if defined(SHADER_API_MOBILE)
            specularTerm = clamp(specularTerm, 0, 100);
        #endif
        color += light.color * FresnelTerm(specColor, LdotH) * energyCompensation * specularTerm * NdotL;
    }
    return color;
}

inline half4 LightingLED(SurfaceOutputStandard s, float4 brdfTerms, float3 viewDir, UnityGI gi, bool highlights, bool reflections){
    s.Normal = normalize(s.Normal);
    half oneMinusReflectivity;
    half3 specColor;
    DiffuseAndSpecularFromMetallic(s.Albedo, s.Metallic, /*out*/ specColor, /*out*/ oneMinusReflectivity);
    half outputAlpha;
    half3 diffColor = PreMultiplyAlpha(0, s.Alpha, oneMinusReflectivity, /*out*/ outputAlpha);
    half4 c = 0;
    [branch]
    if (_ShadingModel == 1){
        [branch]
        if (highlights || reflections){
            #if !defined(BRDF_TERMS_PER_VERTEX)
                brdfTerms = GetFilamentBRDFTerms(s.Smoothness);
            #endif
            c.rgb = FilamentLED(specColor, brdfTerms, s.Normal, viewDir, gi.light, gi.indirect, highlights);
        }
    }
    else {
        #if defined(LED_UNITY_BRDF)
            [branch]
            if (highlights || reflections)
                c.rgb = LEDUnityBRDF(specColor, brdfTerms, s.Normal, viewDir, gi.light, gi.indirect, highlights);
        #else
            [branch]
            if (highlights){
                c = UNITY_BRDF_PBS(diffColor, specColor, oneMinusReflectivity, s.Smoothness, s.Normal, viewDir, gi.light, gi.indirect);
            }
            else {
                gi.light.color = 0;
                [branch]
                if (reflections)
                    c = UNITY_BRDF_PBS(diffColor, specColor, oneMinusReflectivity, s.Smoothness, s.Normal, viewDir, gi.light, gi.indirect);
            }
        #endif
    }
    c.a = outputAlpha;
    return c;
}

#endif
