#ifndef STANDARD_BRDF_INCLUDED
#define STANDARD_BRDF_INCLUDED

float ComputeDistanceBaseRoughness(float distanceIntersectionToShadedPoint, float distanceIntersectionToProbeCenter, float perceptualRoughness){
    float newPerceptualRoughness = clamp(distanceIntersectionToShadedPoint / distanceIntersectionToProbeCenter * perceptualRoughness, 0, perceptualRoughness);
    return lerp(newPerceptualRoughness, perceptualRoughness, perceptualRoughness);
}

//SOURCE - https://github.com/Unity-Technologies/Graphics/blob/504e639c4e07492f74716f36acf7aad0294af16e/Packages/com.unity.render-pipelines.core/ShaderLibrary/GeometricTools.hlsl#L78
//This simplified version assume that we care about the result only when we are inside the box
//NOTE: Untouched from HDRP
float IntersectRayAABBSimple(float3 start, float3 dir, float3 boxMin, float3 boxMax){
    float3 invDir = rcp(dir);

    // Find the ray intersection with box plane
    float3 rbmin = (boxMin - start) * invDir;
    float3 rbmax = (boxMax - start) * invDir;

    float3 rbminmax = float3((dir.x > 0.0) ? rbmax.x : rbmin.x, (dir.y > 0.0) ? rbmax.y : rbmin.y, (dir.z > 0.0) ? rbmax.z : rbmin.z);

    return min(min(rbminmax.x, rbminmax.y), rbminmax.z);
}

//SOURCE - https://github.com/Unity-Technologies/Graphics/blob/504e639c4e07492f74716f36acf7aad0294af16e/Packages/com.unity.render-pipelines.high-definition/Runtime/Lighting/LightEvaluation.hlsl  
//return projectionDistance, can be used in ComputeDistanceBaseRoughness formula
//return in R the unormalized corrected direction which is used to fetch cubemap but also its length represent the distance of the capture point to the intersection
//Length R can be reuse as a parameter of ComputeDistanceBaseRoughness for distIntersectionToProbeCenter
//NOTE: Modified to be much simpler, and to work with the Built-In Render Pipeline (BIRP)
float EvaluateLight_EnvIntersection(float3 worldSpacePosition, inout float3 R, float3 boxMin, float3 boxMax, float3 probePos){
    float projectionDistance = IntersectRayAABBSimple(worldSpacePosition, R, boxMin, boxMax);

    R = (worldSpacePosition + projectionDistance * R) - probePos;

    return projectionDistance;
}

half3 GetEnvironmentReflections(float3 reflDir, float3 worldPos, float roughness){
    float3 baseReflDir = reflDir;
    float roughness0 = roughness;
    #ifdef UNITY_SPECCUBE_BOX_PROJECTION
        [branch]
        if (unity_SpecCube0_ProbePosition.w > 0){
            float projectionDistance0 = EvaluateLight_EnvIntersection(worldPos, baseReflDir, unity_SpecCube0_BoxMin.xyz, unity_SpecCube0_BoxMax.xyz, unity_SpecCube0_ProbePosition.xyz);
            float distanceBasedRoughness0 = ComputeDistanceBaseRoughness(projectionDistance0, length(baseReflDir), roughness0);
            roughness0 = lerp(roughness, distanceBasedRoughness0, _ContactHardening);
        }
    #endif
    roughness0 *= 1.7-0.7*roughness0;
    half4 envSample0 = UNITY_SAMPLE_TEXCUBE_LOD(unity_SpecCube0, baseReflDir, roughness0 * UNITY_SPECCUBE_LOD_STEPS);
    half3 p0 = DecodeHDR(envSample0, unity_SpecCube0_HDR);
    #ifdef UNITY_SPECCUBE_BLENDING
        [branch]
        if (unity_SpecCube0_BoxMin.w < 0.99999){
            float3 blendReflDir = reflDir;
            float roughness1 = roughness;
            #ifdef UNITY_SPECCUBE_BOX_PROJECTION
                [branch]
                if (unity_SpecCube1_ProbePosition.w > 0){
                    float projectionDistance1 = EvaluateLight_EnvIntersection(worldPos, blendReflDir, unity_SpecCube1_BoxMin.xyz, unity_SpecCube1_BoxMax.xyz, unity_SpecCube1_ProbePosition.xyz);
                    float distanceBasedRoughness1 = ComputeDistanceBaseRoughness(projectionDistance1, length(blendReflDir), roughness1);
                    roughness1 = lerp(roughness, distanceBasedRoughness1, _ContactHardening);
                }
            #endif
            roughness1 *= 1.7-0.7*roughness1;
            half4 envSample1 = UNITY_SAMPLE_TEXCUBE_SAMPLER_LOD(unity_SpecCube1, unity_SpecCube0, blendReflDir, roughness1 * UNITY_SPECCUBE_LOD_STEPS);
            half3 p1 = DecodeHDR(envSample1, unity_SpecCube1_HDR);
            p0 = lerp(p1, p0, unity_SpecCube0_BoxMin.w);
        }
    #endif
    return p0;
}

half3 GetMirrorReflections(v2f i, InputData id){
    float4 reflUV = ComputeNonStereoScreenPos(UnityWorldToClipPos(i.worldPos));
    reflUV.xy -= mul((float3x3)UNITY_MATRIX_V, id.normal - id.vNormal).xy;
    float2 uv = reflUV.xy / (reflUV.w + 0.00000001);
    float perceptualRoughness = id.roughness * (1.7 - 0.7 * id.roughness);
    float mip = perceptualRoughnessToMipmapLevel(perceptualRoughness);
    half3 refl = 0;
    [branch]
    if (unity_StereoEyeIndex == 0)
        refl = MOCHIE_SAMPLE_TEX2D_LOD(_ReflectionTex0, uv, mip).rgb;
    else
        refl = MOCHIE_SAMPLE_TEX2D_SAMPLER_LOD(_ReflectionTex1, sampler_ReflectionTex0, uv, mip).rgb;
    return refl;
}

void ApplyDiffuseTerm(inout LightingData ld, InputData id, half3 diffuseTerm){
    ld.directCol *= diffuseTerm;
}

half3 GetSpecularOcclusion(LightingData ld){
    half3 specularOcclusion = 1;
    #if defined(BASE_PASS)
        [branch]
        if (_SpecularOcclusionToggle == 1){
            specularOcclusion = saturate(GetHDR(Desaturate(ld.indirectCol)) * 20);
            #if !defined(LIGHTMAP_ON) && !defined(DYNAMICLIGHTMAP_ON)
                specularOcclusion *= lerp(1, ld.atten, 0.9);
            #endif
            specularOcclusion = lerp(1, specularOcclusion, _SpecularOcclusionStrength);
        }
    #endif
    return specularOcclusion;
}

half3 GetFilamentEnergyConservation(float NdotV, half perceptualRoughness, half3 f0, out half2 dfg){
    #if defined(SHADER_API_MOBILE)
        dfg = DFGApprox(NdotV, perceptualRoughness);
    #else
        float2 dfguv = float2(NdotV, perceptualRoughness);
        dfg = MOCHIE_SAMPLE_TEX2D(_DFG, dfguv).xy;
    #endif
    return 1.0 + f0 * (1.0 / dfg.y - 1.0);
}

float ComputeSpecularAO(float NdotV, float ao, float roughness){
    return saturate(pow(NdotV + ao, exp2(-16.0 * roughness - 1.0)) - 1.0 + ao);
}

half3 gtaoMultiBounce(half visibility, half3 baseColor) {
    // Jimenez et al. 2016, "Practical Realtime Strategies for Accurate Indirect Occlusion"
    half3 a =  2.0404 * baseColor - 0.3324;
    half3 b = -4.7951 * baseColor + 0.6417;
    half3 c =  2.7552 * baseColor + 0.6903;

    return max((visibility), ((visibility * a + b) * visibility + c) * visibility);
}

void CalculateFilamentModel(InputData id, inout LightingData ld, half2 dfg, float NdotV, float roughSq, half3 f0, half horizon){
    ld.reflAdjust = lerp(dfg.xxx, dfg.yyy, f0) * horizon * horizon;
    ld.specularOcclusion *= gtaoMultiBounce(ComputeSpecularAO(NdotV, id.occlusion, roughSq), f0);
}

void CalculateBRDF(v2f i, InputData id, inout LightingData ld){

    float roughSq = lerp(0.003, 1, id.roughness * id.roughness); // max(id.roughness * id.roughness, 0.003);
    float3 halfVector = Unity_SafeNormalize(ld.lightDir + ld.viewDir);
    float NdotV = abs(dot(id.normal, ld.viewDir));
    float NdotH = saturate(dot(id.normal, halfVector));
    float LdotH = saturate(dot(ld.lightDir, halfVector));
    float3 reflDir = reflect(-ld.viewDir, id.normal);
    half horizon = saturate(1 + dot(reflDir, id.vNormal));
    half3 diffuseTerm = 1;
    half3 energyCompensation = 1;
    #if REFLECTIONS_ENABLED
        #if defined(SHADER_API_MOBILE)
            bool reflections = _ReflectionsToggle == 1;
        #else
            bool reflections = _ReflectionsToggle == 1 || _MirrorReflectionsToggle == 1;
        #endif
    #endif
    ld.specularOcclusion = GetSpecularOcclusion(ld);

    [branch]
    if (_ShadingModel == 1){
        half2 dfg;
        #if defined(_WORKFLOW_SPECULAR_ON)
            half3 f0 = ld.specularTint;
        #else
            half reflectance = 0.5;
            half3 f0 = 0.16 * reflectance * reflectance * ld.omr + id.baseColor * id.metallic;
        #endif
        energyCompensation = GetFilamentEnergyConservation(NdotV, id.roughness, f0, dfg);
        CalculateFilamentModel(id, ld, dfg, NdotV, roughSq, f0, horizon);
        #if REFLECTIONS_ENABLED
            if (reflections)
                ld.indirectCol *= 1-ld.reflAdjust;
        #endif
        ld.reflAdjust *= energyCompensation;
    }
    else {
        diffuseTerm = 1; // DisneyDiffuse(NdotV, ld.NdotL, LdotH, id.roughness);
        half surfaceReduction = 1.0 / (roughSq*roughSq + 1.0);
        half grazingTerm = saturate((1-id.roughness) + (1-ld.omr));
        half3 fresnel = FresnelLerp(ld.specularTint, grazingTerm, lerp(1, NdotV, _FresnelStrength*_FresnelToggle));
        ld.reflAdjust = fresnel * surfaceReduction * horizon * horizon;
    }

    ApplyDiffuseTerm(ld, id, diffuseTerm);
    ld.lightCol = (ld.indirectCol * id.occlusion + ld.directCol) * ld.omr;

    #if REFLECTIONS_ENABLED
        [branch]
        if (reflections){
            half3 environmentReflections = 0;
            #if defined(SHADER_API_MOBILE)
                environmentReflections = GetEnvironmentReflections(reflDir, i.worldPos, id.roughness) * _ReflectionStrength;
            #else
                [branch]
                if (_MirrorReflectionsToggle == 1)
                    environmentReflections = GetMirrorReflections(i, id) * _MirrorReflectionStrength;
                else
                    environmentReflections = GetEnvironmentReflections(reflDir, i.worldPos, id.roughness) * _ReflectionStrength;
            #endif
            ld.reflectionCol += environmentReflections * ld.reflAdjust * ld.specularOcclusion * id.occlusion;
        }
    #endif
    #if defined(LTCGI)
        ld.reflectionCol += ld.ltcgiSpecularity * ld.reflAdjust * id.occlusion * saturate(lerp(1, ld.specularOcclusion, _LTCGISpecularOcclusion));
    #endif
    #if defined(_AREALIT_ON)
        ld.reflectionCol += ld.areaLitSpecularity * saturate(lerp(1, ld.specularOcclusion, _AreaLitSpecularOcclusion));
    #endif
    #if SSR_ENABLED
        float4 ssr = 0;
        [branch]
        if (((_VRSSR == 0 && IsNotVR()) || _VRSSR == 1) && _SSRStrength > 0){
            ssr = GetSSR(i.worldPos, reflDir, id.normal, id.roughness, i.pos.xy, _SSRSteps, _SSREdgeFade);
            if (_SSREdgeFade == 0)
                ssr.a = ssr.a > 0 ? 1 : 0;
            ssr.a *= saturate(_SSRStrength);
            ssr.rgb *= ld.reflAdjust * ld.specularOcclusion * id.occlusion;
            ld.reflectionCol = lerp(ld.reflectionCol, ssr.rgb, ssr.a);
        }
    #endif

    #if SPECULAR_HIGHLIGHTS_ENABLED
        #if defined(BASE_PASS)
            bool highlights = _SpecularHighlightsToggle == 1 && ld.isRealtime;
        #else
            bool highlights = _SpecularHighlightsToggle == 1;
        #endif
        [branch]
        if (highlights){
            half3 fresnelTerm = FresnelTerm(ld.specularTint, LdotH) * energyCompensation;
            float highlightRough = GetHighlightRoughness(id.roughness * id.roughness);
            float V = SmithJointGGXVisibilityTerm(ld.NdotL, NdotV, highlightRough);
            float D = GGXTerm(NdotH, highlightRough);
            float specularTerm = V * D * UNITY_PI;
            #if defined(SHADER_API_MOBILE)
                specularTerm = clamp(specularTerm, 0, 100);
            #endif
            #if defined(_SUBSURFACE_ON)
                half3 highlightLight = ld.highlightLightCol * diffuseTerm;
            #else
                half3 highlightLight = max(0, (ld.directCol - ld.vLightCol));
            #endif
            ld.specHighlightCol = highlightLight * fresnelTerm * specularTerm * _SpecularHighlightStrength;
            #if SSR_ENABLED
                ld.specHighlightCol *= (1-ssr.a);
            #endif
        }
    #endif

    #if defined(BASE_PASS) && defined(_LIGHTVOLUMES_ON)
        if (_UdonLightVolumeEnabled == 0 || _LightVolumesToggle == 0 || _LightVolumeSpecularity == 0)
            lvSpec = 0;
        ld.lightVolumeSpecularity = lvSpec * _LightVolumeSpecularityStrength;
    #endif

    ld.lmSpec *= ld.reflAdjust * UNITY_PI * ld.specularOcclusion * _BakeryLMSpecStrength;
}

#endif