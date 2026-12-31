#ifndef STANDARD_LIGHTING_INCLUDED
#define STANDARD_LIGHTING_INCLUDED

void ApplyLighting(inout InputData id, LightingData ld){
    id.diffuse.rgb *= ld.lightCol;
    id.diffuse.rgb += ld.ltcgiDiffuse;
    id.diffuse.rgb += ld.areaLitDiffuse;
    id.diffuse.rgb += ld.reflectionCol;
    id.diffuse.rgb += ld.specHighlightCol;
    id.diffuse.rgb += ld.lmSpec;
    id.diffuse.rgb += ld.lightVolumeSpecularity;
    id.diffuse.rgb += ld.subsurfaceCol;
    id.diffuse.rgb += id.emission.rgb;
    id.diffuse.rgb = Filtering(id.diffuse.rgb, _HuePost, _SaturationPost, _BrightnessPost, _ContrastPost, _Tonemapping, true);
}

float3x3 ConstructTBNMatrix(inout v2f i, bool isFrontFace){
    i.normal = normalize(i.normal);
    float crossSign = (i.tangent.w > 0.0 ? 1.0 : -1.0) * unity_WorldTransformParams.w;
    float3 binormal = cross(i.normal.xyz, i.tangent.xyz) * crossSign;
    if (!isFrontFace && _FlipBackfaceNormals == 1){
        i.normal = -i.normal;
        localNormalSign = -1;
    }
    return float3x3(i.tangent.xyz, binormal, i.normal.xyz);
}

void CalculateViewDirection(v2f i, float3x3 tangentToWorld, out float3 viewDir, out float3 tangentViewDir){
    viewDir = normalize(_WorldSpaceCameraPos.xyz - i.worldPos);
    tangentViewDir = mul(tangentToWorld, viewDir);
}

float SampleBakedOcclusion(float2 lightmapUV, float3 worldPos){
    #if defined (SHADOWS_SHADOWMASK)
        #if defined(LIGHTMAP_ON)
            #if defined(_BICUBIC_SAMPLING_ON)
                float4 rawOcclusionMask = SampleShadowMaskBicubic(lightmapUV.xy);
            #else
                float4 rawOcclusionMask = UNITY_SAMPLE_TEX2D(unity_ShadowMask, lightmapUV.xy);
            #endif
        #else
            float4 rawOcclusionMask = float4(1.0, 1.0, 1.0, 1.0);
            #if UNITY_LIGHT_PROBE_PROXY_VOLUME
                if (unity_ProbeVolumeParams.x == 1.0){
                    rawOcclusionMask = LPPV_SampleProbeOcclusion(worldPos);
                }
                else {
                    #if defined(_BICUBIC_SAMPLING_ON)
                        rawOcclusionMask = SampleShadowMaskBicubic(lightmapUV.xy);
                    #else
                        rawOcclusionMask = UNITY_SAMPLE_TEX2D(unity_ShadowMask, lightmapUV.xy);
                    #endif
                }
            #else
                #if defined(_BICUBIC_SAMPLING_ON)
                    rawOcclusionMask = SampleShadowMaskBicubic(lightmapUV.xy);
                #else
                    rawOcclusionMask = UNITY_SAMPLE_TEX2D(unity_ShadowMask, lightmapUV.xy);
                #endif
            #endif
        #endif
        return saturate(dot(rawOcclusionMask, unity_OcclusionMaskSelector));

    #else

        //In forward dynamic objects can only get baked occlusion from LPPV, light probe occlusion is done on the CPU by attenuating the light color.
        float atten = 1.0f;
        #if defined(UNITY_INSTANCING_ENABLED) && defined(UNITY_USE_SHCOEFFS_ARRAYS)
            // ...unless we are doing instancing, and the attenuation is packed into SHC array's .w component.
            atten = unity_SHC.w;
        #endif

        #if UNITY_LIGHT_PROBE_PROXY_VOLUME && !defined(LIGHTMAP_ON) && !UNITY_STANDARD_SIMPLE
            float4 rawOcclusionMask = atten.xxxx;
            if (unity_ProbeVolumeParams.x == 1.0)
                rawOcclusionMask = LPPV_SampleProbeOcclusion(worldPos);
            return saturate(dot(rawOcclusionMask, unity_OcclusionMaskSelector));
        #endif

        return atten;
    #endif
}

// Modified version of https://github.com/TwoTailsGames/Unity-Built-in-Shaders/blob/master/CGIncludes/UnityCG.cginc#L872
// Called in the shadowcaster when vertex manipulation is enabled because the offsets are calculated in world space, so we're going world --> clip instead of object --> clip
float4 UnityClipSpaceShadowCasterWorldPos(float4 worldPos, float3 wNormal){
    float4 wPos = worldPos;

    if (unity_LightShadowBias.z != 0.0){
        float3 wLight = normalize(UnityWorldSpaceLightDir(wPos.xyz));

        // apply normal offset bias (inset position along the normal)
        // bias needs to be scaled by sine between normal and light direction
        // (http://the-witness.net/news/2013/09/shadow-mapping-summary-part-1/)
        //
        // unity_LightShadowBias.z contains user-specified normal offset amount
        // scaled by world space texel size.

        float shadowCos = dot(wNormal, wLight);
        float shadowSine = sqrt(1-shadowCos*shadowCos);
        float normalBias = unity_LightShadowBias.z * shadowSine;

        wPos.xyz -= wNormal * normalBias;
    }

    return mul(UNITY_MATRIX_VP, wPos);
}

float FadeShadows (float3 worldPos, float2 lmuv, float atten) {
    #if defined(HANDLE_SHADOWS_BLENDING_IN_GI)
        float bakedAtten = SampleBakedOcclusion(lmuv, worldPos);
        float zDist = dot(_WorldSpaceCameraPos - worldPos, UNITY_MATRIX_V[2].xyz);
        float fadeDist = UnityComputeShadowFadeDistance(worldPos, zDist);
        atten = UnityMixRealtimeAndBakedShadows(atten, bakedAtten, UnityComputeShadowFade(fadeDist));
    #endif
    return atten;
}

#if defined(_SUBSURFACE_ON)
half GetLightFalloff(v2f i, float3 worldPos){
    #if defined(POINT)
        unityShadowCoord3 lightCoord = mul(unity_WorldToLight, unityShadowCoord4(worldPos, 1)).xyz;
        return tex2D(_LightTexture0, dot(lightCoord, lightCoord).rr).r;
    #elif defined(SPOT)
        DECLARE_LIGHT_COORD(i, worldPos);
        return (lightCoord.z > 0) * UnitySpotCookie(lightCoord) * UnitySpotAttenuate(lightCoord.xyz);
    #elif defined(POINT_COOKIE)
        DECLARE_LIGHT_COORD(i, worldPos);
        return tex2D(_LightTextureB0, dot(lightCoord, lightCoord).rr).r * texCUBE(_LightTexture0, lightCoord).w;
    #elif defined(DIRECTIONAL_COOKIE)
        DECLARE_LIGHT_COORD(i, worldPos);
        return tex2D(_LightTexture0, lightCoord).w;
    #else
        return 1;
    #endif
}
#endif

float3 DecodeDirectionalLightmap(float3 color, float4 dirTex, float3 normalWorld, float strength){
    float halfLambert = dot(normalWorld, dirTex.xyz - 0.5) + 0.5;
    halfLambert /= max(1e-4h, dirTex.w);
    return color * max(0, lerp(1, halfLambert, strength));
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
    indirect.r = NonlinearSH(unity_SHAr.w, unity_SHAr.xyz, normal);
    indirect.g = NonlinearSH(unity_SHAg.w, unity_SHAg.xyz, normal);
    indirect.b = NonlinearSH(unity_SHAb.w, unity_SHAb.xyz, normal);
    return indirect;
}

#if defined(_SUBSURFACE_ON)
static half subsurfaceWrap;
static half3 subsurfaceWrapTint;

static const half subsurfaceBackWrap = 0.25;

half SubsurfaceL1Scale(half wrap){
    return 1 - wrap * 0.5;
}

half SubsurfaceL2Scale(half wrap){
    return (1 - wrap) * (1 - wrap);
}

void InitializeSubsurface(v2f i, InputData id, half omr, out half3 tint){
    half translucency = pow(1 - SampleTexture(_ThicknessMap, i.uv0.xy).r, max(_ThicknessMapPower, 0.01));
    half3 color = _ScatterCol * lerp(1, id.baseColor.rgb, _ScatterBaseColorTint);
    tint = color * translucency * omr;
    #if defined(_ALPHAPREMULTIPLY_ON)
        tint *= id.alpha;
    #endif
    subsurfaceWrap = _WrappingFactor * translucency;
    subsurfaceWrapTint = color / max(max(color.r, color.g), max(color.b, 0.0001));
}

float3 TintSubsurfaceWrap(float3 wrapped, float3 plain){
    return min(wrapped, plain) + max(wrapped - plain, 0) * subsurfaceWrapTint;
}

float3 WrapSubsurface(float3 plain, float3 L0){
    return TintSubsurfaceWrap(lerp(L0, plain, SubsurfaceL1Scale(subsurfaceWrap)), plain);
}

void EvaluateSHSubsurface(float3 normal, float3 L0, float3 L1r, float3 L1g, float3 L1b, out float3 front, out float3 back){
    float3 l1 = float3(dot(L1r, normal), dot(L1g, normal), dot(L1b, normal));
    front = WrapSubsurface(L0 + l1, L0);
    back = L0 - l1 * SubsurfaceL1Scale(subsurfaceBackWrap);
}

void ShadeSHSubsurface(float3 normal, out float3 front, out float3 back){
    #if defined(BAKERY_SHNONLINEAR)
        half l1Scale = SubsurfaceL1Scale(subsurfaceWrap);
        half backL1Scale = SubsurfaceL1Scale(subsurfaceBackWrap);
        float3 wrapped;
        wrapped.r = NonlinearSH(unity_SHAr.w, unity_SHAr.xyz * l1Scale, normal);
        wrapped.g = NonlinearSH(unity_SHAg.w, unity_SHAg.xyz * l1Scale, normal);
        wrapped.b = NonlinearSH(unity_SHAb.w, unity_SHAb.xyz * l1Scale, normal);
        front = TintSubsurfaceWrap(wrapped, ShadeSHNL(normal));
        back.r = NonlinearSH(unity_SHAr.w, unity_SHAr.xyz * backL1Scale, -normal);
        back.g = NonlinearSH(unity_SHAg.w, unity_SHAg.xyz * backL1Scale, -normal);
        back.b = NonlinearSH(unity_SHAb.w, unity_SHAb.xyz * backL1Scale, -normal);
    #else
        float3 l2Constant = float3(unity_SHBr.z, unity_SHBg.z, unity_SHBb.z) / 3.0;
        float3 l0 = float3(unity_SHAr.w, unity_SHAg.w, unity_SHAb.w) + l2Constant;
        float3 l1 = float3(dot(unity_SHAr.xyz, normal), dot(unity_SHAg.xyz, normal), dot(unity_SHAb.xyz, normal));
        float3 l2 = SHEvalLinearL2(float4(normal, 1)) - l2Constant;
        float3 wrapped = l0 + l1 * SubsurfaceL1Scale(subsurfaceWrap) + l2 * SubsurfaceL2Scale(subsurfaceWrap);
        front = TintSubsurfaceWrap(wrapped, l0 + l1 + l2);
        back = l0 - l1 * SubsurfaceL1Scale(subsurfaceBackWrap) + l2 * SubsurfaceL2Scale(subsurfaceBackWrap);
        #ifdef UNITY_COLORSPACE_GAMMA
            front = LinearToGammaSpace(front);
            back = LinearToGammaSpace(back);
        #endif
    #endif
}
#endif

float3 GetUnitySH(float3 normal, out float3 back){
    back = 0;
    #if defined(_SUBSURFACE_ON)
        float3 front;
        ShadeSHSubsurface(normal, front, back);
        return max(0, front);
    #elif defined(BAKERY_SHNONLINEAR)
        return max(0, ShadeSHNL(normal));
    #else
        return max(0, ShadeSH9(float4(normal, 1)));
    #endif
}

float3 EvaluateLightVolume(float3 normal, out float3 back){
    back = 0;
    #if defined(_SUBSURFACE_ON)
        float3 front;
        EvaluateSHSubsurface(normal, lightVolumeL0, lightVolumeL1r, lightVolumeL1g, lightVolumeL1b, front, back);
        return front;
    #else
        return LightVolumeEvaluate(normal, lightVolumeL0, lightVolumeL1r, lightVolumeL1g, lightVolumeL1b);
    #endif
}

#if defined(_SUBSURFACE_ON)
    static const float lightVolumeShading = 0;
#else
    static const float lightVolumeShading = 1;
#endif

#if defined(_LIGHTVOLUMES_ON)
float3 GetLightVolumeF0(InputData id){
    #if defined(_WORKFLOW_SPECULAR_ON)
        return id.specular.rgb;
    #else
        return lerp(0.04, id.baseColor, id.metallic);
    #endif
}

float3 GetLightVolumeHighlight(InputData id, float3 viewDir){
    float3 highlight = 0;
    [branch]
    if (_LightVolumeSpecularity != 0)
        highlight = LightVolumeSpecularDominant(GetLightVolumeF0(id), 1-id.roughness, id.normal, viewDir, lightVolumeL0, lightVolumeL1r, lightVolumeL1g, lightVolumeL1b);
    return highlight;
}
#endif

float3 GetSH(v2f i, InputData id, float3 viewDir, out float3 back){
    #if defined(_LIGHTVOLUMES_ON)
        [branch]
        if (_UdonLightVolumeEnabled == 1 && _LightVolumesToggle == 1){
            #if defined(_LIGHTVOLUMES_PERLIGHT_ON)
                LightVolumeSHSpecular(i.worldPos, lightVolumeL0, lightVolumeL1r, lightVolumeL1g, lightVolumeL1b, lvSpec, GetLightVolumeF0(id), 1-id.roughness, id.normal, viewDir, i.normal*_LightVolumeBias, lightVolumeShading);
            #else
                LightVolumeSH(i.worldPos, lightVolumeL0, lightVolumeL1r, lightVolumeL1g, lightVolumeL1b, i.normal*_LightVolumeBias, id.normal, lightVolumeShading);
                lvSpec = GetLightVolumeHighlight(id, viewDir);
            #endif
            float3 lvBack;
            float3 lvSH = EvaluateLightVolume(id.normal, lvBack);
            [branch]
            if (_LightVolumeStrength < 1){
                float3 unityBack;
                float3 unitySH = GetUnitySH(id.normal, unityBack);
                back = lerp(unityBack, lvBack, _LightVolumeStrength);
                return lerp(unitySH, lvSH, _LightVolumeStrength);
            }
            else {
                back = lvBack;
                return lvSH;
            }
        }
        else {
            return GetUnitySH(id.normal, back);
        }
    #else
        return GetUnitySH(id.normal, back);
    #endif
}

float3 GetRealtimeIndirectLighting(v2f i, InputData id, float3 viewDir, out float3 back){
    float3 indirectCol = 0;
    back = 0;
    #if UNITY_LIGHT_PROBE_PROXY_VOLUME
        if (unity_ProbeVolumeParams.x == 1){
            #if defined(_SUBSURFACE_ON)
                float3 lppvFront = SHEvalLinearL0L1_SampleProbeVolume(float4(id.normal, 1), i.worldPos);
                float3 lppvBack = SHEvalLinearL0L1_SampleProbeVolume(float4(-id.normal, 1), i.worldPos);
                float3 l0 = (lppvFront + lppvBack) * 0.5;
                float3 l1 = (lppvFront - lppvBack) * 0.5;
                indirectCol = max(0, WrapSubsurface(lppvFront, l0));
                back = l0 - l1 * SubsurfaceL1Scale(subsurfaceBackWrap);
            #else
                indirectCol = max(0, SHEvalLinearL0L1_SampleProbeVolume(float4(id.normal, 1), i.worldPos));
            #endif
        }
        else {
            indirectCol = GetSH(i, id, viewDir, back);
        }
    #else
        indirectCol = GetSH(i, id, viewDir, back);
    #endif
    return indirectCol;
}

void GetIndirectLighting(v2f i, InputData id, float3 viewDir, inout float3 indirectCol, inout float3 lmSpec, inout float3 indirectBack, float3 tangentViewDir, float atten) {
    indirectCol = 0;
    lmSpec = 0;
    indirectBack = 0;

    #if defined(BASE_PASS)
        #if defined(LIGHTMAP_ON) || defined(DYNAMICLIGHTMAP_ON)
            #if defined(LIGHTMAP_ON)
                #if defined(_BICUBIC_SAMPLING_ON)
                    indirectCol = DecodeLightmap(SampleLightmapBicubic(i.lightmapUV));
                    #if defined(DIRLIGHTMAP_COMBINED) || defined(BAKERY_MONOSH)
                        float4 lightmapDir = SampleLightmapDirBicubic(i.lightmapUV);
                    #endif
                #else
                    indirectCol = DecodeLightmap(UNITY_SAMPLE_TEX2D(unity_Lightmap, i.lightmapUV));
                    #if defined(DIRLIGHTMAP_COMBINED) || defined(BAKERY_MONOSH)
                        float4 lightmapDir = UNITY_SAMPLE_TEX2D_SAMPLER(unity_LightmapInd, unity_Lightmap, i.lightmapUV);
                    #endif
                #endif

                #if defined(_SUBSURFACE_ON)
                    indirectBack = indirectCol;
                    float3 lightmapL0 = indirectCol;
                #endif

                float bakeryLMSpecRough = saturate(id.roughness + _BakeryLMSpecRoughness);
                bakeryLMSpecRough *= bakeryLMSpecRough; // max(0.001, id.roughness); - looks terrible lol
                #if defined(BAKERY_MONOSH)
                    BakeryMonoSH(indirectCol, lmSpec, lightmapDir, id.normal, viewDir, bakeryLMSpecRough);
                #elif defined(BAKERY_RNM)
                    BakeryRNMLightmapAndSpecular(indirectCol, i.lightmapUV, lmSpec, id.tsNormal, tangentViewDir, viewDir, bakeryLMSpecRough);
                #elif defined(BAKERY_SH)
                    BakerySHLightmapAndSpecular(indirectCol, i.lightmapUV, lmSpec, id.normal, viewDir, bakeryLMSpecRough);
                #else
                    #if defined(DIRLIGHTMAP_COMBINED)
                        indirectCol = DecodeDirectionalLightmap(indirectCol, lightmapDir, id.normal, 1.5);
                    #endif
                #endif
                #if defined(_SUBSURFACE_ON)
                    indirectCol = WrapSubsurface(indirectCol, lightmapL0);
                #endif

                #if defined(LIGHTMAP_SHADOW_MIXING) && !defined(SHADOWS_SHADOWMASK) && defined(SHADOWS_SCREEN)
                    indirectCol = SubtractMainLightWithRealtimeAttenuationFromLightmap(indirectCol, atten, 0, id.normal);
                #endif
            #endif

            #if defined(DYNAMICLIGHTMAP_ON)
                if (_IgnoreRealtimeGI != 1){
                    #if defined(_BICUBIC_SAMPLING_ON)
                        float4 realtimeColorTex = SampleDynamicLightmapBicubic(i.lightmapUV.zw);
                    #else
                        float4 realtimeColorTex = UNITY_SAMPLE_TEX2D(unity_DynamicLightmap, i.lightmapUV.zw);
                    #endif
                    float3 realtimeColor = DecodeRealtimeLightmap(realtimeColorTex);
                    #if defined(DIRLIGHTMAP_COMBINED)
                        #if defined(_BICUBIC_SAMPLING_ON)
                            float4 realtimeDirTex = SampleDynamicLightmapDirBicubic(i.lightmapUV.zw);
                        #else
                            float4 realtimeDirTex = UNITY_SAMPLE_TEX2D_SAMPLER(unity_DynamicDirectionality, unity_DynamicLightmap, i.lightmapUV.zw);
                        #endif
                        float3 realtimeLight = DecodeDirectionalLightmap(realtimeColor, realtimeDirTex, id.normal, 1.5);
                    #else
                        float3 realtimeLight = realtimeColor;
                    #endif
                    #if defined(_SUBSURFACE_ON)
                        realtimeLight = WrapSubsurface(realtimeLight, realtimeColor);
                        indirectBack += realtimeColor;
                    #endif
                    indirectCol += realtimeLight;
                }
            #endif

            #if defined(_LIGHTVOLUMES_ON)
                [branch]
                if (_UdonLightVolumeEnabled == 1 && _AdditiveLightVolumesToggle == 1 && _LightVolumesToggle == 1){
                    #if defined(_LIGHTVOLUMES_PERLIGHT_ON)
                        LightVolumeAdditiveSHSpecular(i.worldPos, lightVolumeL0, lightVolumeL1r, lightVolumeL1g, lightVolumeL1b, lvSpec, GetLightVolumeF0(id), 1-id.roughness, id.normal, viewDir, i.normal*_LightVolumeBias, 1);
                    #else
                        LightVolumeAdditiveSH(i.worldPos, lightVolumeL0, lightVolumeL1r, lightVolumeL1g, lightVolumeL1b, i.normal*_LightVolumeBias, id.normal, 1);
                        lvSpec = GetLightVolumeHighlight(id, viewDir);
                    #endif
                    float3 unusedBack;
                    indirectCol += EvaluateLightVolume(id.normal, unusedBack) * _AdditiveLightVolumeStrength;
                }
            #endif

            #if defined(_SUBSURFACE_ON) && defined(_LIGHTVOLUMES_ON)
                [branch]
                if (_UdonLightVolumeEnabled == 1 && _LightVolumesToggle == 1 && _ScatterAmbient > 0){
                    float3 backL0, backL1r, backL1g, backL1b, unusedFront;
                    LightVolumeSH(i.worldPos, backL0, backL1r, backL1g, backL1b, i.normal*_LightVolumeBias, -id.normal, 1);
                    EvaluateSHSubsurface(id.normal, backL0, backL1r, backL1g, backL1b, unusedFront, indirectBack);
                }
            #endif

        #else
            indirectCol = GetRealtimeIndirectLighting(i, id, viewDir, indirectBack);
        #endif
    #endif
}

float3 Shade4PointLightsNoPopIn(
    float4 lightPosX, float4 lightPosY, float4 lightPosZ,
    float3 lightColor0, float3 lightColor1, float3 lightColor2, float3 lightColor3,
    float4 lightAttenSq,
    float3 pos, float3 normal)
{
    float4 toLightX = lightPosX - pos.x;
    float4 toLightY = lightPosY - pos.y;
    float4 toLightZ = lightPosZ - pos.z;

    float4 lengthSq = 0;
    lengthSq += toLightX * toLightX;
    lengthSq += toLightY * toLightY;
    lengthSq += toLightZ * toLightZ;

    lengthSq = max(lengthSq, 0.000001);

    float4 ndotl = 0;
    ndotl += toLightX * normal.x;
    ndotl += toLightY * normal.y;
    ndotl += toLightZ * normal.z;

    float4 corr = rsqrt(lengthSq);
    ndotl = max (float4(0,0,0,0), ndotl * corr);

    float4 atten = 1.0 / (1.0 + lengthSq * lightAttenSq);
    atten = linearstep(float4(0.05,0.05,0.05,0.05), float4(1,1,1,1), atten);
    float4 diff = ndotl * atten;

    float3 col = 0;
    col += lightColor0 * diff.x;
    col += lightColor1 * diff.y;
    col += lightColor2 * diff.z;
    col += lightColor3 * diff.w;
    return col;
}

float3 GetVertexLightColor(v2f i, InputData id){
    float3 vLightCol = 0;
    #if defined(BASE_PASS) && !defined(SHADER_API_MOBILE)
        [branch]
        if (i.uv5.z > 0.5){
            vLightCol = Shade4PointLightsNoPopIn(unity_4LightPosX0, unity_4LightPosY0,
                unity_4LightPosZ0, unity_LightColor[0].rgb,
                unity_LightColor[1].rgb, unity_LightColor[2].rgb,
                unity_LightColor[3].rgb, unity_4LightAtten0,
                i.worldPos, id.normal
            );
        }
    #endif
    return vLightCol;
}

#if defined(_SUBSURFACE_ON)
half3 GetSubsurfaceLight(float3 normal, float3 viewDir, float3 lightDir, half3 lightCol, half atten, half scatterAtten, inout half3 transmitted){
    float NdotL = dot(normal, lightDir);
    half wrapped = saturate((NdotL + subsurfaceWrap) / ((1 + subsurfaceWrap) * (1 + subsurfaceWrap)));
    half lit = min(wrapped, saturate(NdotL));

    half back = saturate((subsurfaceBackWrap - NdotL) / ((1 + subsurfaceBackWrap) * (1 + subsurfaceBackWrap)));
    half forward = pow(saturate(dot(viewDir, -(lightDir + normal * _ScatterDist))), _ScatterPow) / UNITY_PI;
    transmitted += lightCol * scatterAtten * lerp(back, forward, _ScatterDirectionality);

    return lightCol * (lit * atten + (wrapped - lit) * scatterAtten * subsurfaceWrapTint);
}

half3 GetSubsurfaceVertexLights(v2f i, InputData id, float3 viewDir, inout half3 transmitted){
    half3 diffuse = 0;
    #if defined(BASE_PASS) && !defined(SHADER_API_MOBILE)
        [branch]
        if (i.uv5.z > 0.5){
            float4 toLightX = unity_4LightPosX0 - i.worldPos.x;
            float4 toLightY = unity_4LightPosY0 - i.worldPos.y;
            float4 toLightZ = unity_4LightPosZ0 - i.worldPos.z;
            float4 lengthSq = max(toLightX * toLightX + toLightY * toLightY + toLightZ * toLightZ, 0.000001);
            float4 corr = rsqrt(lengthSq);
            float4 ndotl = (toLightX * id.normal.x + toLightY * id.normal.y + toLightZ * id.normal.z) * corr;
            float4 vdotl = (toLightX * viewDir.x + toLightY * viewDir.y + toLightZ * viewDir.z) * corr;
            float4 atten = 1.0 / (1.0 + lengthSq * unity_4LightAtten0);
            atten = linearstep(float4(0.05,0.05,0.05,0.05), float4(1,1,1,1), atten);

            float4 wrapped = saturate((ndotl + subsurfaceWrap) / ((1 + subsurfaceWrap) * (1 + subsurfaceWrap)));
            float4 lit = min(wrapped, saturate(ndotl));
            float4 scattered = wrapped - lit;
            float4 back = saturate((subsurfaceBackWrap - ndotl) / ((1 + subsurfaceBackWrap) * (1 + subsurfaceBackWrap)));
            float4 forward = pow(saturate(-vdotl - _ScatterDist * dot(viewDir, id.normal)), _ScatterPow) / UNITY_PI;
            float4 through = atten * lerp(back, forward, _ScatterDirectionality);
            [unroll]
            for (int l = 0; l < 4; l++){
                diffuse += unity_LightColor[l].rgb * atten[l] * (lit[l] + scattered[l] * subsurfaceWrapTint);
                transmitted += unity_LightColor[l].rgb * through[l];
            }
        }
    #endif
    return diffuse;
}
#endif

float3 GetSpecularTint(InputData id, out float omr){
    #if defined(_WORKFLOW_SPECULAR_ON)
        omr = 1.0 - max(max(id.specular.r, id.specular.g), id.specular.b);
        return id.specular.rgb;
    #else
        omr = unity_ColorSpaceDielectricSpec.a - id.metallic * unity_ColorSpaceDielectricSpec.a;
        return lerp(unity_ColorSpaceDielectricSpec.rgb, id.baseColor, id.metallic);
    #endif
}

void InitializeLightingData(v2f i, inout InputData id, inout LightingData ld, float3 viewDir, float3 tangentViewDir, float atten, half scatterAtten){

    float omr;
    ld.specularTint = GetSpecularTint(id, omr);
    float3 lightDir = Unity_SafeNormalize(UnityWorldSpaceLightDir(i.worldPos));
    float NdotL = saturate(dot(id.normal, lightDir));
    ld.isRealtime = any(_WorldSpaceLightPos0.xyz);
    half horizonFade = GetHorizonFade(_WorldSpaceLightPos0.y);
    half3 lightCol = _LightColor0.rgb * horizonFade;
    atten = lerp(1, atten, horizonFade);
    #if defined(BASE_PASS) && defined(LIGHTMAP_ON) && defined(LIGHTMAP_SHADOW_MIXING) && !defined(SHADOWS_SHADOWMASK) && defined(SHADOWS_SCREEN)
        lightCol = 0;
        ld.isRealtime = false;
    #endif

    #if defined(_SUBSURFACE_ON)
        half3 subsurfaceTint;
        InitializeSubsurface(i, id, omr, subsurfaceTint);
        half3 transmitted = 0;
        float3 vLightCol = GetSubsurfaceVertexLights(i, id, viewDir, transmitted);
        float3 directCol = GetSubsurfaceLight(id.normal, viewDir, lightDir, lightCol, atten, scatterAtten, transmitted) + vLightCol;
        ld.highlightLightCol = lightCol * atten * NdotL;
    #else
        float3 vLightCol = GetVertexLightColor(i, id);
        float3 directCol = (lightCol * atten * NdotL) + vLightCol;
    #endif
    float3 indirectCol = 0;
    float3 indirectBack = 0;

    GetIndirectLighting(i, id, viewDir, indirectCol, ld.lmSpec, indirectBack, tangentViewDir, atten);
    #if defined(_SUBSURFACE_ON)
        ld.subsurfaceCol = subsurfaceTint * (transmitted * _ScatterIntensity + max(0, indirectBack) * _ScatterAmbient);
    #endif

    ld.directCol = directCol;
    ld.indirectCol = indirectCol;
    ld.vLightCol = vLightCol;
    ld.lightDir = lightDir;
    ld.viewDir = viewDir;
    ld.NdotL = NdotL;
    ld.atten = atten;
    ld.omr = omr;
    ld.specularOcclusion = 1;

    id.diffuse.rgb = PreMultiplyAlpha(id.diffuse.rgb, id.alpha, ld.omr, id.alpha);
    
}

#endif