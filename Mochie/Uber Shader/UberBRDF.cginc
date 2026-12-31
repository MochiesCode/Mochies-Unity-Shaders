#ifndef UBER_BRDF_INCLUDED
#define UBER_BRDF_INCLUDED

#if !defined(SHADER_API_METAL) && !defined(SHADER_API_VULKAN)
float3 FresnelLerp(float3 specCol, float3 grazingTerm, float NdotV){
    float t = Pow5(1 - NdotV);
    return lerp(specCol, grazingTerm, t);
}

float3 FresnelTerm(float3 specCol, float LdotH){
    float t = Pow5(1 - LdotH);
    return specCol + (1-specCol) * t;
}
#endif

static float4 probeSHAr, probeSHAg, probeSHAb, probeSHBr, probeSHBg, probeSHBb, probeSHC;
static float probeL2Scale = 1;

void GetProbeSH(){
    probeSHAr = unity_SHAr;
    probeSHAg = unity_SHAg;
    probeSHAb = unity_SHAb;
    probeSHBr = unity_SHBr;
    probeSHBg = unity_SHBg;
    probeSHBb = unity_SHBb;
    probeSHC = unity_SHC;
}

#if defined(_SUBSURFACE_ON)
    static const float lightVolumeShading = 0;
#else
    static const float lightVolumeShading = 1;
#endif

float GetLightVolumeShading(){
    return _LightingModel == 0 ? lightVolumeShading * _SHStr : 0;
}

void ApplyLightVolumeSH(float3 L0, float3 L1r, float3 L1g, float3 L1b){
    probeSHAr = lerp(probeSHAr, float4(L1r, L0.r), _LightVolumeStrength);
    probeSHAg = lerp(probeSHAg, float4(L1g, L0.g), _LightVolumeStrength);
    probeSHAb = lerp(probeSHAb, float4(L1b, L0.b), _LightVolumeStrength);
    probeL2Scale = 1 - _LightVolumeStrength;
}

float3 ProbeSHL2(float4 normal){
    float4 vB = normal.xyzz * normal.yzzx;
    float3 x1;
    x1.r = dot(probeSHBr, vB);
    x1.g = dot(probeSHBg, vB);
    x1.b = dot(probeSHBb, vB);
    float3 x2 = probeSHC.rgb * (normal.x * normal.x - normal.y * normal.y);
    return (x1 + x2) * probeL2Scale;
}

float3 SaturateLight(float3 col){
    return max(0, GetSaturation(col, _LightSaturation));
}

#if defined(_SUBSURFACE_ON)
static float subsurfaceWrap;
static float3 subsurfaceWrapTint;
static float3 subsurfaceColor;
static float3 subsurfaceTransmitted;

static const float subsurfaceBackWrap = 0.25;

float SubsurfaceL1Scale(float wrap){
    return 1 - wrap * 0.5;
}

float SubsurfaceL2Scale(float wrap){
    return (1 - wrap) * (1 - wrap);
}

void InitializeSubsurface(g2f i, masks m, float3 albedo){
    float translucency = pow(1 - MOCHIE_SAMPLE_TEX2D_SAMPLER(_ThicknessMap, sampler_MainTex, i.uv.xy).r, max(_ThicknessMapPower, 0.01)) * m.subsurfMask;
    float3 color = MOCHIE_SAMPLE_TEX2D_SAMPLER(_ScatterTex, sampler_MainTex, i.uv.xy).rgb * _ScatterCol.rgb * lerp(1, albedo, _ScatterBaseColorTint);
    subsurfaceColor = color * translucency;
    subsurfaceWrap = _ScatterWrap * translucency;
    subsurfaceWrapTint = color / max(max(color.r, color.g), max(color.b, 0.0001));
    subsurfaceTransmitted = 0;
}

float WrapNdotL(float NdotL){
    return (NdotL + subsurfaceWrap) / ((1 + subsurfaceWrap) * (1 + subsurfaceWrap));
}

float3 TintSubsurfaceWrap(float3 wrapped, float3 plain){
    return min(wrapped, plain) + max(wrapped - plain, 0) * subsurfaceWrapTint;
}

void AddSubsurfaceTransmission(float3 normal, float3 viewDir, float3 lightDir, float3 lightCol, float scatterAtten){
    float NdotL = dot(normal, lightDir);
    float back = saturate((subsurfaceBackWrap - NdotL) / ((1 + subsurfaceBackWrap) * (1 + subsurfaceBackWrap)));
    float forward = pow(saturate(dot(viewDir, -(lightDir + normal * _ScatterDist))), max(_ScatterPow, 0.01)) / UNITY_PI;
    subsurfaceTransmitted += lightCol * scatterAtten * lerp(back, forward, _ScatterDirectionality);
}

float3 GetSubsurfaceBackSH(float3 normal){
    float3 l2Constant = float3(probeSHBr.z, probeSHBg.z, probeSHBb.z) * probeL2Scale / 3.0;
    float3 l0 = float3(probeSHAr.w, probeSHAg.w, probeSHAb.w) + l2Constant;
    float3 l1 = float3(dot(probeSHAr.xyz, normal), dot(probeSHAg.xyz, normal), dot(probeSHAb.xyz, normal));
    float3 l2 = ProbeSHL2(float4(normal, 1)) - l2Constant;
    float3 back = l0 - l1 * SubsurfaceL1Scale(subsurfaceBackWrap) + l2 * SubsurfaceL2Scale(subsurfaceBackWrap);
    #ifdef UNITY_COLORSPACE_GAMMA
        back = LinearToGammaSpace(back);
    #endif
    return SaturateLight(back);
}
#endif

float GetDetailRough(g2f i, float roughIn){
    float4 detailRough = MOCHIE_SAMPLE_TEX2D_SAMPLER(_DetailRoughnessMap, sampler_MainTex, i.uv2.xy);
    return BlendScalarsAlpha(roughIn, detailRough, _DetailRoughBlending, detailRough.a);
}

float GetDetailMetallic(g2f i, float metalIn){
    float4 detailMetallic = MOCHIE_SAMPLE_TEX2D_SAMPLER(_DetailMetallic, sampler_MainTex, i.uv2.xy);
    return BlendScalarsAlpha(metalIn, detailMetallic, _DetailMetallicBlending, detailMetallic.a);
}

#if REFRACTION_ENABLED
float GetRefractionDissolve(g2f i){
    float alpha = 1;
    [branch]
    if (_RefractionDissolveMaskStr < 1){
        float2 uv = TRANSFORM_TEX(i.rawUV, _RefractionDissolveMask) + (GetTime().y*_RefractionDissolveMaskScroll);
        alpha = step(MOCHIE_SAMPLE_TEX2D_SAMPLER(_RefractionDissolveMask, sampler_MainTex, uv).r, _RefractionDissolveMaskStr);
    }
    return alpha;
}

void ApplyRefraction(g2f i, lighting l, masks m, inout float3 albedo){
    #if ADDITIVE_PASS
        float alpha = GetRefractionDissolve(i);
        albedo *= 1 - alpha * m.refractMask * (1 - _RefractionOpac);
    #else
        float2 screenUV = GetGrabPos(i.grabPos);
        float2 IOR = (_RefractionIOR-1) * mul(UNITY_MATRIX_V, float4(l.normal, 0));
        float2 offset = ((1/(i.grabPos.z + 1) * IOR)) * (1-dot(l.normal, l.viewDir));
        offset = EyeUVOffsetToScreenUV(float2(offset.x, -(offset.y * _ProjectionParams.x)));

        float2 refractUV = screenUV + offset;
        #if REFRACTION_CA_ENABLED
            float2 uvG = screenUV + (offset * (1 + _RefractionCAStr));
            float2 uvB = screenUV + (offset * (1 - _RefractionCAStr));
            float chromR = MOCHIE_SAMPLE_TEX2D_SCREENSPACE(_MUSGrab, refractUV).r;
            float chromG = MOCHIE_SAMPLE_TEX2D_SCREENSPACE(_MUSGrab, uvG).g;
            float chromB = MOCHIE_SAMPLE_TEX2D_SCREENSPACE(_MUSGrab, uvB).b;
            float3 refractionCol = float3(chromR, chromG, chromB);
        #else
            float3 refractionCol = 0;
            UNITY_BRANCH
            if (_RefractionBlur == 1){
                float blurStrength = _RefractionBlurStrength;
                if (_RefractionBlurRough == 1){
                    blurStrength *= 1 - smoothness;
                }
                float blurSize = blurStrength * 0.018;
                UNITY_BRANCH
                if (_RefractionBlurDepthAware == 1){
                    float2 zbParams = GetZBufferParamsOnRay(i.grabPos.zw, GrabUVOffsetToNDC(offset));
                    float backgroundDepth = 1.0 / GetInvEyeDepth(MOCHIE_SAMPLE_TEX2D_SCREENSPACE(_CameraDepthTexture, refractUV).r, zbParams);
                    float2 blurRadius = GetBlurRadiusScreen(blurSize) * GetBlurSurfaceScatter(i.grabPos.w, backgroundDepth);
                    BlurDepth blurDepth = InitBlurDepthSurface(i.grabPos.w, backgroundDepth, 0.02 * backgroundDepth, zbParams, GetZBufferParamsGrabUVSlope());
                    refractionCol = MOCHIE_BLUR_SCREENSPACE_DEPTH(_MUSGrab, refractUV, blurRadius, _RefractionBlurSamples, i.pos.xy, blurDepth);
                }
                else {
                    float2 blurRadius = GetBlurRadiusSurface(blurSize, i.grabPos.w);
                    refractionCol = MOCHIE_BLUR_SCREENSPACE(_MUSGrab, refractUV, blurRadius, _RefractionBlurSamples, i.pos.xy);
                }
            }
            else {
                refractionCol = MOCHIE_SAMPLE_TEX2D_SCREENSPACE(_MUSGrab, refractUV);
            }
        #endif
        float alpha = GetRefractionDissolve(i);
        refractionCol = lerp(albedo, refractionCol * _RefractionTint, alpha * m.refractMask);
        albedo = lerp(refractionCol, albedo, _RefractionOpac);
    #endif
}
#endif

bool ShadowsOn(bool realtimeLight){
    return _ShadowToggle == 1 && _ShadowConditions != (realtimeLight ? 2 : 1);
}

bool ToonRampOn(bool realtimeLight){
    return ShadowsOn(realtimeLight) && _ToonRampToggle == 1;
}

float GetShadowStrength(){
    #if defined(SPOT)
        float strength = _SpotShadowStr;
    #elif defined(POINT) || defined(POINT_COOKIE)
        float strength = _PointShadowStr;
    #else
        float strength = _DirShadowStr;
    #endif
    return ShadowsOn(true) ? strength * _RealtimeShadowToggle : 0;
}

bool UsesToonShadow(){
    #if defined(SPOT)
        int toon = _SpotShadowToon;
    #elif defined(POINT) || defined(POINT_COOKIE)
        int toon = _PointShadowToon;
    #else
        int toon = _DirShadowToon;
    #endif
    return ToonRampOn(true) && toon == 1;
}

float SmoothShadow(float shadow){
    return lerp(shadow, smootherstep(0,1,shadow), _AttenSmoothing);
}

float TerminatorShadow(float shadow, lighting l){
    return min(SmoothShadow(shadow), l.rtTerminator);
}

float GetSoftShadow(float shadow, lighting l, masks m){
    return UsesToonShadow() ? 1 : lerp(1, TerminatorShadow(shadow, l), GetShadowStrength() * m.shadowMask);
}

float GetRealtimeShadow(lighting l, masks m){
    #if defined(_SHADING_ON)
        float strength = GetShadowStrength() * m.shadowMask * (UsesToonShadow() ? _ShadowStr : 1);
        return lerp(1, TerminatorShadow(l.rtShadow, l), strength);
    #else
        return l.rtShadow;
    #endif
}

float GetLightVolumeStrength(){
    return _UdonLightVolumeEnabled == 1 && _LightVolumesToggle == 1 ? _LightVolumeStrength : 0;
}

// Clipping each color to 1 would hide the Light Volumes in bright light
float3 ClampLight(float3 col){
    float brightness = max(max(col.r, col.g), col.b);
    return lerp(min(col, 1), col / max(brightness, 1), GetLightVolumeStrength());
}

// The sun can't add more light than the Light Volumes give, or it would hide them
float3 LimitToLightVolumes(float3 sunCol){
    float3 volumeCol = max(float3(probeSHAr.w, probeSHAg.w, probeSHAb.w), 0);
    float strength = _UdonLightVolumeCount > 0 ? GetLightVolumeStrength() : 0;
    return lerp(sunCol, min(sunCol, volumeCol), strength);
}

#if defined(_SHADING_ON)

float GetFresnel(float NdotV, float width, float edge){
    float rim = pow(max(1-NdotV, 0.0001), (1-width) * 10);
    edge = min(edge, 0.499);
    return smoothstep(edge, 1-edge, rim);
}

void ApplyIridescence(g2f i, lighting l, masks m, inout float3 col, float multiplier){
    float3 shiftedCol = col;
    if (_IridescenceMode == 0){
        float fresnel = GetFresnel(l.NdotV, _IridescenceWidth, _IridescenceEdge);
        shiftedCol = HueShift(col, frac(fresnel));
    }
    else {
        float3 rampCol = MOCHIE_SAMPLE_TEX2D_LOD(_IridescenceRamp, float2(clamp(1-l.NdotV, 0.0045, 1), 0.5), 0).rgb;
        shiftedCol = col * rampCol;
    }
    float strength = multiplier*m.iridescenceMask*_IridescenceStrength;
    col = lerp(col, shiftedCol, strength);
}

float GSAARoughness(float3 normal, float roughness){
    float3 normalDDX = ddx_fine(normal);
    float3 normalDDY = ddy_fine(normal); 
    float dotX = dot(normalDDX, normalDDX);
    float dotY = dot(normalDDY, normalDDY);
    float base = saturate(max(dotX, dotY));
    return max(roughness, pow(base, 0.333));
}

float GetRoughness(float smoothness){
    float rough = 1-smoothness;
    rough *= 1.7-0.7*rough;
    return rough;
}

bool SceneHasReflections(){
    float width, height;
    unity_SpecCube0.GetDimensions(width, height);
    return !(width * height < 2);
}

float3 BoxProjection(float3 dir, float3 pos, float4 cubePos, float3 boxMin, float3 boxMax){
    #if UNITY_SPECCUBE_BOX_PROJECTION
        UNITY_BRANCH
        if (cubePos.w > 0 && _Screenspace == 0){
            float3 factors = ((dir > 0 ? boxMax : boxMin) - pos) / dir;
            float scalar = min(min(factors.x, factors.y), factors.z);
            dir = dir * scalar + (pos - cubePos);
        }
    #endif
    return dir;
}

float3 GetWorldReflections(float3 reflDir, float3 worldPos, float roughness){
    float3 baseReflDir = reflDir;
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

float3 GetStaticReflections(float3 reflDir, float roughness, float3 worldBrightness){
    float4 encoded = texCUBElod(_ReflCube, float4(reflDir, roughness * UNITY_SPECCUBE_LOD_STEPS));
    float3 reflections = DecodeHDR(encoded, _ReflCube_HDR);
    if (_LitCubemap == 1){
        reflections *= worldBrightness;
    }
    return reflections;
}

static float4 worldReflections = float4(0,0,0,-1);

float3 GetReflections(g2f i, lighting l, masks m, float roughness){
    float3 reflections = 0;
    // roughness = lerp(roughness*roughness, saturate(roughness*2), saturate(1-l.NdotV));
    if (m.reflectionMask > 0){
        #if !defined(_CUBEMAP_REFLECTIONS_ON)
            #if defined(_REFLECTION_FALLBACK_ON)
                UNITY_BRANCH
                if (SceneHasReflections()){
                    reflections = GetWorldReflections(l.reflectionDir, i.worldPos.xyz, roughness);
                    worldReflections = float4(reflections, roughness);
                }
                else {
                    reflections = GetStaticReflections(l.reflectionDir, roughness, l.worldBrightness);
                }
            #else
                reflections = GetWorldReflections(l.reflectionDir, i.worldPos.xyz, roughness);
                worldReflections = float4(reflections, roughness);
            #endif
        #else
            #if defined(_REFLECTION_FALLBACK_ON)
                reflections = GetStaticReflections(l.reflectionDir, roughness, l.worldBrightness);
            #endif
        #endif
        reflections *= l.ao;
        [branch]
        if (_ReflStepping == 1){
            roughness = saturate(roughness*2);
            float3 steppedCol = round(reflections * _ReflSteps)/_ReflSteps;
            reflections = lerp(steppedCol, reflections, roughness);
        }
    }
    return reflections;
}

float3 GetERimReflections(g2f i, lighting l, float roughness){
    #if defined(_REFLECTIONS_ON) && !defined(_CUBEMAP_REFLECTIONS_ON)
        float3 reflections = worldReflections.rgb;
        [branch]
        if (worldReflections.w != roughness)
            reflections = GetWorldReflections(l.reflectionDir, i.worldPos.xyz, roughness);
    #else
        float3 reflections = GetWorldReflections(l.reflectionDir, i.worldPos.xyz, roughness);
    #endif
    reflections *= _ERimTint.rgb;
    reflections *= l.ao;
    return reflections;
}

void ApplyERimLighting(g2f i, lighting l, masks m, inout float3 diffuse, float roughness){
    if (m.eRimMask > 0){
        float3 rimCol = GetERimReflections(i, l, roughness);
        float rim = GetFresnel(l.NdotV, _ERimWidth, _ERimEdge) * m.eRimMask;
        float interpolator = rim*_ERimStr;
        diffuse = BlendColors(diffuse, rimCol, _ERimBlending, interpolator);
    }
}

float3 GetMatcapNormal(g2f i, lighting l, Texture2D tex, float strength, float2 scroll, float4 scaleOffset, int useNormalMap, int mixNormals){
    float3 matcapNormal = l.normal;
    if (useNormalMap){
        float2 uv = ApplyScaleOffset(i.rawUV, scaleOffset);
        uv += GetTime().y*scroll;
        float3 normalMap = UnpackScaleNormal(MOCHIE_SAMPLE_TEX2D_SAMPLER(tex, sampler_MainTex, uv), strength); 
        float3 baseNormal = mixNormals ? l.normal : l.normalMesh;
        matcapNormal = normalize(normalMap.x * l.tangent + normalMap.y * l.binormal + normalMap.z * baseNormal);
    }
    return matcapNormal;
}

float2 GetMatcapUV(float3 viewDir, float3 normal){
    float3 worldViewUp = normalize(float3(0,1,0) - viewDir * dot(viewDir, float3(0,1,0)));
    float3 worldViewRight = normalize(cross(viewDir, worldViewUp));
    return float2(dot(worldViewRight, normal), dot(worldViewUp, normal)) * 0.5 + 0.5;
}

float3 GetMatcapMultiply(float4 matcap, float strength, float isUnlit){
    #if ADDITIVE_PASS
        isUnlit = 1;
    #endif
    return lerp(1, matcap.rgb * isUnlit, saturate(strength * matcap.a));
}

void ApplyMatcap(g2f i, lighting l, masks m, inout float3 environment, inout float3 matcapMul, float roughness){

    float3 vd0 = lerp(l.viewDir, l.viewDirVR, _MatcapCenter);
    float3 matcapNormal0 = GetMatcapNormal(i, l, _MatcapNormal0, _MatcapNormal0Str, _MatcapNormal0Scroll, _MatcapNormal0_ST, _MatcapNormal0Toggle, _MatcapNormal0Mix);
    float2 matcapUV0 = GetMatcapUV(vd0, matcapNormal0);
    float isUnlit0 = lerp(l.worldBrightness, 1, _UnlitMatcap);
    float lod0 = lerp(roughness, _MatcapRough, _MatcapUseRough) * UNITY_SPECCUBE_LOD_STEPS;
    float2 uv0 = (matcapUV0 * _Matcap_ST.xy) + (uvOffsetOut.xy*20*_DistortMatcap0);
    float4 matcap = MOCHIE_SAMPLE_TEX2D_SAMPLER_LOD(_Matcap, sampler_MainTex, uv0, lod0) * _MatcapColor;

    if (_UseMatcap1 == 1){
        float3 vd1 = lerp(l.viewDir, l.viewDirVR, _MatcapCenter1);
        float3 matcapNormal1 = GetMatcapNormal(i, l, _MatcapNormal1, _MatcapNormal1Str, _MatcapNormal1Scroll, _MatcapNormal1_ST, _MatcapNormal1Toggle, _MatcapNormal1Mix);
        float2 matcapUV1 = GetMatcapUV(vd1, matcapNormal1);
        float isUnlit1 = lerp(l.worldBrightness, 1, _UnlitMatcap1);
        float lod1 = lerp(roughness, _MatcapRough1, _MatcapUseRough1) * UNITY_SPECCUBE_LOD_STEPS;
        float2 uv1 = (matcapUV1 * _Matcap1_ST.xy) + (uvOffsetOut.xy*20*_DistortMatcap1);
        float4 matcap1 = MOCHIE_SAMPLE_TEX2D_SAMPLER_LOD(_Matcap1, sampler_MainTex, uv1, lod1) * _MatcapColor1;
        if (_MatcapBlending1 == 2){
            matcapMul *= GetMatcapMultiply(matcap1, _MatcapStr1 * m.matcapSecMask, isUnlit1);
        }
        #if !ADDITIVE_PASS
        else {
            matcap1.rgb *= _MatcapStr1 * m.matcapSecMask * isUnlit1;
            environment = lerp(environment + matcap1.rgb, environment + (matcap1.rgb*matcap1.a), _MatcapBlending1);
        }
        #endif
    }

    if (_MatcapBlending == 2){
        matcapMul *= GetMatcapMultiply(matcap, _MatcapStr * m.matcapPrimMask, isUnlit0);
    }
    #if !ADDITIVE_PASS
    else {
        matcap.rgb *= _MatcapStr * m.matcapPrimMask * isUnlit0;
        environment = lerp(environment + matcap.rgb, environment + (matcap.rgb*matcap.a), _MatcapBlending);
    }
    #endif
}

void ApplyDithering(g2f i, inout float3 ramp){
    if (_DitheredShadows == 1){
        float dither = step(Bayer8x8(i.pos.xy), Average(ramp)) - 0.01;
        ramp = lerp(dither, 1, ramp);
    }
}

float GetManualRamp(float NdotL, float rampPos){
    float ramp0 = linearstep(0, _RampWidth0, NdotL-rampPos);
    float ramp1 = linearstep(0, _RampWidth1, NdotL-rampPos);
    return lerp(ramp0, ramp1, _RampWeight);
}

float3 SampleShadowRamp(float NdotL){
    return MOCHIE_SAMPLE_TEX2D_LOD(_ShadowRamp, (NdotL * 0.5 + 0.5).xx, 0).rgb;
}

float3 GetToonRamp(float NdotL, float rampPos){
    if (_ShadowMode == 0)
        return GetManualRamp(NdotL, rampPos);
    return SampleShadowRamp(NdotL);
}

float ShadowedNdotL(float NdotL, float shadow){
    return min(NdotL, NdotL * shadow);
}

float3 GetForwardRamp(g2f i, lighting l, masks m, float atten, float scatterAtten){
    float3 ramp = 1;
    UNITY_BRANCH
    if (ToonRampOn(l.lightEnv)){
        float detailShadow = MOCHIE_SAMPLE_TEX2D_SAMPLER(_DetailShadowMap, sampler_MainTex, i.rawUV).r;
        float NdotL = l.NdotL * detailShadow;
        float rampPos = lerp(_RampPos, saturate(_RampPos), l.lightEnv);
        ramp = GetToonRamp(NdotL, rampPos);
        #if defined(_SUBSURFACE_ON)
            float wrapNdotL = WrapNdotL(l.NdotL) * detailShadow;
            float3 wrapRamp = GetToonRamp(wrapNdotL, rampPos);
        #endif
        [branch]
        if (l.lightEnv && UsesToonShadow() && GetShadowStrength() > 0){
            ramp = lerp(ramp, GetToonRamp(ShadowedNdotL(NdotL, SmoothShadow(atten)), rampPos), GetShadowStrength());
            #if defined(_SUBSURFACE_ON)
                wrapRamp = GetToonRamp(ShadowedNdotL(wrapNdotL, SmoothShadow(scatterAtten)), rampPos);
            #endif
        }
        #if defined(_SUBSURFACE_ON)
            ramp = TintSubsurfaceWrap(wrapRamp, ramp);
        #endif
        ramp = lerp(1, ramp, _ShadowStr*m.shadowMask);
        #if !ADDITIVE_PASS
            if (_ShadowMode == 0)
                ramp = lerp(_ShadowTint.rgb, 1, ramp);
        #endif
        ApplyDithering(i, ramp);
    }
    return ramp;
}

float3 GetAddRamp(g2f i, lighting l, masks m, float shadows, float atten){
    float3 ramp = 1;
    if (ToonRampOn(true)){
        float detailShadow = MOCHIE_SAMPLE_TEX2D_SAMPLER(_DetailShadowMap, sampler_MainTex, i.rawUV).r;
        float NdotL = l.NdotL * detailShadow;
        float rampPos = saturate(_RampPos);
        ramp = GetToonRamp(NdotL, rampPos);
        #if defined(_SUBSURFACE_ON)
            float wrapNdotL = WrapNdotL(l.NdotL) * detailShadow;
            float3 wrapRamp = GetToonRamp(wrapNdotL, rampPos);
        #endif
        [branch]
        if (UsesToonShadow() && GetShadowStrength() > 0){
            float shadowStr = GetShadowStrength();
            float smoothShadows = SmoothShadow(shadows);
            ramp = lerp(ramp, GetToonRamp(ShadowedNdotL(NdotL, smoothShadows), rampPos), shadowStr);
            #if defined(_SUBSURFACE_ON)
                wrapRamp = GetToonRamp(ShadowedNdotL(wrapNdotL, lerp(1, smoothShadows, _ScatterShadow * shadowStr)), rampPos);
            #endif
        }
        #if defined(_SUBSURFACE_ON)
            ramp = TintSubsurfaceWrap(wrapRamp, ramp);
        #endif
        ramp = lerp(1, ramp, _ShadowStr*m.shadowMask);
        ApplyDithering(i, ramp);
    }
    return ramp * GetSoftShadow(shadows, l, m) * atten;
}

// 	Implementation from Google Filament
// 	https://google.github.io/filament/Filament.md.html#materialsystem/anisotropicmodel/anisotropicspecularbrdf
float GetAnisoTerm(g2f i, lighting l, float roughness){
    float anisotropy = 1;
    float ToV = dot(l.tangent, l.viewDir);
    float BoV = dot(l.binormal, l.viewDir);
    float ToL = dot(l.tangent, l.lightDir);
    float BoL = dot(l.binormal, l.lightDir);
    float NoV = dot(l.normal, l.viewDir);
    float NoL = dot(l.normal, l.lightDir);
    float at = max(roughness * (1.0 + anisotropy), 0.001);
    float ab = max(roughness * (1.0 - anisotropy), 0.001);
    float lambdaV = NoL * length(float3(at * ToV, ab * BoV, NoV));
    float lambdaL = NoV * length(float3(at * ToL, ab * BoL, NoL));
    float visibilityTerm = 0.5 / (lambdaV + lambdaL);
    return visibilityTerm;
}

float GetAnisoTerm(g2f i, lighting l, masks m){
    float ripple = 1;
    [branch]
    if (_RippleStrength > 0){
        _RippleAmplitude = abs(1-_RippleAmplitude)+1.01;
        float rippleValue = i.rawUV.x*_RippleFrequency*120;
        ripple = Average(float4(sin(rippleValue), sin(rippleValue*5.213), sin(rippleValue*8.7622), sin(rippleValue*12.9)));
        float continuous = (0.01/((ripple+_RippleAmplitude)/(2*_RippleAmplitude)))*50;
        float segmented = ripple * _RippleAmplitude;
        ripple = lerp(segmented, continuous, _RippleContinuity);
        ripple = lerp(1, ripple, _RippleStrength);
    }
    _AnisoAngleY *= ripple * 0.0025;
    _AnisoLayerY *= ripple * 0.05;
    _AnisoAngleY = abs(_AnisoAngleY) > 1e-6 ? _AnisoAngleY : 1e-6;
    _AnisoLayerY = abs(_AnisoLayerY) > 1e-6 ? _AnisoLayerY : 1e-6;

    float f0 = l.TdotH * l.TdotH / 1 + l.BdotH * l.BdotH / (_AnisoAngleY * _AnisoAngleY) + l.NdotH * l.NdotH;
    float f1 = l.TdotH * l.TdotH / 1 + l.BdotH * l.BdotH / (_AnisoAngleY * _AnisoLayerY) + l.NdotH * l.NdotH;
    float layer0 = saturate(1.0 / (_AnisoAngleY * f0 * f0));
    float layer1 = saturate(1.0 / (_AnisoAngleY * f1 * f1));
    float visibilityTerm = 1;

    if (_AnisoLerp == 1)
        visibilityTerm = lerp(layer1*_AnisoLayerStr, layer0, layer0);
    else
        visibilityTerm = saturate(layer0 + (layer1*_AnisoLayerStr));

    return visibilityTerm;
}

float GetGGXTerm(lighting l, float roughness){
    float visibilityTerm = 0;
    if (l.NdotL > 0){
        float rough = roughness;
        float rough2 = roughness * roughness;

        // Originally used this because it's "mathematically correct" according to unity standard
        // but it actually creates NaNs due to how I'm handling NdotL
        // float lambdaV = l.NdotL * sqrt((-l.NdotV * rough2 + l.NdotV) * l.NdotV + rough2);
        // float lambdaL = l.NdotV * sqrt((-l.NdotL * rough2 + l.NdotL) * l.NdotL + rough2);

        float lambdaV = l.NdotL * (l.NdotV * (1 - rough) + rough);
        float lambdaL = l.NdotV * (l.NdotL * (1 - rough) + rough);

        visibilityTerm = 0.5f / (lambdaV + lambdaL + 1e-5f);
        float d = (l.NdotH * rough2 - l.NdotH) * l.NdotH + 1.0f;
        float dotTerm = UNITY_INV_PI * rough2 / (d * d + 1e-7f);

        visibilityTerm *= dotTerm * UNITY_PI;
    }
    return visibilityTerm;
}

// lilToon's toon highlight by lilxyzw (MIT)
float GetToonSpecTerm(lighting l, float roughness){
    float lobe = pow(l.NdotH, 1.0 / max(roughness, 0.002));
    float borderMin = saturate(_SpecBorder - _SpecBlur * 0.5);
    float borderMax = saturate(_SpecBorder + _SpecBlur * 0.5);
    return saturate((lobe - borderMin) / clamp(borderMax - borderMin + fwidth(lobe), 0.0001, 1));
}

void GetSpecFresTerm(g2f i, lighting l, masks m, inout float3 specularTerm, inout float3 fresnelTerm, float3 specCol, float3 specTint, float roughness, inout int steps){

    // GGX
    #if GGX_SPECULAR
        specularTerm = GetGGXTerm(l, roughness) * _SpecStr; 
        fresnelTerm = FresnelTerm(specCol, l.LdotH) * specTint;
        steps = _SharpSpecStr;

    // Anisotropic
    #elif defined(_SPECULAR_ANISO_ON)
        specularTerm = GetAnisoTerm(i, l, m) * _AnisoStr;
        fresnelTerm = FresnelTerm(specCol, l.LdotH) * specTint;
        fresnelTerm = lerp(_SpecCol.rgb, fresnelTerm, metallic);
        steps = _AnisoSteps;

    // Combined
    #elif defined(_SPECULAR_COMBINED_ON)
        float ggx = GetGGXTerm(l, roughness);
        float aniso = GetAnisoTerm(i, l, m);
        specularTerm = lerp(aniso * _AnisoStr, ggx * _SpecStr, 1-m.anisoMask);
        fresnelTerm = FresnelTerm(specCol, l.LdotH) * specTint;
        fresnelTerm = lerp(lerp(_SpecCol.rgb, fresnelTerm, metallic), fresnelTerm, 1-m.anisoMask);
        steps = lerp(_AnisoSteps, _SharpSpecStr, 1-m.anisoMask);
    #endif

    specularTerm = max(0, specularTerm * max(0.00001, l.NdotL));
}

float DisneyDiffuse(lighting l, masks m, float percepRough) {
    float dd = 1;
    #if !OUTLINE_PASS
        float fd90 = 0.5 + 2 * l.LdotH * l.LdotH * percepRough;
        float viewScatter = (1 + (fd90 - 1) * Pow5(1 - l.NdotV));
        dd = lerp(1, viewScatter, _DisneyDiffuse * m.diffuseMask);
    #endif
    return dd;
}

float3 GetLightVolumeHighlight(lighting l, float3 worldPos, float3 albedo, float3 specCol, float smoothness, float metallic){
    float3 highlight = 0;
    #if defined(UNITY_PASS_FORWARDBASE)
        [branch]
        if (_UdonLightVolumeEnabled == 1 && _LightVolumesToggle == 1 && _LightVolumeSpecularity != 0){
            #if defined(_SPECULAR_WORKFLOW_ON)
                float3 f0 = specCol;
            #else
                float3 f0 = lerp(0.04, albedo, metallic);
            #endif
            float4 shAr = probeSHAr;
            float4 shAg = probeSHAg;
            float4 shAb = probeSHAb;
            #if defined(_LIGHTVOLUMES_PERLIGHT_ON)
                [branch]
                if (_UdonLightVolumeVersion >= VRCLV_MIN_SUPPORTED_VERSION){
                    float3 lightL0 = 0, lightL1r = 0, lightL1g = 0, lightL1b = 0;
                    LV_PointLightVolumeSHSpecular(worldPos, l.normal, l.viewDir, smoothness, f0, GetLightVolumeShading(), lightL0, lightL1r, lightL1g, lightL1b, highlight);
                    highlight *= _LightVolumeStrength;
                    shAr -= float4(lightL1r, lightL0.r) * _LightVolumeStrength;
                    shAg -= float4(lightL1g, lightL0.g) * _LightVolumeStrength;
                    shAb -= float4(lightL1b, lightL0.b) * _LightVolumeStrength;
                }
            #endif
            float3 L0 = SaturateLight(float3(shAr.w, shAg.w, shAb.w));
            highlight += LightVolumeSpecularDominant(f0, smoothness, l.normal, l.viewDir, L0, shAr.xyz, shAg.xyz, shAb.xyz);
            highlight *= _LightVolumeSpecularityStrength;
        }
    #endif
    return highlight;
}

// Ambient light fills in half of a shadow at most, or it would hide it in bright worlds
float3 ShadeLight(float3 litCol, float3 ambientCol, float3 atten){
    litCol = lerp(litCol, ClampLight(litCol), _ColorPreservation);
    float ambient = max(max(ambientCol.r, ambientCol.g), ambientCol.b);
    float ambientMax = max(max(litCol.r, litCol.g), litCol.b) * 0.5;
    float3 shadeCol = ambientCol * min(1, ambientMax / max(ambient, 0.0001));
    return lerp(shadeCol, litCol, atten);
}

float3 GetMochieBRDF(g2f i, lighting l, masks m, float4 diffuse, float4 albedo, float3 specCol, float3 reflCol, float omr, float smoothness, float3 atten, float metallic, float scatterAtten){
    float percepRough = 1-smoothness;
    float brdfRoughness = percepRough * percepRough;
    brdfRoughness = GetHighlightRoughness(brdfRoughness);
    float specRough = lerp(brdfRoughness, _SpecRough, _SpecUseRough);

    float3 subsurfCol = 0;
    #if defined(_SUBSURFACE_ON)
        [branch]
        if (any(subsurfaceColor > 0)){
            AddSubsurfaceTransmission(l.normalDir, l.viewDir, l.lightDir, l.directCol, scatterAtten);
            subsurfCol = subsurfaceTransmitted * _ScatterIntensity;
            #if FORWARD_PASS
                float ambientScale = _LightingModel == 1 ? 1 : lerp(_IndirectCont, _RTIndirectCont, l.lightEnv);
                subsurfCol += GetSubsurfaceBackSH(l.normalDir) * ambientScale * _ScatterAmbient;
            #endif
            subsurfCol *= subsurfaceColor * omr;
            #if defined(_ALPHAPREMULTIPLY_ON)
                subsurfCol *= albedo.a;
            #endif
        }
    #endif

    float diffuseTerm = DisneyDiffuse(l, m, percepRough);
    float3 specLight = l.indirectCol + (l.directCol + l.vLightCol) * diffuseTerm;
    float3 specAtten = atten;
    float3 lighting = 0;
    #if FORWARD_PASS
        float3 litCol = l.indirectCol + l.directCol * diffuseTerm;
        [branch]
        if (l.lightEnv && GetShadowStrength() > 0 && !UsesToonShadow()){
            float shadow = GetSoftShadow(l.rtShadow, l, m);
            l.directCol = lerp(l.shadeCol, l.directCol, shadow);
            specAtten *= shadow;
        }
        if (_LightingModel == 1)
            lighting = lerp(l.rampShadeCol, l.directCol, atten) * diffuseTerm;
        else
            lighting = ShadeLight(litCol, l.indirectCol, specAtten);
        lighting += l.vLightCol * diffuseTerm;
    #else
        lighting = l.directCol * atten * diffuseTerm;
    #endif
    if (_StaticLightDirToggle == 0)
        specAtten *= GetHorizonFade(max(_WorldSpaceLightPos0.y, l.lightDir.y));

    float3 specular = 0;
    float3 reflections = 0;
    float3 environment = 0;

    // Specular
    #if defined(_SPECULAR_ON) && defined(_SPECULAR_TOON_ON)
        #if !ADDITIVE_PASS
        [branch]
        if (!(!l.lightEnv && _RealtimeSpec == 1))
        #endif
            specular = lerp(specLight, 1, _ManualSpecBright) * GetToonSpecTerm(l, specRough) * _SpecStr * m.specularMask * _SpecCol * specAtten;
    #elif defined(_SPECULAR_ON)
        #if !ADDITIVE_PASS
        if (!(!l.lightEnv && _RealtimeSpec == 1)){
        #endif
        if (m.specularMask > 0){
            float3 fresnelTerm = 1;
            float3 specularTerm = 1;
            float3 specTint = _SpecCol.rgb;
            #if defined(_SPECULAR_WORKFLOW_ON)
                // specCol has it already
                if (_UseSpecMap == 0)
                    specTint = 1;
            #endif
            [branch]
            if (l.lightEnv || !(_UdonLightVolumeEnabled == 1 && _LightVolumeSpecularity != 0 && _LightVolumesToggle == 1)){
                float specBias = _SpecBiasOverride*_SpecBiasOverrideToggle;
                float3 specBiasCol = lerp(specCol, albedo, specBias);
                GetSpecFresTerm(i, l, m, specularTerm, fresnelTerm, specBiasCol, lerp(specTint, _SpecCol.rgb, specBias), specRough, _SharpSpecStr);
                specular = lerp(specLight, 1, _ManualSpecBright) * specularTerm * fresnelTerm * m.specularMask * specAtten;
            }
            specular += GetLightVolumeHighlight(l, i.worldPos, albedo.rgb, specCol, smoothness, metallic) * specTint;
            [branch]
            if (_SharpSpecular == 1)
                specular = floor(specular * _SharpSpecStr) / _SharpSpecStr;
        }
        #if !ADDITIVE_PASS
        }
        #endif
    #endif

    // Reflections
    #if defined(_REFLECTIONS_ON) && FORWARD_PASS			
        if (m.reflectionMask > 0){										
            float surfaceReduction = (1.0 / (brdfRoughness*brdfRoughness + 1.0)) * saturate(lerp(1, (l.NdotL + 0.3), _LightingBasedIOR));
            float grazingTerm = saturate(smoothness + (1-omr));
            float3 reflectivity = surfaceReduction * FresnelLerp(specCol, grazingTerm, lerp(1, l.NdotV, _FresnelStrength*_FresnelToggle));
            reflections = reflCol * reflectivity;
            #if SSR_ENABLED
                [branch]
                if (_VRSSR == 1 || IsNotVR()){
                    float4 SSRColor = GetSSR(i.worldPos, l.reflectionDir, normalize(i.normal), 1-smoothness, i.pos.xy, _SSRSteps, _EdgeFade);
                    reflections = lerp(reflections, SSRColor.rgb * reflectivity, SSRColor.a * _Alpha);
                }
            #endif
            reflections *= m.reflectionMask * _ReflectionStr;
        }
    #endif
    
    environment = specular + reflections;
    if (_Iridescence == 1){
        #if defined(_SPECULAR_WORKFLOW_ON)
            ApplyIridescence(i, l, m, environment, 1-omr);
        #else
            ApplyIridescence(i, l, m, environment, metallic);
        #endif
    }
    environment += subsurfCol;

    float3 matcapMul = 1;
    #if defined(_MATCAP_ON)
        ApplyMatcap(i, l, m, environment, matcapMul, GetRoughness(smoothness));
    #endif

    float3 col = diffuse.rgb * lighting;

    col = lerp(col, clamp(col, 0, diffuse.rgb), _ColorPreservation);

    #if REFRACTION_ENABLED
        if (_UnlitRefraction == 0)
            ApplyRefraction(i, l, m, col);
    #endif

    return (col + environment) * matcapMul;
}
#else

float4 GetDiffuse(lighting l, float4 albedo, float atten){
    float4 diffuse;
    float3 lightCol = atten * l.directCol + l.indirectCol + l.vLightCol;
    #if FORWARD_PASS
        lightCol = ClampLight(lightCol);
    #endif
    diffuse.rgb = albedo.rgb;
    diffuse.rgb *= lightCol;
    diffuse.rgb = clamp(diffuse.rgb, 0, albedo.rgb);
    diffuse.a = albedo.a;
    return diffuse;
}

#endif // _SHADING_ON

#endif // BRDF_INCLUDED