#ifndef WATER_THIRD_PARTY_INCLUDED
#define WATER_THIRD_PARTY_INCLUDED

// Area lights from LTCGI and AreaLit. Their reflections join the water's other reflections, under the same Fresnel, and
// AreaLit's diffuse light lights the foam. The checks go through macros: Unity's import scan
// follows includes under a plain keyword check and fails when the package isn't in the project

#define WATER_LTCGI defined(LTCGI) && defined(UNITY_PASS_FORWARDBASE)
#define WATER_AREALIT defined(_AREALIT_ON) && defined(UNITY_PASS_FORWARDBASE)

#if WATER_LTCGI
    float4 _LTCGI_SpecularColor;
    float _LTCGIStrength, _LTCGIRoughness, _LTCGISpecularOcclusion;

    #include "Packages/at.pimaker.ltcgi/Shaders/LTCGI_structs.cginc"

    struct WaterLTCGI {
        float3 specular;
    };

    // The water takes no diffuse light from LTCGI, so its diffuse work is off
    void WaterLTCGIDiffuse(inout WaterLTCGI acc, in ltcgi_output output){}
    void WaterLTCGISpecular(inout WaterLTCGI acc, in ltcgi_output output){
        acc.specular += output.intensity * output.color;
    }

    #define LTCGI_V2_CUSTOM_INPUT WaterLTCGI
    #define LTCGI_V2_DIFFUSE_CALLBACK WaterLTCGIDiffuse
    #define LTCGI_V2_SPECULAR_CALLBACK WaterLTCGISpecular
    #define LTCGI_DIFFUSE_OFF
    #include "Packages/at.pimaker.ltcgi/Shaders/LTCGI.cginc"

    float3 GetLTCGIReflection(float3 position, float3 normal, float3 viewDir, float roughness){
        WaterLTCGI acc = (WaterLTCGI)0;
        LTCGI_Contribution(acc, position, normal, viewDir, roughness * _LTCGIRoughness, 0);
        return acc.specular * _LTCGI_SpecularColor.rgb * _LTCGIStrength;
    }
#endif

#if WATER_AREALIT
    #include "Assets/AreaLit/Shader/Lighting.hlsl"

    MOCHIE_DECLARE_TEX2D_NOSAMPLER(_AreaLitMask);
    float4 _AreaLitMask_ST;
    float _AreaLitStrength, _AreaLitRoughnessMult, _AreaLitSpecularOcclusion;

    // AreaLit's lights at a pixel, scaled by the mask and Strength: diffuse for the foam, specular for the reflections
    void GetAreaLitLight(float3 position, float3 normal, float3 viewDir, float roughBRDF, float2 screenPos, float2 uv, out float3 diffuse, out float3 specular){
        AreaLightFragInput ai;
        ai.pos = position;
        ai.normal = normal;
        ai.view = -viewDir;
        ai.roughness = roughBRDF * _AreaLitRoughnessMult;
        ai.occlusion = 1;
        ai.screenPos = screenPos;
        half4 diffTerm, specTerm;
        ShadeAreaLights(ai, diffTerm, specTerm, true, true, IsStereo());
        float mask = _AreaLitStrength * MOCHIE_SAMPLE_TEX2D_SAMPLER(_AreaLitMask, sampler_NormalMap0, TRANSFORM_TEX(uv, _AreaLitMask)).r;
        diffuse = diffTerm.rgb * mask;
        specular = specTerm.rgb * mask;
    }
#endif

#endif // WATER_THIRD_PARTY_INCLUDED
