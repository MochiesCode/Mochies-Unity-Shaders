
float2 GetWorldCoords(float3 worldPos){
    float2 worldYZ = Rotate2D(worldPos.yz, -90);
    return _TexCoordSpaceSwizzle == 0 ? worldPos.xy : (_TexCoordSpaceSwizzle == 1 ? -worldPos.xz : worldYZ);
}

float GetMaxRoughness(){
    #if defined(_WORKFLOW_PACKED_ON)
        float maxRoughness = _PackedRoughnessStrength;
    #else
        float maxRoughness = _Roughness;
    #endif
    return _GSAAToggle == 1 ? max(maxRoughness, _GSAAStrength) : maxRoughness;
}

void ApplyGSAA(float3 normal, inout float roughness){
    if (_GSAAToggle == 1){
        float3 normalDDX = ddx(normal);
        float3 normalDDY = ddy(normal); 
        float dotX = dot(normalDDX, normalDDX);
        float dotY = dot(normalDDY, normalDDY);
        float base = saturate(max(dotX, dotY));
        roughness = max(roughness, pow(base, 0.333)*_GSAAStrength);
    }
}

#if defined(_STOCHASTIC_SAMPLING_ON)
    float _StochasticSharpness;
    static float2 stochasticUV;
    static StochasticSharpData stochasticData;
#endif

void InitializeStochasticSampling(float2 baseColorUV){
    #if defined(_STOCHASTIC_SAMPLING_ON)
        stochasticUV = baseColorUV;
        stochasticData = GetStochasticSharpData(baseColorUV, _StochasticSharpness);
    #endif
}

float4 SampleTexture(sampler2D tex, float2 uv){
    #if defined(_STOCHASTIC_SAMPLING_ON)
        float4 texSample;
        [branch]
        if (any(uv != stochasticUV))
            texSample = tex2DstochSharp(tex, uv, _StochasticSharpness);
        else
            texSample = tex2DstochSharp(tex, stochasticData);
        return texSample;
    #else
        return tex2D(tex, uv);
    #endif
}

float4 SampleTexture(Texture2D tex, SamplerState ss, float2 uv){
    #if defined(_STOCHASTIC_SAMPLING_ON)
        float4 texSample;
        [branch]
        if (any(uv != stochasticUV))
            texSample = tex2DstochSharp(tex, ss, uv, _StochasticSharpness);
        else
            texSample = tex2DstochSharp(tex, ss, stochasticData);
        return texSample;
    #else
        return MOCHIE_SAMPLE_TEX2D_SAMPLER(tex, ss, uv);
    #endif
}

float FadeShadows (float3 worldPos, float atten) {
    #if HANDLE_SHADOWS_BLENDING_IN_GI
        float viewZ = dot(_WorldSpaceCameraPos - worldPos, UNITY_MATRIX_V[2].xyz);
        float shadowFadeDistance = UnityComputeShadowFadeDistance(worldPos, viewZ);
        float shadowFade = UnityComputeShadowFade(shadowFadeDistance);
        atten = saturate(atten + shadowFade);
    #endif
    return atten;
}

float3 ShadeSH9(float3 normal){
    return max(0, ShadeSH9(float4(normal,1)));
}

float3 GetFlipbookNormals(v2f i, float4 uvGrad, inout float flipbookBase, float mask){
    float2 scale = float2(_XScale, _YScale);
    rainStrength = _Strength * mask;
    return GetDropletFlipbookNormal(_RainSheet, ScaleOffsetUV(i.uv, scale, 0), uvGrad * scale.xyxy, _Columns, _Rows, _Speed, _Strength, mask, flipbookBase);
}

float4 GetEmission(v2f i, float3 viewDir, float3 normalMap, float roughness){
    float4 emission = 0;
    #if defined(_EMISSION_ON)
        float4 emissMult = float4(pow(_EmissionColor.rgb, 2.2) * _EmissionStrength, 1);
        #if !defined(META_PASS) && !defined(TWO_PASS_TRANSPARENCY) && defined(GLASS_MOBILE)
            float3 uvViewDir = i.tangentViewDir;
            if (_TexCoordSpace == 1)
                uvViewDir = float3(GetWorldCoords(viewDir), dot(viewDir, normalize(i.normal)));
            float2 parallaxOffset = uvViewDir.xy * (-_EmissionParallaxDepth * 0.1 / max(abs(uvViewDir.z), 1e-5));
            emission = tex2D(_EmissionMap, TRANSFORM_TEX(i.uv, _EmissionMap) + parallaxOffset) * emissMult;
        #elif !defined(META_PASS) && !defined(TWO_PASS_TRANSPARENCY)
            float2 offset = normalMap * _Refraction * 0.05;
            float3 uvViewDir = i.tangentViewDir;
            if (_TexCoordSpace == 1)
                uvViewDir = float3(GetWorldCoords(viewDir), dot(viewDir, normalize(i.normal)));
            float2 parallaxOffset = uvViewDir.xy * (-_EmissionParallaxDepth * 0.1 / max(abs(uvViewDir.z), 1e-5));
            float2 emissUV = TRANSFORM_TEX(i.uv, _EmissionMap) + (offset * _EmissionParallaxDepth) + parallaxOffset;
            float blurRadius = _Blur * roughness * max(0, _EmissionParallaxDepth) * 0.035;
            float2 dx = ddx(emissUV);
            float2 dy = ddy(emissUV);
            bool quadBlurred = false;
            [branch]
            if (_Blur * GetMaxRoughness() * _EmissionParallaxDepth > 0)
                quadBlurred = BlurQuadAny(blurRadius > 0);
            [branch]
            if (quadBlurred)
                emission = BlurTexGradQuad(_EmissionMap, emissUV, blurRadius, _BlurSamples, dx, dy, i.pos.xy) * emissMult;
            else
                emission = tex2Dgrad(_EmissionMap, emissUV, dx, dy) * emissMult;
        #else
            float2 emissUV = TRANSFORM_TEX(i.uv, _EmissionMap);
            emission = tex2D(_EmissionMap, emissUV) * emissMult;
        #endif
    #endif
    return emission;
}

void ApplyExtraDroplets(v2f i, float4 uvGrad, inout float3 rainNormal, inout float flipbookBase, float mask){
    float2 scale = float2(_XScale, _YScale);
    ApplyDynamicDroplets(_DropletMask, ScaleOffsetUV(i.uv, scale, 0), uvGrad * scale.xyxy, _DynamicDroplets, _Strength, _Speed, mask, rainNormal, flipbookBase);
}

float3 BoxProjection(float3 dir, float3 pos, float4 cubePos, float3 boxMin, float3 boxMax){
    #ifdef UNITY_SPECCUBE_BOX_PROJECTION
        UNITY_BRANCH
        if (cubePos.w > 0){
            float3 factors = ((dir > 0 ? boxMax : boxMin) - pos) / dir;
            float scalar = min(min(factors.x, factors.y), factors.z);
            dir = dir * scalar + (pos - cubePos);
        }
    #endif
    return dir;
}

float3 GetWorldReflections(float3 reflDir, float3 worldPos, float roughness){
    float3 baseReflDir = reflDir;
    roughness *= 1.7-0.7*roughness;
    reflDir = BoxProjection(reflDir, worldPos, unity_SpecCube0_ProbePosition, unity_SpecCube0_BoxMin, unity_SpecCube0_BoxMax);
    float4 envSample0 = UNITY_SAMPLE_TEXCUBE_LOD(unity_SpecCube0, reflDir, roughness * UNITY_SPECCUBE_LOD_STEPS);
    float3 p0 = DecodeHDR(envSample0, unity_SpecCube0_HDR);
    #if !defined(GLASS_MOBILE) || defined(UNITY_SPECCUBE_BLENDING)
        UNITY_BRANCH
        if (unity_SpecCube0_BoxMin.w < 0.99999){
            float3 refDirBlend = BoxProjection(baseReflDir, worldPos, unity_SpecCube1_ProbePosition, unity_SpecCube1_BoxMin, unity_SpecCube1_BoxMax);
            float4 envSample1 = UNITY_SAMPLE_TEXCUBE_SAMPLER_LOD(unity_SpecCube1, unity_SpecCube0, refDirBlend, roughness * UNITY_SPECCUBE_LOD_STEPS);
            float3 p1 = DecodeHDR(envSample1, unity_SpecCube1_HDR);
            p0 = lerp(p1, p0, unity_SpecCube0_BoxMin.w);
        }
    #endif
    return p0;
}

float SpecularTerm(float NdotL, float NdotV, float NdotH, float roughness){
    float visibilityTerm = 0;
    float rough = roughness;
    float rough2 = roughness * roughness;

    float lambdaV = NdotL * (NdotV * (1 - rough) + rough);
    float lambdaL = NdotV * (NdotL * (1 - rough) + rough);

    visibilityTerm = 0.5f / (lambdaV + lambdaL + 1e-5f);
    float d = (NdotH * rough2 - NdotH) * NdotH + 1.0f;
    float dotTerm = UNITY_INV_PI * rough2 / (d * d + 1e-7f);

    return max(0, visibilityTerm * dotTerm * UNITY_PI * NdotL);
}

#if LTCGI_ENABLED

#include "Packages/at.pimaker.ltcgi/Shaders/LTCGI_structs.cginc"

struct accumulator_struct {
    float3 diffuse;
    float3 specular;
};

void callback_diffuse(inout accumulator_struct acc, in ltcgi_output output);
void callback_specular(inout accumulator_struct acc, in ltcgi_output output);

#define LTCGI_V2_CUSTOM_INPUT accumulator_struct
#define LTCGI_V2_DIFFUSE_CALLBACK callback_diffuse
#define LTCGI_V2_SPECULAR_CALLBACK callback_specular

#include "Packages/at.pimaker.ltcgi/Shaders/LTCGI.cginc"

// now we declare LTCGI APIv2 functions for real
void callback_diffuse(inout accumulator_struct acc, in ltcgi_output output) {
    acc.diffuse += output.intensity * output.color * _LTCGI_DiffuseColor;
}
void callback_specular(inout accumulator_struct acc, in ltcgi_output output) {
    acc.specular += output.intensity * output.color * _LTCGI_SpecularColor;
}

float3 GetLTCGISpecularity(v2f i, float3 normal, float3 viewDir, float roughness){
    float3 specularity = 0;
    if (_LTCGIStrength > 0){
        accumulator_struct acc = (accumulator_struct)0;
        LTCGI_Contribution(acc, i.worldPos, normal, viewDir, roughness * _LTCGIRoughness, 0);
        specularity = acc.specular * _LTCGIStrength;
    }
    return specularity;
}

#endif
