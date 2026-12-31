#ifndef GLASS_PASS_INCLUDED
#define GLASS_PASS_INCLUDED

v2f vert (appdata v){
    v2f o = (v2f)0;
    UNITY_SETUP_INSTANCE_ID(v);
    UNITY_TRANSFER_INSTANCE_ID(v, o);
    UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
    
    o.pos = UnityObjectToClipPos(v.vertex);
    o.uv = v.uv;
    o.uvGrab = ComputeGrabScreenPos(o.pos);

    o.normal = UnityObjectToWorldNormal(v.normal);
    o.tangent.xyz = normalize(mul(unity_ObjectToWorld, float4(v.tangent.xyz, 0)).xyz);
    o.tangent.w = v.tangent.w;
    o.worldPos = mul(unity_ObjectToWorld, v.vertex);

    float3 worldBinormal = cross(o.normal, o.tangent.xyz) * (v.tangent.w * unity_WorldTransformParams.w);
    float3 worldViewDir = _WorldSpaceCameraPos - o.worldPos;
    o.tangentViewDir = float3(dot(worldViewDir, o.tangent.xyz), dot(worldViewDir, worldBinormal), dot(worldViewDir, o.normal));

    #if defined(LIGHTMAP_ON)
        o.lightmapUV.xy = v.uv1 * unity_LightmapST.xy + unity_LightmapST.zw;
    #endif
    #if defined(DYNAMICLIGHTMAP_ON)
        o.lightmapUV.zw = v.uv2.xy * unity_DynamicLightmapST.xy + unity_DynamicLightmapST.zw;
    #endif

    UNITY_TRANSFER_SHADOW(o, v.uv1.xy);
    UNITY_TRANSFER_FOG(o,o.pos);
    return o;
}

float4 frag (v2f i, bool isFrontFace : SV_IsFrontFace) : SV_Target {

    UNITY_SETUP_INSTANCE_ID(i);
    UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);

    UNITY_LIGHT_ATTENUATION(atten, i, i.worldPos);
    atten = FadeShadows(i.worldPos, atten);
    float horizonFade = GetHorizonFade(_WorldSpaceLightPos0.y);
    atten = lerp(1, atten, horizonFade);

    #if defined(_RAIN_ON)
        float2 maskUV = TRANSFORM_TEX(i.uv, _RainMask);
    #endif

    if (_TexCoordSpace == 1)
        i.uv.xy = GetWorldCoords(i.worldPos);
    i.uv.xy *= abs(_GlobalTexCoordScale);
    InitializeStochasticSampling(TRANSFORM_TEX(i.uv, _MainTex));

    float4 baseColorTex = 0;
    #if defined(_STOCHASTIC_SAMPLING_ON)
        [branch]
        if (any(_BaseColorTint.rgb))
    #endif
        baseColorTex = SampleTexture(_MainTex, TRANSFORM_TEX(i.uv, _MainTex)) * _BaseColorTint;

    float3 specCol = 0;
    float3 reflCol = 0;
    float flipbookBase = 0;
    float rainThreshold = 0;

    float3 normalDir = normalize(i.normal);
    float3 vNormalDir = normalDir;
    float3 normalMap = float3(0,0,1);
    #if defined(_NORMALMAP_ON)
        normalMap = UnpackScaleNormal(SampleTexture(_NormalMap, TRANSFORM_TEX(i.uv, _NormalMap)), _NormalStrength);
    #endif
    #if defined(_RAIN_ON)
        float rainMask = tex2D(_RainMask, maskUV)[(int)_RainMaskChannel];
        float3 rainNormal = normalDir;
        float4 rainUVGrad = float4(ddx(i.uv.xy), ddy(i.uv.xy));
        #if defined(_RAINMODE_RIPPLE)
            rainNormal = GetRipplesNormal(i.uv, rainUVGrad, _RippleScale, _RippleStrength*rainMask, _RippleSpeed, _RippleSize, _RippleDensity);
        #elif defined(_RAINMODE_AUTO)
            float facingAngle = 1-abs(dot(normalDir, float3(0,1,0)));
            float threshAngle = max(_RainThresholdSize, 0.001) * 0.5;
            rainThreshold = smoothstep(_RainThreshold - threshAngle, _RainThreshold + threshAngle, facingAngle);
            float3 rainNormal0 = float3(0,0,1);
            float3 rainNormal1 = float3(0,0,1);
            [branch]
            if (rainThreshold < 1)
                rainNormal0 = GetRipplesNormal(i.uv, rainUVGrad, _RippleScale, _RippleStrength*rainMask, _RippleSpeed, _RippleSize, _RippleDensity);
            [branch]
            if (rainThreshold > 0){
                rainNormal1 = GetFlipbookNormals(i, rainUVGrad, flipbookBase, rainMask);
                ApplyExtraDroplets(i, rainUVGrad, rainNormal1, flipbookBase, rainMask);
            }
            rainNormal = lerp(rainNormal0, rainNormal1, rainThreshold);
        #else
            rainNormal = GetFlipbookNormals(i, rainUVGrad, flipbookBase, rainMask);
            ApplyExtraDroplets(i, rainUVGrad, rainNormal, flipbookBase, rainMask);
        #endif
        #if defined(_NORMALMAP_ON)
            normalMap = BlendNormals(rainNormal, normalMap);
        #else
            normalMap = rainNormal;
        #endif
    #endif
    #if defined(_NORMALMAP_ON) || defined(_RAIN_ON)
        float3 binormal = cross(i.normal, i.tangent.xyz) * (i.tangent.w * unity_WorldTransformParams.w);
        normalDir = normalize(normalMap.x * i.tangent + normalMap.y * binormal + normalMap.z * i.normal);
    #endif
    normalDir = lerp(-normalDir, normalDir, isFrontFace);
    float3 lightmapNormal = normalMap;
    normalMap = lerp(-normalMap, normalMap, isFrontFace);
    
    float3 viewDir = normalize(_WorldSpaceCameraPos.xyz - i.worldPos);
    float3 lightDir = Unity_SafeNormalize(UnityWorldSpaceLightDir(i.worldPos));
    float3 reflDir = reflect(-viewDir, normalDir);

    #if defined(_WORKFLOW_PACKED_ON)
        float4 packedMap = SampleTexture(_PackedMap, TRANSFORM_TEX(i.uv, _PackedMap));
        float roughnessMap = packedMap[_RoughnessChannel] * _PackedRoughnessStrength;
        float3 occlusion = lerp(1, packedMap[_OcclusionChannel], _PackedOcclusionStrength);
        float metallic = packedMap[_MetallicChannel] * _PackedMetallicStrength;
    #else
        float roughnessMap = 0;
        float3 occlusion = 1;
        float metallic = 0;
        #if defined(_STOCHASTIC_SAMPLING_ON)
            [branch]
            if (_Roughness != 0)
        #endif
            roughnessMap = SampleTexture(_RoughnessMap, sampler_trilinear_repeat_aniso8, TRANSFORM_TEX(i.uv, _RoughnessMap)).r * _Roughness;
        #if defined(_STOCHASTIC_SAMPLING_ON)
            [branch]
            if (_Occlusion != 0)
        #endif
            occlusion = lerp(1, SampleTexture(_OcclusionMap, sampler_trilinear_repeat_aniso8, TRANSFORM_TEX(i.uv, _OcclusionMap)).rgb, _Occlusion);
        #if defined(_STOCHASTIC_SAMPLING_ON)
            [branch]
            if (_Metallic != 0)
        #endif
            metallic = SampleTexture(_MetallicMap, sampler_trilinear_repeat_aniso8, TRANSFORM_TEX(i.uv, _MetallicMap)).r * _Metallic;
    #endif
    flipbookBase = smoothstep(0, 0.1, flipbookBase);
    flipbookBase *= smoothstep(0, 0.1, rainStrength);
    #if defined(_RAINMODE_AUTO)
        flipbookBase *= rainThreshold;
    #endif
    float roughness = saturate(roughnessMap-flipbookBase);
    ApplyGSAA(i.normal, roughness);

    float roughSq = roughness * roughness;
    float roughBRDF = max(roughSq, 0.003);
    float omr = unity_ColorSpaceDielectricSpec.a - metallic * unity_ColorSpaceDielectricSpec.a;
    float3 specularTint = lerp(unity_ColorSpaceDielectricSpec.rgb, 1, metallic);
    float NdotV = abs(dot(normalDir, viewDir));
    #if defined(_FILAMENT_ON)
        #if defined(SHADER_API_MOBILE)
            float2 dfg = DFGApprox(NdotV, roughness);
        #else
            float2 dfg = tex2DLUT(_DFG, sampler_DFG, _DFG_TexelSize, float2(NdotV, roughness)).xy;
        #endif
        float3 energyCompensation = 1.0 + specularTint * (1.0 / dfg.y - 1.0);
        float3 reflAdjust = lerp(dfg.xxx, dfg.yyy, specularTint) * energyCompensation;
    #else
        float3 energyCompensation = 1;
        float surfaceReduction = 1.0 / (roughBRDF*roughBRDF + 1.0);
        float grazingTerm = saturate((1-roughness) + (1-omr));
        float3 reflAdjust = FresnelLerp(specularTint, grazingTerm, NdotV) * surfaceReduction;
    #endif

    #if defined(_SPECULAR_HIGHLIGHTS_ON) || defined(_REFLECTIONS_ON) || SSR_ENABLED || defined(_AREALIT_ON) || defined(LTCGI)
        float3 halfVector = Unity_SafeNormalize(lightDir + viewDir);
        float NdotL = saturate(dot(normalDir, lightDir));
        float NdotH = Safe_DotClamped(normalDir, halfVector);
        float LdotH = Safe_DotClamped(lightDir, halfVector);

        #if defined(_REFLECTIONS_ON)
            reflCol = GetWorldReflections(reflDir, i.worldPos, roughness) * reflAdjust * _ReflectionStrength;
        #endif

        #if defined(LTCGI)
            reflCol += GetLTCGISpecularity(i, normalDir, viewDir, roughness) * reflAdjust;
        #endif

        float ssrAlpha = 0;
        #if SSR_ENABLED
            [branch]
            if (((_VRSSR == 0 && IsNotVR()) || _VRSSR == 1) && _SSRStrength > 0){
                float4 ssrCol = GetSSR(i.worldPos, reflDir, normalDir, roughness, i.pos.xy, _SSRSteps, _SSREdgeFade);
                ssrAlpha = ssrCol.a * saturate(_SSRStrength);
                reflCol = lerp(reflCol, ssrCol.rgb * reflAdjust, ssrAlpha);
            }
        #endif

        #if defined(_SPECULAR_HIGHLIGHTS_ON)
            float3 fresnelTerm = FresnelTerm(specularTint, LdotH) * energyCompensation;
            float specularTerm = SpecularTerm(NdotL, NdotV, NdotH, GetHighlightRoughness(roughSq));
            specCol = _LightColor0 * fresnelTerm * specularTerm * atten * _SpecularStrength * (1 - ssrAlpha) * horizonFade;
        #endif

        #if defined(_AREALIT_ON)
            AreaLightFragInput ai;
            ai.pos = i.worldPos;
            ai.normal = normalDir;
            ai.view = viewDir;
            ai.roughness = roughBRDF * _AreaLitRoughnessMult;
            ai.occlusion = float4(occlusion, 1);
            ai.screenPos = i.pos.xy;
            half4 diffTerm, specTerm;
            if (_AreaLitStrength > 0){
                ShadeAreaLights(ai, diffTerm, specTerm, true, !IsSpecularOff(), IsStereo());
                float areaLitMask = tex2D(_AreaLitMask, TRANSFORM_TEX(i.uv, _AreaLitMask)).r;
                diffTerm *= _AreaLitStrength * areaLitMask;
                specTerm *= _AreaLitStrength * areaLitMask;
            }
            else {
                diffTerm = 0;
                specTerm = 0;
            }
        #endif
    #endif

    float3 indirectCol, lmSpec;
    #if defined(UNITY_PASS_FORWARDBASE)
        float3 tangentViewDir = normalize(i.tangentViewDir);
        i.lightmapUV.xy += normalMap.xy * _LightmapDistortion * 0.05;
        i.lightmapUV.zw += normalMap.xy * _LightmapDistortion * 0.05;
        GetIndirectLighting(indirectCol, lmSpec, i.lightmapUV, normalDir, lightmapNormal, i.worldPos, viewDir, tangentViewDir, roughness, specularTint, i.normal, atten);
        lmSpec *= reflAdjust * UNITY_PI * _BakeryLMSpecStrength;
        #if !(IS_OPAQUE)
            indirectCol = GetSaturation(indirectCol, _IndirectSaturation);
            indirectCol = linearstep(-0.5, 0.5, indirectCol);
            indirectCol = saturate(lerp(1, indirectCol, _IndirectStrength));
        #endif
        #if defined(_LIGHTVOLUMES_ON)
            if (_UdonLightVolumeEnabled == 0 || _LightVolumesToggle == 0 || _LightVolumeSpecularity == 0)
                lvSpec = 0;
            lvSpec *= _LightVolumeSpecularityStrength;
        #else
            lvSpec = 0;
        #endif
    #else
        indirectCol = 1;
        lmSpec = 0;
        lvSpec = 0;
    #endif

    float3 grabCol = 0;
    #if GRABPASS_ENABLED
        float2 screenUV = 0;
        float2 offset = normalMap * _Refraction * 0.01;
        #if !defined(TWO_PASS_TRANSPARENCY)
            if (_RefractVertexNormal == 1){
                float2 IOR = (_RefractionIOR - 1) * mul(UNITY_MATRIX_V, float4(vNormalDir, 0));
                float2 meshOffset = ((1/(i.uvGrab.z + 1) * IOR)) * (1-dot(vNormalDir, viewDir));
                meshOffset = float2(meshOffset.x, -(meshOffset.y * _ProjectionParams.x));
                offset += meshOffset;
            }
        #endif
        screenUV = (i.uvGrab.xy / max(EPSILON, i.uvGrab.w)) + EyeUVOffsetToScreenUV(offset);

        bool blurred = roughness * _Blur > 0.01;
        bool quadBlurred = false;
        [branch]
        if (GetMaxRoughness() * _Blur > 0.01)
            quadBlurred = BlurQuadAny(blurred);
        [branch]
        if (quadBlurred){
            float blurSize = blurred ? _Blur * roughness * 0.024609375 : 0;
            [branch]
            if (_BlurDepthAware == 1){
                float2 zbParams = GetZBufferParamsAtGrabUV(i.uvGrab, screenUV);
                float backgroundDepth = 1.0 / GetInvEyeDepth(MOCHIE_SAMPLE_TEX2D_SCREENSPACE(_CameraDepthTexture, screenUV).r, zbParams);
                float2 blurRadius = GetBlurRadiusScreen(blurSize) * GetBlurSurfaceScatter(i.uvGrab.w, backgroundDepth);
                BlurDepth blurDepth = InitBlurDepthSurface(i.uvGrab.w, backgroundDepth, 0.02 * backgroundDepth, zbParams, GetZBufferParamsGrabUVSlope());
                grabCol = MOCHIE_BLUR_SCREENSPACE_DEPTH(_GlassGrab, screenUV, blurRadius, _BlurSamples, i.pos.xy, blurDepth);
            }
            else {
                float2 blurRadius = GetBlurRadiusSurface(blurSize, i.uvGrab.w);
                grabCol = MOCHIE_BLUR_SCREENSPACE(_GlassGrab, screenUV, blurRadius, _BlurSamples, i.pos.xy);
            }
        }
        else
            grabCol = MOCHIE_SAMPLE_TEX2D_SCREENSPACE(_GlassGrab, screenUV);
    #endif

    float3 baseColor = baseColorTex.rgb * baseColorTex.a;
    #if defined(_AREALIT_ON) && defined(_LIT_BASECOLOR_ON) && defined(UNITY_PASS_FORWARDBASE)
        float3 areaLitDiffuse = baseColor * diffTerm.rgb;
    #endif
    #if defined(_LIT_BASECOLOR_ON)
        #if defined(UNITY_PASS_FORWARDBASE)
        if (any(_WorldSpaceLightPos0.xyz))
            baseColor *= lerp(1, _LightColor0 * atten, horizonFade);
        #else
            baseColor *= _LightColor0 * atten * horizonFade;
        #endif
    #elif defined(UNITY_PASS_FORWARDADD)
        baseColor = 0;
    #endif
    #if defined(_AREALIT_ON) && defined(_LIT_BASECOLOR_ON) && defined(UNITY_PASS_FORWARDBASE)
        baseColor += areaLitDiffuse;
    #endif
    float3 specularity = specCol + reflCol + lmSpec + lvSpec;
    #if defined(_AREALIT_ON)
        specularity += specTerm * specularTint;
    #endif
    specularity *= _SpecularityTint;
    if (_LightmappedSpecularity == 1)
        specularity *= indirectCol;
    else
        occlusion *= indirectCol;
    float3 col = (specularity + baseColor) * occlusion;

    col += GetEmission(i, viewDir, normalMap, roughness);

    #if GRABPASS_ENABLED
        float3 fogFactor = 1;
        UNITY_APPLY_FOG_COLOR(i.fogCoord, fogFactor, float4(0,0,0,0));
        float3 transmission = _GrabpassTint.rgb * occlusion;
        float4 finalCol = float4(col * fogFactor + grabCol * transmission + (1 - fogFactor) * unity_FogColor.rgb * (1 - transmission), 1);
    #elif IS_OPAQUE
        float4 finalCol = float4(col, 0);
        UNITY_APPLY_FOG(i.fogCoord, finalCol);
    #elif defined(GLASS_MOBILE) && defined(UNITY_PASS_FORWARDBASE)
        float3 fogFactor = 1;
        UNITY_APPLY_FOG_COLOR(i.fogCoord, fogFactor, float4(0,0,0,0));
        float4 finalCol = float4(col * fogFactor + (1 - fogFactor) * unity_FogColor.rgb * (1 - _GrabpassTint.rgb), 0);
    #else
        float4 finalCol = float4(col, 0);
        UNITY_APPLY_FOG_COLOR(i.fogCoord, finalCol, float4(0,0,0,0));
    #endif
    return finalCol;
}

#endif