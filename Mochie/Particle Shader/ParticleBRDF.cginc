#ifndef PARTICLE_BRDF_INCLUDED
#define PARTICLE_BRDF_INCLUDED

float3 BoxProjection(float3 dir, float3 pos, float4 cubePos, float3 boxMin, float3 boxMax){
    #if UNITY_SPECCUBE_BOX_PROJECTION
        UNITY_BRANCH
        if (cubePos.w > 0){
            float3 factors = ((dir > 0 ? boxMax : boxMin) - pos) / dir;
            float scalar = min(min(factors.x, factors.y), factors.z);
            dir = dir * scalar + (pos - cubePos);
        }
    #endif
    return dir;
}

float3 GetEnvironmentReflections(float3 reflDir, float3 worldPos, float roughness){
    float3 baseReflDir = reflDir;
    roughness *= 1.7-0.7*roughness;
    reflDir = BoxProjection(reflDir, worldPos, unity_SpecCube0_ProbePosition, unity_SpecCube0_BoxMin, unity_SpecCube0_BoxMax);
    float4 envSample0 = UNITY_SAMPLE_TEXCUBE_LOD(unity_SpecCube0, reflDir, roughness * UNITY_SPECCUBE_LOD_STEPS);
    float3 p0 = DecodeHDR(envSample0, unity_SpecCube0_HDR);
    float interpolator = unity_SpecCube0_BoxMin.w;
    UNITY_BRANCH
    if (interpolator < 0.99999){
        float3 refDirBlend = BoxProjection(baseReflDir, worldPos, unity_SpecCube1_ProbePosition, unity_SpecCube1_BoxMin, unity_SpecCube1_BoxMax);
        float4 envSample1 = UNITY_SAMPLE_TEXCUBE_SAMPLER_LOD(unity_SpecCube1, unity_SpecCube0, refDirBlend, roughness * UNITY_SPECCUBE_LOD_STEPS);
        float3 p1 = DecodeHDR(envSample1, unity_SpecCube1_HDR);
        p0 = lerp(p1, p0, interpolator);
    }
    return p0;
}

#if defined(_LIGHTING_ON)
void CalculateBRDF(v2f i, InputData id, inout LightingData ld){

    float roughSq = max(id.roughness * id.roughness, 0.003);
    float NdotV = abs(dot(id.normal, ld.viewDir));
    specularTint = lerp(unity_ColorSpaceDielectricSpec.rgb, id.albedo, id.metallic);

    #if defined(_FILAMENT_ON)
        float2 dfg = tex2DLUT(_DFG, sampler_DFG, _DFG_TexelSize, float2(NdotV, id.roughness)).xy;
        float3 energyCompensation = 1.0 + specularTint * (1.0 / dfg.y - 1.0);
    #else
        float3 energyCompensation = 1;
    #endif

    #if defined(_REFLECTIONS_ON)
        float3 reflDir = reflect(-ld.viewDir, id.normal);
        #if defined(_FILAMENT_ON)
            float surfaceReduction = 1;
            float3 fresnel = lerp(dfg.xxx, dfg.yyy, specularTint) * energyCompensation;
        #else
            float surfaceReduction = 1.0 / (roughSq*roughSq + 1.0);
            float grazingTerm = saturate((1-id.roughness) + (1-ld.omr));
            float3 fresnel = FresnelLerp(specularTint, grazingTerm, NdotV);
        #endif
        float horizon = saturate(1 + dot(reflDir, id.vNormal));
        float3 reflAdjust = fresnel * surfaceReduction * horizon * horizon * id.occlusion;
        float3 reflCol = GetEnvironmentReflections(reflDir, i.worldPos, id.roughness) * _ReflectionStrength;
        ld.reflectionCol = reflCol * reflAdjust;
    #endif

    #if defined(_SPECULAR_HIGHLIGHTS_ON)
        if (ld.isRealtime){
            float3 halfVector = Unity_SafeNormalize(ld.lightDir + ld.viewDir);
            float LdotH = saturate(dot(ld.lightDir, halfVector));
            float NdotH = saturate(dot(id.normal, halfVector));
            float3 fresnelTerm = FresnelTerm(specularTint, LdotH) * energyCompensation;
            float highlightRough = GetHighlightRoughness(id.roughness * id.roughness);
            float V = SmithJointGGXVisibilityTerm(ld.NdotL, NdotV, highlightRough);
            float D = GGXTerm(NdotH, highlightRough);
            float specularTerm = V * D * UNITY_PI;
            ld.specHighlightCol = _LightColor0.rgb * ld.atten * ld.NdotL * fresnelTerm * specularTerm * _SpecularHighlightStrength * GetHorizonFade(_WorldSpaceLightPos0.y);
            if (_SharpHighlights == 1)
                ld.specHighlightCol = floor(ld.specHighlightCol * _SharpHighlightSteps) / _SharpHighlightSteps;
        }
    #endif

    #if defined(UNITY_PASS_FORWARDBASE)
        if (_UdonLightVolumeEnabled == 0 || _LightVolumesToggle == 0 || _LightVolumeSpecularity == 0)
            lvSpec = 0;
        ld.lightVolumeSpecularity = lvSpec * _LightVolumeSpecularityStrength;
    #endif
}
#endif

#endif