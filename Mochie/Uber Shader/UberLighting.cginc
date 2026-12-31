#ifndef UBER_LIGHTING_INCLUDED
#define UBER_LIGHTING_INCLUDED

float FadeShadows (g2f i, float atten) {
    #if HANDLE_SHADOWS_BLENDING_IN_GI
        float viewZ = dot(_WorldSpaceCameraPos - i.worldPos, UNITY_MATRIX_V[2].xyz);
        float shadowFadeDistance = UnityComputeShadowFadeDistance(i.worldPos, viewZ);
        float shadowFade = UnityComputeShadowFade(shadowFadeDistance);
        atten = saturate(atten + shadowFade);
    #endif
    return atten;
}

#if defined(_SUBSURFACE_ON) || defined(DIRECTIONAL_COOKIE)
float GetDirectionalLightFalloff(g2f i, float3 worldPos){
    #if defined(DIRECTIONAL_COOKIE)
        DECLARE_LIGHT_COORD(i, worldPos);
        return tex2D(_LightTexture0, lightCoord).w;
    #else
        return 1;
    #endif
}
#endif

float GetLightReactivity(lighting l, float3 shadowCol){
    float interpolator = 0;
    if (_ReactToggle == 1){
        float2 threshold = saturate(float2(_ReactThresh-_Crossfade, _ReactThresh+_Crossfade));
        float interp = _UseShadowsForLREmiss == 1 ? l.worldBrightness * Average(shadowCol) : l.unshadowedBrightness;
        interpolator = lerp(interp, smootherstep(threshold.x, threshold.y, interp), _CrossMode);
    }
    return 1 - interpolator;
}

float3 GetDetailAO(g2f i, float3 aoIn){
    float4 detailAO = MOCHIE_SAMPLE_TEX2D_SAMPLER(_DetailOcclusionMap, sampler_MainTex, i.uv2.xy);
    return BlendColorsAlpha(aoIn, detailAO, _DetailOcclusionBlending, detailAO.a);
}

float3 GetAO(g2f i, masks m){
    float3 ao = 1;
    #if defined(_PACKED_WORKFLOW_ON)
        ao = ChannelCheck(packedTex, _OcclusionChannel);
    #else
        [branch]
        if (_UseOcclusionMap == 1)
            ao = MOCHIE_SAMPLE_TEX2D_SAMPLER(_OcclusionMap, sampler_MainTex, i.uv.xy).g;
    #endif
    [branch]
    if (_UsingDetailOcclusion == 1)
        ao = lerp(ao, GetDetailAO(i, ao), _DetailOcclusionStrength * m.detailMask);

    [branch]
    if (_AOFiltering == 1){
        _AOTint.rgb *= MOCHIE_SAMPLE_TEX2D_SAMPLER(_AOTintTex, sampler_MainTex, i.uv.xy).rgb;
        ao = lerp(_AOTint, 1, ao);
        ao = Remap(ao, 0, 1, _AORemapMin, _AORemapMax);
        ApplyPBRFiltering(ao, _AOContrast, _AOIntensity, _AOLightness, _AOFiltering, prevAO);
        
    }
    ao = lerp(1, ao, _OcclusionStrength);
    return ao;
}

float3 GetFacetedNormal(g2f i){
    float3 faceted = normalize(cross(ddy(i.worldPos.xyz), ddx(i.worldPos.xyz)));
    return dot(faceted, i.normal) < 0 ? -faceted : faceted;
}

float3 GetNormalDir(g2f i, lighting l, masks m){
    #if !OUTLINE_PASS && (defined(_NORMALMAP_ON) || defined(_DETAIL_NORMALMAP_ON))
    
        #if defined(_NORMALMAP_ON) && defined(_DETAIL_NORMALMAP_ON)
            float3 normalMap = UnpackScaleNormal(MOCHIE_SAMPLE_TEX2D_SAMPLER(_BumpMap, sampler_MainTex, i.uv.xy), _BumpScale);
            float3 detailNormal = UnpackScaleNormal(MOCHIE_SAMPLE_TEX2D_SAMPLER(_DetailNormalMap, sampler_MainTex, i.uv2.xy), _DetailNormalMapScale * m.detailMask);
            normalMap = BlendNormals(normalMap, detailNormal);
        #endif

        #if defined(_NORMALMAP_ON) && !defined(_DETAIL_NORMALMAP_ON)
            float3 normalMap = UnpackScaleNormal(MOCHIE_SAMPLE_TEX2D_SAMPLER(_BumpMap, sampler_MainTex, i.uv.xy), _BumpScale);
        #endif

        #if !defined(_NORMALMAP_ON) && defined(_DETAIL_NORMALMAP_ON)		
            float3 normalMap = UnpackScaleNormal(MOCHIE_SAMPLE_TEX2D_SAMPLER(_DetailNormalMap, sampler_MainTex, i.uv2.xy), _DetailNormalMapScale * m.detailMask);
        #endif

        [branch]
        if (_HardenNormals == 1)
            i.normal = GetFacetedNormal(i);
        else
            i.normal = normalize(i.normal);
            
        return normalize(normalMap.x * l.tangent + normalMap.y * l.binormal + normalMap.z * i.normal);
    #else
        #if !OUTLINE_PASS
            float3 normal = 0;
            [branch]
            if (_HardenNormals == 1)
                normal = GetFacetedNormal(i);
            else
                normal = normalize(i.normal);
            return normal;
        #else
            return normalize(i.normal);
        #endif
    #endif
}

float NonlinearSH(float L0, float3 L1, float3 normal) {
    float R0 = max(L0, 1e-5);
    float3 R1 = 0.5f * L1;
    float lenR1 = length(R1);
    float q = dot(R1 / max(lenR1, 1e-5), normal) * 0.5 + 0.5;
    q = max(0, q);
    float p = 1.0f + 2.0f * lenR1 / R0;
    float a = (1.0f - lenR1 / R0) / (1.0f + lenR1 / R0);
    return R0 * (a + (1.0f - a) * (p + 1.0f) * pow(q, p));
}

float3 ShadeSHNL(float3 normal) {
    float3 indirect;
    indirect.r = NonlinearSH(probeSHAr.w, probeSHAr.xyz, normal);
    indirect.g = NonlinearSH(probeSHAg.w, probeSHAg.xyz, normal);
    indirect.b = NonlinearSH(probeSHAb.w, probeSHAb.xyz, normal);
    return max(0, indirect);
}

float3 ShadeSH9(float3 normal){
    float4 n = float4(normal, 1);
    float3 res;
    res.r = dot(probeSHAr, n);
    res.g = dot(probeSHAg, n);
    res.b = dot(probeSHAb, n);
    res += ProbeSHL2(n);
    #ifdef UNITY_COLORSPACE_GAMMA
        res = LinearToGammaSpace(res);
    #endif
    return max(0, res);
}

#if defined(_SUBSURFACE_ON)
float3 ShadeSHSubsurface(float3 normal){
    float3 front = 0;
    UNITY_BRANCH
    if (_NonlinearSHToggle == 1){
        float l1Scale = SubsurfaceL1Scale(subsurfaceWrap);
        float3 wrapped;
        wrapped.r = NonlinearSH(probeSHAr.w, probeSHAr.xyz * l1Scale, normal);
        wrapped.g = NonlinearSH(probeSHAg.w, probeSHAg.xyz * l1Scale, normal);
        wrapped.b = NonlinearSH(probeSHAb.w, probeSHAb.xyz * l1Scale, normal);
        front = TintSubsurfaceWrap(GetSaturation(wrapped, _LightSaturation), GetSaturation(ShadeSHNL(normal), _LightSaturation));
    }
    else {
        float3 l2Constant = float3(probeSHBr.z, probeSHBg.z, probeSHBb.z) * probeL2Scale / 3.0;
        float3 l0 = float3(probeSHAr.w, probeSHAg.w, probeSHAb.w) + l2Constant;
        float3 l1 = float3(dot(probeSHAr.xyz, normal), dot(probeSHAg.xyz, normal), dot(probeSHAb.xyz, normal));
        float3 l2 = ProbeSHL2(float4(normal, 1)) - l2Constant;
        float3 wrapped = l0 + l1 * SubsurfaceL1Scale(subsurfaceWrap) + l2 * SubsurfaceL2Scale(subsurfaceWrap);
        front = TintSubsurfaceWrap(GetSaturation(wrapped, _LightSaturation), GetSaturation(l0 + l1 + l2, _LightSaturation));
        #ifdef UNITY_COLORSPACE_GAMMA
            front = LinearToGammaSpace(front);
        #endif
    }
    return max(0, front);
}
#endif

float3 ClampAdditiveLight(float3 lightCol){
    #if defined(_SHADING_ON)
        return lerp(lightCol, saturate(lightCol), _ClampAdditive);
    #else
        return saturate(lightCol);
    #endif
}

void GetVertexLightData(g2f i, masks m, inout lighting l){

    // Attenuation
    float4 toLightX = unity_4LightPosX0 - i.worldPos.x;
    float4 toLightY = unity_4LightPosY0 - i.worldPos.y;
    float4 toLightZ = unity_4LightPosZ0 - i.worldPos.z;

    float4 lengthSq = 0;
    lengthSq += toLightX * toLightX;
    lengthSq += toLightY * toLightY;
    lengthSq += toLightZ * toLightZ;
    lengthSq = max(lengthSq, 0.000001);
    float4 corr = rsqrt(lengthSq);

    float4 atten0 = 1.0 / (1.0 + lengthSq * unity_4LightAtten0);
    float4 atten1 = saturate(1 - (lengthSq * unity_4LightAtten0 / 25));
    float4 atten = min(atten0, atten1 * atten1);

    float4 NdotL = (toLightX * l.normalDir.x + toLightY * l.normalDir.y + toLightZ * l.normalDir.z) * corr;
    float3 lightCol[4];
    [unroll]
    for (int c = 0; c < 4; c++)
        lightCol[c] = ClampAdditiveLight(SaturateLight(unity_LightColor[c].rgb));
    float3 shading[4] = { atten.xxx, atten.yyy, atten.zzz, atten.www };
    #if defined(_SUBSURFACE_ON)
        float4 wrapNdotL = (NdotL + subsurfaceWrap) / ((1 + subsurfaceWrap) * (1 + subsurfaceWrap));
        float3 scattered[4] = { (float3)0, (float3)0, (float3)0, (float3)0 };
    #endif

    #if defined(_SHADING_ON)
    UNITY_BRANCH
    if (ToonRampOn(true)){
        float detailShadow = MOCHIE_SAMPLE_TEX2D_SAMPLER(_DetailShadowMap, sampler_MainTex, i.rawUV).r;
        float rampStr = _ShadowStr * m.shadowMask;
        float rampPos = saturate(_RampPos);
        [unroll]
        for (int k = 0; k < 4; k++){
            float3 ramp = GetToonRamp(NdotL[k] * detailShadow, rampPos);
            #if defined(_SUBSURFACE_ON)
                float3 wrapRamp = GetToonRamp(wrapNdotL[k] * detailShadow, rampPos);
                scattered[k] = max(wrapRamp - ramp, 0) * rampStr * atten[k];
                ramp = min(wrapRamp, ramp);
            #endif
            ramp = lerp(1, ramp, rampStr);
            ApplyDithering(i, ramp);
            shading[k] = ramp * atten[k];
        }
    }
    #endif

    // Color
    l.vLightCol = shading[0] * lightCol[0] + shading[1] * lightCol[1] + shading[2] * lightCol[2] + shading[3] * lightCol[3];
    #if defined(_SUBSURFACE_ON)
        float3 scatteredCol = scattered[0] * lightCol[0] + scattered[1] * lightCol[1] + scattered[2] * lightCol[2] + scattered[3] * lightCol[3];
        l.vLightCol += scatteredCol * subsurfaceWrapTint;

        float4 VdotL = (toLightX * l.viewDir.x + toLightY * l.viewDir.y + toLightZ * l.viewDir.z) * corr;
        float4 back = saturate((subsurfaceBackWrap - NdotL) / ((1 + subsurfaceBackWrap) * (1 + subsurfaceBackWrap)));
        float4 forward = pow(saturate(-VdotL - _ScatterDist * dot(l.viewDir, l.normalDir)), max(_ScatterPow, 0.01)) / UNITY_PI;
        float4 through = atten * lerp(back, forward, _ScatterDirectionality);
        subsurfaceTransmitted += (through.x * lightCol[0] + through.y * lightCol[1] + through.z * lightCol[2] + through.w * lightCol[3]) * _VLightCont;
    #endif

    l.vLightCol *= _VLightCont;

    float4 weight = atten * float4(Average(lightCol[0]), Average(lightCol[1]), Average(lightCol[2]), Average(lightCol[3])) * corr;
    l.vLightDir = float3(dot(toLightX, weight), dot(toLightY, weight), dot(toLightZ, weight));
}

// OpenLit by lilxyzw (CC0)
float OpenLitLuminance(float3 rgb){
    #ifdef UNITY_COLORSPACE_GAMMA
        return dot(rgb, float3(0.22, 0.707, 0.071));
    #else
        return dot(rgb, float3(0.0396819152, 0.458021790, 0.00609653955));
    #endif
}

float3 GetOpenLitMainDir(){
    return _WorldSpaceLightPos0.xyz * OpenLitLuminance(_LightColor0.rgb);
}

float3 GetOpenLitSHDir(){
    return (probeSHAr.xyz + probeSHAg.xyz + probeSHAb.xyz) * 0.333333;
}

float3 GetOpenLitLightDir(){
    float3 shDir = GetOpenLitSHDir();
    return float3(shDir.x, abs(shDir.y), shDir.z) + GetOpenLitMainDir() + float3(0.001, 0.002, 0.001);
}

float3 GetOpenLitSHColor(){
    float3 dir = GetOpenLitSHDir() + GetOpenLitMainDir();
    dir = dot(dir, dir) < 0.000001 ? 0 : normalize(dir);
    float3 sh = float3(probeSHAr.w, probeSHAg.w, probeSHAb.w) + ProbeSHL2(float4(dir, 1));
    sh += float3(dot(probeSHAr.xyz, dir), dot(probeSHAg.xyz, dir), dot(probeSHAb.xyz, dir));
    #ifdef UNITY_COLORSPACE_GAMMA
        sh = LinearToGammaSpace(sh);
    #endif
    return sh;
}

float3 GetLightDir(g2f i, lighting l) {
    float3 lightDir = UnityWorldSpaceLightDir(i.worldPos);
    #if FORWARD_PASS
        [branch]
        if (_LightingModel == 1){
            lightDir = GetOpenLitLightDir();
        }
        else {
            lightDir *= l.lightEnv;
            lightDir += (probeSHAr.xyz + probeSHAg.xyz + probeSHAb.xyz) * !l.lightEnv;
        }
        lightDir += l.vLightDir;
    #endif
    lightDir = lerp(lightDir, _StaticLightDir.xyz, _StaticLightDirToggle);
    lightDir = dot(lightDir, lightDir) > 1e-8 ? lightDir : float3(0,1,0);
    return normalize(lightDir);
}

void GetLightColor(g2f i, inout lighting l, masks m){
    float3 mainCol = _LightColor0.rgb;
    #if FORWARD_PASS
        mainCol = LimitToLightVolumes(mainCol);
    #endif
    float3 lightCol = SaturateLight(mainCol);
    #if FORWARD_PASS
        float3 probeCol = SaturateLight(float3(probeSHAr.w, probeSHAg.w, probeSHAb.w));
        #if defined(_SHADING_ON)
            [branch]
            if (_LightingModel == 1){
                float3 openLitSH = GetOpenLitSHColor();
                l.directCol = clamp(SaturateLight(openLitSH + mainCol), _MinBrightness, _MaxBrightness);
                l.shadeCol = clamp(SaturateLight(openLitSH), _MinBrightness, _MaxBrightness);
                float3 ambient = max(float3(probeSHAr.w, probeSHAg.w, probeSHAb.w), 0);
                #ifdef UNITY_COLORSPACE_GAMMA
                    ambient = LinearToGammaSpace(ambient);
                #endif
                l.rampShadeCol = min(SaturateLight(ambient), l.shadeCol * 0.5);
                l.indirectCol = 0;
            }
            else {
                l.indirectCol = probeCol;
                [branch]
                if (_SHStr > 0){
                    float3 sh = 0;
                    #if defined(_SUBSURFACE_ON)
                        sh = ShadeSHSubsurface(l.normal);
                    #else
                        UNITY_BRANCH
                        if (_NonlinearSHToggle == 1)
                            sh = ShadeSHNL(l.normal);
                        else
                            sh = ShadeSH9(l.normal);
                        sh = SaturateLight(sh);
                    #endif
                    l.indirectCol = lerp(probeCol, sh, _SHStr*m.diffuseMask);
                }

                l.directCol = lerp(
                    l.indirectCol * _DirectCont,		// No realtime light
                    lightCol * _RTDirectCont,			// Realtime light
                    l.lightEnv
                );

                l.indirectCol = lerp(
                    l.indirectCol * _IndirectCont,		// No realtime light
                    l.indirectCol * _RTIndirectCont,	// Realtime light
                    l.lightEnv
                );
            }

        #else
            l.indirectCol = probeCol;
            if (l.lightEnv){
                l.directCol = lightCol;
            }
            else {
                l.directCol = l.indirectCol * 0.6;
                l.indirectCol *= 0.5;
            }
        #endif
        float rtShadow = GetRealtimeShadow(l, m);
        float3 litCol = l.directCol * lerp(1, rtShadow, l.lightEnv);
        #if defined(_SHADING_ON)
            litCol = _LightingModel == 1 ? lerp(l.shadeCol, l.directCol, rtShadow) : litCol;
        #endif
        l.worldBrightness = saturate(Average(litCol + l.indirectCol + l.vLightCol));
        l.unshadowedBrightness = saturate(Average(l.directCol + l.indirectCol + l.vLightCol));
        float directAO = lerp(1, l.ao, _DirectAO);
        l.directCol *= directAO;
        l.vLightCol *= directAO;
        l.shadeCol *= directAO;
        l.rampShadeCol *= directAO;
        l.indirectCol *= lerp(1, l.ao, _IndirectAO);
    #else
        #if defined(_SHADING_ON)
            l.directCol = ClampAdditiveLight(lightCol) * _AddCont;
            l.directCol *= lerp(1, l.ao, _DirectAO);
        #else
            l.directCol = ClampAdditiveLight(lightCol);
        #endif
    #endif
}

lighting GetLighting(g2f i, masks m, float3 atten, bool frontFace){
    lighting l = (lighting)0;
    l.ao = 1;
    l.rtShadow = atten.x;

    #if FORWARD_PASS
        // Worlds use nearly black lights to turn on the depth texture, and those shouldn't cast a visible shadow
        l.lightEnv = any(_WorldSpaceLightPos0.xyz) && any(_LightColor0.rgb > 0.01);
    #elif ADDITIVE_PASS
        l.lightEnv = true;
    #endif

    bool flipBack = !frontFace && _FlipBackfaceNormals == 1;
    float faceSign = !flipBack || _Screenspace == 1 ? 1 : -1;

    #if defined(_SHADING_ON)
        l.ao = GetAO(i, m);
        l.viewDir = normalize(_WorldSpaceCameraPos.xyz - i.worldPos);
        l.viewDirVR = normalize(GetCameraPos() - i.worldPos);
        l.tangent = lerp(-i.tangent, i.tangent, !flipBack);
        l.binormal = cross(i.normal, i.tangent.xyz) * (i.tangent.w * unity_WorldTransformParams.w);
        l.binormal = lerp(-l.binormal, l.binormal, !flipBack);
        l.normalDir = GetNormalDir(i,l,m) * faceSign;
        l.normalMesh = normalize(i.normal) * faceSign;
        l.normal = lerp(l.normalDir, l.normalMesh, _ClearCoat);
        l.rtTerminator = 1;
        [branch]
        if (l.lightEnv && _AttenSmoothing == 1){
            float3 terminatorNormal = _AttenSmoothingNormalMap == 1 ? l.normalDir : l.normalMesh;
            l.rtTerminator = smoothstep(0, 0.2, dot(terminatorNormal, normalize(UnityWorldSpaceLightDir(i.worldPos))));
        }
        l.reflectionDir = reflect(-l.viewDir, l.normal);
        #if FORWARD_PASS
            [branch]
            if (i.vertexLights > 0.5)
                GetVertexLightData(i, m, l);
        #endif
        l.lightDir = GetLightDir(i, l);
        l.halfVector = normalize(l.lightDir + l.viewDir);

        l.NdotL = clamp(dot(l.normalDir, l.lightDir), -1, 1);
        l.NdotV = abs(dot(l.normal, l.viewDir));
        l.VRNdotV = abs(dot(l.normal, l.viewDirVR));
        l.NdotH = Safe_DotClamped(l.normal, l.halfVector);
        l.LdotH = Safe_DotClamped(l.lightDir, l.halfVector);
        #if defined(_SPECULAR_ON) && !OUTLINE_PASS
            l.TdotH = dot(l.tangent, l.halfVector);
            l.BdotH = dot(l.binormal, l.halfVector);
        #endif
    #else
        #if FORWARD_PASS
            [branch]
            if (i.vertexLights > 0.5)
                GetVertexLightData(i, m, l);
        #elif ADDITIVE_PASS
            l.lightDir = normalize(UnityWorldSpaceLightDir(i.worldPos));
            l.normal = normalize(i.normal) * faceSign;
            l.NdotL = dot(l.normal, l.lightDir);
        #endif
    #endif

    GetLightColor(i,l,m);

    return l;
}

#endif // UBER_LIGHTING_INCLUDED