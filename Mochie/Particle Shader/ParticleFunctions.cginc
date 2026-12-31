#ifndef PARTICLE_FUNCTIONS_INCLUDED
#define PARTICLE_FUNCTIONS_INCLUDED

#if !defined(PARTICLES_PRO)
ParticleUV GetUVs(v2f i, int mode, float4 scaleOffset, float2 speed, float polarRadius, float polarRotation, float polarSpeed){
    ParticleUV p;
    p.uv = ScaleOffsetScrollUV(i.uv0.xy, scaleOffset.xy, scaleOffset.zw, speed);
    return p;
}
#endif

#if defined(_FLIPBOOK_BLENDING)
v2f GetNextFrame(v2f i){
    i.uv0.xy = i.uv0.zw;
    return i;
}
#endif

float GetAudioLinkBand(audioLinkData al, int band, float remapMin, float remapMax){
    if (!al.textureExists)
        return 1;
    float4 bands = float4(al.bass, al.lowMid, al.upperMid, al.treble);
    return Remap(bands[band], _AudioLinkRemapMin, _AudioLinkRemapMax, remapMin, remapMax);
}

void InitializeAudioLink(inout audioLinkData al){
    al.textureExists = AudioLinkIsAvailable();
    if (al.textureExists){
        al.bass = AudioLinkData(ALPASS_AUDIOBASS);
        al.lowMid = AudioLinkData(ALPASS_AUDIOLOWMIDS);
        al.upperMid = AudioLinkData(ALPASS_AUDIOHIGHMIDS);
        al.treble = AudioLinkData(ALPASS_AUDIOTREBLE);
    }
}

#if defined(_DISTORTION_ON)
float3 ApplyDistortionBlend(v2f i, inout float4 baseColor){
    i.uvGrab.xy /= i.uvGrab.w;
    float3 grabCol = MOCHIE_SAMPLE_TEX2D_SCREENSPACE(_ParticleGrab, i.uvGrab.xy).rgb;
    #if defined(_ALPHAPREMULTIPLY_ON)
        grabCol *= baseColor.a;
    #endif
    baseColor.rgb = lerp(baseColor.rgb, grabCol, _DistortionBlend);
    return grabCol * _DistortionBlend;
}

float2 GetMeshRefraction(v2f i){
    float2 offset = 0;
    if (_MeshRefraction == 1){
        float3 vNormalDir = normalize(i.normal) * faceSign;
        float3 viewDir = normalize(_WorldSpaceCameraPos.xyz - i.worldPos);
        float2 IOR = (_RefractionIOR - 1) * mul(UNITY_MATRIX_V, float4(vNormalDir, 0)).xy;
        float2 meshOffset = IOR * (1-dot(vNormalDir, viewDir));
        offset = float2(meshOffset.x, -(meshOffset.y * _ProjectionParams.x));
    }
    return offset;
}

void ApplyDistortion(inout v2f i, inout ParticleUV uv, float alpha, audioLinkData al, out float3 offset){
    #if defined(_AUDIOLINK_ON)
        if (_AudioLinkDistortionStrength > 0){
            float alDistortion = GetAudioLinkBand(al, _AudioLinkDistortionBand, _AudioLinkRemapDistortionMin, _AudioLinkRemapDistortionMax);
            _DistortionStr *= lerp(1, alDistortion, _AudioLinkDistortionStrength * _AudioLinkStrength);
        }
    #endif
    ParticleUV normalMapUV = GetUVs(i, _NormalMapUVMode, _NormalMap_ST, _NormalMapSpeed, _NormalMapPolarRadius, _NormalMapPolarRotation, _NormalMapPolarSpeed);
    float4 normalMap = SampleParticleTex(_NormalMap, normalMapUV);
    #if defined(_FLIPBOOK_BLENDING)
        normalMapUV = GetUVs(GetNextFrame(i), _NormalMapUVMode, _NormalMap_ST, _NormalMapSpeed, _NormalMapPolarRadius, _NormalMapPolarRotation, _NormalMapPolarSpeed);
        float4 normalMap2 = SampleParticleTex(_NormalMap, normalMapUV);
        normalMap = lerp(normalMap, normalMap2, i.animBlend.x);
    #endif
    float3 normal = UnpackNormal(normalMap);
    offset = normal * alpha * _DistortionStr * ((i.color.r + i.color.b + i.color.g)/3.0);
    offset.xy += GetMeshRefraction(i);

    #if SOFTENING_ENABLED
        offset *= fade;
    #endif
    #if SCREEN_DISTORTION_ENABLED
        i.uvGrab.xy += EyeUVOffsetToScreenUV(offset.xy);
    #endif
    #if defined(_DISTORTION_UV_ON)
        i.uv0.xy += offset;
        i.uv0.zw += offset;
        uv.uv += offset;
    #endif
}
#endif

void ApplyHSVFilter(inout float4 col, audioLinkData al){
    float3 baseCol = col.rgb;
    _Hue += frac(GetTime().y*_AutoShiftSpeed) * _AutoShift;
    #if defined(UNITY_PASS_FORWARDADD)
        float neutral = 0;
        float weight = 1;
        float pivot = 0;
    #else
        float neutral = blendNeutral;
        float weight = max(blendWeight, 0.0001);
        #if defined(_ALPHAPREMULTIPLY_ON)
            weight = max(weight, max(col.r, max(col.g, col.b)));
        #endif
        float pivot = 0.5;
    #endif
    float3 filteredCol = neutral + (col.rgb - neutral) / weight;
    [branch]
    if (frac(_Hue) != 0 || _MonoTint == 1){
        if (_HueMode == 0)
            filteredCol = HueShift(filteredCol, _Hue, _MonoTint);
        else
            filteredCol = HueShiftOklab(filteredCol, _Hue, _MonoTint);
    }
    filteredCol = GetSaturation(filteredCol, _Saturation);
    [branch]
    if (_HDR > 0)
        filteredCol = lerp(filteredCol, GetHDR(filteredCol), _HDR);
    filteredCol = lerp(pivot, filteredCol, _Contrast) * _Brightness;
    col.rgb = neutral + (filteredCol - neutral) * weight;
    #if defined(_AUDIOLINK_ON)
        if (_AudioLinkFilterStrength > 0){
            float alFilter = GetAudioLinkBand(al, _AudioLinkFilterBand, _AudioLinkRemapFilterMin, _AudioLinkRemapFilterMax);
            alFilter = lerp(1, alFilter, _AudioLinkFilterStrength * _AudioLinkStrength);
            col.rgb = lerp(baseCol, col.rgb, alFilter);
        }
    #endif
}

#if SOFTENING_ENABLED
void Softening(v2f i, inout float fade){
    float2 screenUV = i.projPos.xy / i.projPos.w;
    #if UNITY_UV_STARTS_AT_TOP
        if (_CameraDepthTexture_TexelSize.y < 0) {
            screenUV.y = 1 - screenUV.y;
        }
    #endif
    float sceneZ = LinearEyeDepthOnRay(MOCHIE_SAMPLE_TEX2D_SCREENSPACE(_CameraDepthTexture, screenUV).r, i.projPos.zw);
    float partZ = i.projPos.w;
    fade = saturate((1-_SoftenStr) * (sceneZ-partZ));
}
#endif

void ApplyEmission(v2f i, LightingData ld, audioLinkData al, inout float3 col){
    ParticleUV emissionMapUV = GetUVs(i, _EmissionMapUVMode, _EmissionMap_ST, _EmissionMapSpeed, _EmissionMapPolarRadius, _EmissionMapPolarRotation, _EmissionMapPolarSpeed);
    float3 emission = SampleParticleTex(_EmissionMap, emissionMapUV) * _EmissionColor;
    PARTICLES_PRO_LIGHT_REACTIVITY(ld, emission)
    #if defined(_AUDIOLINK_ON)
        if (_AudioLinkEmissionStrength > 0){
            float alEmiss = GetAudioLinkBand(al, _AudioLinkEmissionBand, _AudioLinkRemapEmissionMin, _AudioLinkRemapEmissionMax);
            alEmiss = lerp(1, alEmiss, _AudioLinkEmissionStrength * _AudioLinkStrength);
            emission *= alEmiss;
        }
    #endif
    col += emission * coverage;
}

float4 GetAlpha(v2f i){
    ParticleUV alphaMaskUV = GetUVs(i, _AlphaMaskUVMode, _AlphaMask_ST, _AlphaMaskSpeed, _AlphaMaskPolarRadius, _AlphaMaskPolarRotation, _AlphaMaskPolarSpeed);
    float alpha = SampleParticleTex(_AlphaMask, alphaMaskUV)[_AlphaMaskChannel];
    #if defined(_FLIPBOOK_BLENDING)
        alphaMaskUV = GetUVs(GetNextFrame(i), _AlphaMaskUVMode, _AlphaMask_ST, _AlphaMaskSpeed, _AlphaMaskPolarRadius, _AlphaMaskPolarRotation, _AlphaMaskPolarSpeed);
        float alphaBlend = SampleParticleTex(_AlphaMask, alphaMaskUV)[_AlphaMaskChannel];
        alpha = lerp(alpha, alphaBlend, i.animBlend.x);
    #endif
    return alpha;
}

float4 ApplyLayeredTex(v2f i, float4 texCol){
    float alpha = _BlendMode == 1 ? texCol.a : 1;
    ParticleUV secondTexUV = GetUVs(i, _SecondTexUVMode, _SecondTex_ST, _SecondTexSpeed, _SecondTexPolarRadius, _SecondTexPolarRotation, _SecondTexPolarSpeed);
    float4 secondTexCol = SampleParticleTex(_SecondTex, secondTexUV) * _SecondColor;
    switch (_TexBlendMode){
        case 0: texCol = lerp(secondTexCol*alpha, texCol, texCol.a); break;
        case 1: texCol.rgb += secondTexCol.rgb*alpha; break;
        case 2: texCol.rgb -= secondTexCol.rgb; break;
        case 3: texCol.rgb *= secondTexCol.rgb; break;
        default: break;
    }
    return texCol;
}

float4 GetBaseColor(inout v2f i, audioLinkData al, float alpha){

    ParticleUV mainTexUV = GetUVs(i, _MainTexUVMode, _MainTex_ST, _MainTexSpeed, _MainTexPolarRadius, _MainTexPolarRotation, _MainTexPolarSpeed);
    #if defined(_FLIPBOOK_BLENDING)
        ParticleUV nextFrameUV = GetUVs(GetNextFrame(i), _MainTexUVMode, _MainTex_ST, _MainTexSpeed, _MainTexPolarRadius, _MainTexPolarRotation, _MainTexPolarSpeed);
    #endif
    float4 baseCol = SampleParticleTex(_MainTex, mainTexUV);
    if (_AlphaSource == 1)
        baseCol.a = alpha;
    #if defined(_DISTORTION_ON)
        ApplyDistortion(i, mainTexUV, baseCol.a, al, offset);
        #if defined(_DISTORTION_UV_ON)
            baseCol = SampleParticleTex(_MainTex, mainTexUV);
            if (_AlphaSource == 1)
                baseCol.a = alpha;
        #endif
    #endif

    #if defined(_FLIPBOOK_BLENDING)
        #if defined(_DISTORTION_UV_ON)
            nextFrameUV.uv += offset.xy;
        #endif
        float4 blendedTex = SampleParticleTex(_MainTex, nextFrameUV);
        baseCol = lerp(baseCol, blendedTex, i.animBlend.x);
        if (_AlphaSource == 1)
            baseCol.a = alpha;
    #endif

    #if defined(_ALPHATEST_ON)
        #if defined(_AUDIOLINK_ON)
            if (_AudioLinkCutoutStrength > 0){
                float alCutout = GetAudioLinkBand(al, _AudioLinkCutoutBand, _AudioLinkRemapCutoutMin, _AudioLinkRemapCutoutMax);
                alCutout = lerp(1, alCutout, _AudioLinkCutoutStrength * _AudioLinkStrength);
                _Cutoff = lerp(1, _Cutoff, alCutout);
            }
        #endif
        if (_Cutoff == 1)
            _Cutoff += 1;
        cutoutAlpha = baseCol.a;
        clip(baseCol.a - _Cutoff);
    #endif

    #if defined(_LAYERED_TEX_ON)
        baseCol = ApplyLayeredTex(i, baseCol);
    #endif

    return baseCol;
}

float4 GetProjPos(float4 clipPos){
    return ComputeScreenPos(clipPos);
}

float GetFalloff(float3 center){
    float dist = distance(GetCameraPos(), center);
    float falloff = smoothstep(_MaxRange, clamp(_MinRange, 0, _MaxRange-0.001), dist);
    falloff *= smoothstep(clamp(_NearMinRange, 0, _NearMaxRange-0.001), _NearMaxRange, dist);
    return falloff;
}

float GetPulse(){
    float pulse = 1;
    switch (_Waveform){
        case 0: pulse = 0.5*(sin(GetTime().y * _PulseSpeed)+1); break;
        case 1: pulse = round((sin(GetTime().y * _PulseSpeed)+1)*0.5); break;
        case 2: pulse = abs((GetTime().y * (_PulseSpeed * 0.333)%2)-1); break;
        case 3: pulse = frac(GetTime().y * (_PulseSpeed * 0.2)); break;
        case 4: pulse = 1-frac(GetTime().y * (_PulseSpeed * 0.2)); break;
        default: break;
    }
    return lerp(1, pulse, _PulseStr);
}

#if defined(_NORMALMAP_ON)
float3x3 ConstructTBNMatrix(v2f i, float3 normal){
    float crossSign = (i.tangent.w > 0.0 ? 1.0 : -1.0) * unity_WorldTransformParams.w;
    float3 binormal = cross(normal, i.tangent.xyz) * crossSign;
    return float3x3(i.tangent.xyz, binormal, normal);
}

float3 GetNormal(v2f i, float3x3 tbn){
    ParticleUV normalMapLightingUV = GetUVs(i, _NormalMapLightingUVMode, _NormalMapLighting_ST, _NormalMapLightingSpeed, _NormalMapLightingPolarRadius, _NormalMapLightingPolarRotation, _NormalMapLightingPolarSpeed);
    float3 normalMap = UnpackScaleNormal(SampleParticleTex(_NormalMapLighting, normalMapLightingUV), _NormalMapLightingScale);
    #if defined(_FLIPBOOK_BLENDING)
        normalMapLightingUV = GetUVs(GetNextFrame(i), _NormalMapLightingUVMode, _NormalMapLighting_ST, _NormalMapLightingSpeed, _NormalMapLightingPolarRadius, _NormalMapLightingPolarRotation, _NormalMapLightingPolarSpeed);
        float3 blendedTex = UnpackScaleNormal(SampleParticleTex(_NormalMapLighting, normalMapLightingUV), _NormalMapLightingScale);
        normalMap = lerp(normalMap, blendedTex, i.animBlend.x);
    #endif
    return Unity_SafeNormalize(mul(normalMap, tbn));
}
#endif

#if defined(_LIGHTING_ON)
void InitializeInputData(v2f i, inout InputData id, audioLinkData al, float4 albedo){
    id.vNormal = normalize(i.normal) * faceSign;
    id.normal = id.vNormal;
    #if defined(_NORMALMAP_ON)
        float3x3 tbn = ConstructTBNMatrix(i, id.normal);
        id.normal = GetNormal(i, tbn);
    #endif

    #if defined(_WORKFLOW_PACKED_ON)
        ParticleUV packedMapUV = GetUVs(i, _PackedMapUVMode, _PackedMap_ST, _PackedMapSpeed, _PackedMapPolarRadius, _PackedMapPolarRotation, _PackedMapPolarSpeed);
        float4 packedMap = SampleParticleTex(_PackedMap, packedMapUV);
        id.metallic = packedMap[_MetallicChannel] * _PackedMetallicStrength;
        id.roughness = packedMap[_RoughnessChannel] * _PackedRoughnessStrength;
        id.occlusion = lerp(1, packedMap[_OcclusionChannel], _PackedOcclusionStrength);
    #else
        id.metallic = _Metallic;
        #if defined(_METALLIC_MAP_ON)
            ParticleUV metallicMapUV = GetUVs(i, _MetallicMapUVMode, _MetallicMap_ST, _MetallicMapSpeed, _MetallicMapPolarRadius, _MetallicMapPolarRotation, _MetallicMapPolarSpeed);
            id.metallic = SampleParticleTex(_MetallicMap, metallicMapUV).g * _Metallic;
        #endif
        id.roughness = _Roughness;
        #if defined(_ROUGHNESS_MAP_ON)
            ParticleUV roughnessMapUV = GetUVs(i, _RoughnessMapUVMode, _RoughnessMap_ST, _RoughnessMapSpeed, _RoughnessMapPolarRadius, _RoughnessMapPolarRotation, _RoughnessMapPolarSpeed);
            id.roughness = SampleParticleTex(_RoughnessMap, roughnessMapUV).g * _Roughness;
        #endif
        id.occlusion = 1;
        #if defined(_OCCLUSION_MAP_ON)
            ParticleUV occlusionMapUV = GetUVs(i, _OcclusionMapUVMode, _OcclusionMap_ST, _OcclusionMapSpeed, _OcclusionMapPolarRadius, _OcclusionMapPolarRotation, _OcclusionMapPolarSpeed);
            id.occlusion = lerp(1, SampleParticleTex(_OcclusionMap, occlusionMapUV).g, _Occlusion);
        #endif
    #endif
    id.albedo = albedo * _Color * i.color;
}
#endif

float4 GetColor(v2f i, float omr, float4 tex){
    float4 col = tex;
    #if defined(_ALPHABLEND_ON)
        col = i.color * tex * _Color;
        col.a *= globalAlpha;
        coverage = 1;
        blendWeight = 1;
    #elif defined(_ALPHAPREMULTIPLY_ON)
        tex *= _Color;
        float premulAlpha = tex.a * i.color.a;
        col.rgb = i.color.rgb * tex.rgb * premulAlpha;
        col.a = 1-omr + premulAlpha*omr;
        col *= globalAlpha;
        coverage = globalAlpha;
        blendWeight = col.a;
    #elif defined(_ALPHA_ADD_ON)
        col = i.color * tex * _Color;
        col.a *= globalAlpha;
        coverage = 1;
        blendWeight = 1;
    #elif defined(_ALPHA_ADD_SOFT_ON)
        col = i.color * tex * _Color;
        col.rgb *= col.a;
        col *= globalAlpha;
        coverage = col.a;
        blendWeight = col.a;
    #elif defined(_ALPHA_MUL_ON)
        float4 prev = i.color * tex * _Color;
        coverage = prev.a * globalAlpha;
        col = lerp(float4(1,1,1,1), prev, coverage);
        blendNeutral = 1;
        blendWeight = coverage;
    #elif defined(_ALPHA_MULX2_ON)
        col.rgb = i.color.rgb * tex.rgb * _Color.rgb * 2;
        col.a = i.color.a * tex.a * _Color.a;
        coverage = col.a * globalAlpha;
        col = lerp(float4(0.5,0.5,0.5,0.5), col, coverage);
        blendNeutral = 0.5;
        blendWeight = coverage;
    #else
        col.rgb = i.color.rgb * tex.rgb * _Color.rgb * globalAlpha;
        col.a = tex.a;
        coverage = globalAlpha;
        blendWeight = globalAlpha;
    #endif
    return col;
}

void ApplyFog(v2f i, inout float4 col, float3 grabShare, float grabBlend){
    #if defined(UNITY_PASS_FORWARDADD) || defined(_ALPHA_ADD_ON) || defined(_ALPHA_ADD_SOFT_ON)
        float3 fogCol = 0;
    #elif defined(_ALPHA_MUL_ON)
        float3 fogCol = 1;
    #elif defined(_ALPHA_MULX2_ON)
        float3 fogCol = 0.5;
    #elif defined(_ALPHAPREMULTIPLY_ON)
        float3 fogCol = unity_FogColor.rgb * col.a;
    #else
        float3 fogCol = unity_FogColor.rgb;
    #endif
    float4 ownCol = float4(col.rgb - grabShare, col.a);
    MOCHIE_APPLY_FOG_COLOR(i.fogCoord, ownCol, float4(fogCol * (1 - grabBlend), 0));
    col.rgb = ownCol.rgb + grabShare;
}
#endif // PARTICLE_FUNCTIONS_INCLUDED
