#ifndef WATER_LIGHT_INCLUDED
#define WATER_LIGHT_INCLUDED

float3 _LightDir;
float _LightDirToggle;
// Toward the scene's baked sun, w its brightness (luminance of color x intensity) when its own light is baked into the lightmaps,
// probes and volumes, else 0 (set by the editor)
float4 _BakedSunDir;
// Lightmapped water's light probes like unity_SHAr, w 0 without them (set by the editor, since Unity gives it the ambient probe)
float4 _WaterSHAr, _WaterSHAg, _WaterSHAb;
// The Light Volumes include declares their material settings
static float _LightVolumesActive = 0;

// The light that reaches the water: as bright as a white surface facing the sun, or facing up. sunLit is how much of the sun gets
// into the water, sunShare how much of the light under it comes straight from the sun, disc the sun's angular radius (sin, cos)
struct WaterLight {
    float3 sun;
    float3 sky;
    float3 dir;
    float sunLit;
    float sunShare;
    float2 disc;
};

float GetSunTransmission(float cosTheta){
    float t = 1 - saturate(cosTheta);
    return cosTheta > 0 ? 0.98 * (1 - t * t * t * t * t) : 0;
}

#define SUN_RADIUS 0.0047

bool HasRealtimeSun(){
    return _WorldSpaceLightPos0.w == 0 && any(_WorldSpaceLightPos0.xyz) && max(max(_LightColor0.r, _LightColor0.g), _LightColor0.b) > 0.0001;
}

// Toward the sun: the realtime light, else the baked sun, else Light Direction. With its override on, Light Direction stands in for
// the realtime light's direction everywhere
float3 GetSunDir(){
    if (HasRealtimeSun() && _LightDirToggle == 0)
        return normalize(_WorldSpaceLightPos0.xyz);
    float3 dir = _LightDirToggle == 1 || !(_BakedSunDir.w > 0) ? _LightDir : _BakedSunDir.xyz;
    return dir * rsqrt(max(dot(dir, dir), 0.001));
}

// Takes a baked sun's own brightness, since the water's probe can be in its shade, and lightmapped water's doesn't hold it
void SetSunShare(inout WaterLight light){
    bool bakedSun = !HasRealtimeSun() && _BakedSunDir.w > 0;
    float sunLuma = (bakedSun ? _BakedSunDir.w : dot(light.sun, float3(0.2126, 0.7152, 0.0722))) * light.sunLit;
    float skyLuma = dot(light.sky, float3(0.2126, 0.7152, 0.0722));
    light.sunShare = sunLuma / max(sunLuma + skyLuma, 1e-5);
}

// The light from probe or volume SH (L0 + L1): the baked sun along its direction, the rest as the sky
WaterLight GetWaterLight(float3 L0, float3 L1r, float3 L1g, float3 L1b){
    WaterLight light = (WaterLight)0;
    light.dir = GetSunDir();
    float3 up = max(L0 + float3(L1r.y, L1g.y, L1b.y), 0);
    bool bakedSun = _BakedSunDir.w > 0;
    float3 bakedDir = bakedSun ? _BakedSunDir.xyz : light.dir;
    // A baked light's L1 is half its color
    float3 baked = max(2 * float3(dot(L1r, bakedDir), dot(L1g, bakedDir), dot(L1b, bakedDir)), 0);
    if (HasRealtimeSun()){
        light.sun = _LightColor0.rgb;
        light.sky = bakedSun ? max(up - baked * saturate(bakedDir.y), 0) : up;
    }
    else {
        light.sun = baked;
        light.sky = max(up - baked * saturate(bakedDir.y), 0);
    }
    light.sunLit = saturate(light.dir.y) * GetSunTransmission(light.dir.y);
    SetSunShare(light);
    sincos(SUN_RADIUS, light.disc.x, light.disc.y);
    return light;
}

WaterLight GetWaterLight(){
    return GetWaterLight(float3(unity_SHAr.w, unity_SHAg.w, unity_SHAb.w), unity_SHAr.xyz, unity_SHAg.xyz, unity_SHAb.xyz);
}

// The light under the water, from the light probes on lightmapped water too. The caustics keep their share of the sun
WaterLight GetProbeLight(WaterLight light){
    [branch]
    if (_WaterSHAr.w > 0){
        WaterLight probes = GetWaterLight(float3(_WaterSHAr.w, _WaterSHAg.w, _WaterSHAb.w), _WaterSHAr.xyz, _WaterSHAg.xyz, _WaterSHAb.xyz);
        light.sun = probes.sun;
        light.sky = probes.sky;
    }
    return light;
}

// Under the water the light comes in over the viewer, so Light Volumes there take the probes' place, like on the surface
WaterLight GetViewerLight(WaterLight light, float surfaceHeight){
    light = GetProbeLight(light);
    #if defined(_LIGHTVOLUMES_ON)
        [branch]
        if (LightVolumesEnabled()){
            float3 L0, L1r, L1g, L1b;
            LightVolumeSH(float3(_WorldSpaceCameraPos.x, surfaceHeight, _WorldSpaceCameraPos.z), L0, L1r, L1g, L1b);
            WaterLight local = GetWaterLight(L0, L1r, L1g, L1b);
            light.sun = lerp(light.sun, local.sun, _LightVolumeStrength);
            light.sky = lerp(light.sky, local.sky, _LightVolumeStrength);
            SetSunShare(light);
        }
    #endif
    return light;
}

float3 BoxProjection(float3 dir, float3 pos, float4 cubePos, float3 boxMin, float3 boxMax){
    #if UNITY_SPECCUBE_BOX_PROJECTION
        [branch]
        if (cubePos.w > 0){
            float3 factors = ((dir > 0 ? boxMax : boxMin) - pos) / dir;
            float scalar = min(min(factors.x, factors.y), factors.z);
            dir = dir * scalar + (pos - cubePos.xyz);
        }
    #endif
    return dir;
}

float3 SampleReflectionProbes(float3 pos, float3 dir, float roughness){
    roughness = roughness * (1.7 - 0.7 * roughness);
    float3 dir0 = BoxProjection(dir, pos, unity_SpecCube0_ProbePosition, unity_SpecCube0_BoxMin.xyz, unity_SpecCube0_BoxMax.xyz);
    float3 col = DecodeHDR(UNITY_SAMPLE_TEXCUBE_LOD(unity_SpecCube0, dir0, roughness * UNITY_SPECCUBE_LOD_STEPS), unity_SpecCube0_HDR);
    #if defined(UNITY_SPECCUBE_BLENDING)
        float blend = unity_SpecCube0_BoxMin.w;
        [branch]
        if (blend < 0.99999){
            float3 dir1 = BoxProjection(dir, pos, unity_SpecCube1_ProbePosition, unity_SpecCube1_BoxMin.xyz, unity_SpecCube1_BoxMax.xyz);
            float3 col1 = DecodeHDR(UNITY_SAMPLE_TEXCUBE_SAMPLER_LOD(unity_SpecCube1, unity_SpecCube0, dir1, roughness * UNITY_SPECCUBE_LOD_STEPS), unity_SpecCube1_HDR);
            col = lerp(col1, col, blend);
        }
    #endif
    return col;
}

#if defined(_REFLECTIONS_MANUAL_ON)
samplerCUBE _ReflCube;
float4 _ReflCube_HDR;
float3 _ReflCubeRotation;

float3 SampleReflectionCubemap(float3 dir, float roughness){
    roughness = roughness * (1.7 - 0.7 * roughness);
    return DecodeHDR(texCUBElod(_ReflCube, float4(Rotate3D(dir, _ReflCubeRotation), roughness * UNITY_SPECCUBE_LOD_STEPS)), _ReflCube_HDR);
}
#endif

#if defined(_REFLECTIONS_MIRROR_ON)
MOCHIE_DECLARE_TEX2D(_ReflectionTex0);
MOCHIE_DECLARE_TEX2D_NOSAMPLER(_ReflectionTex1);
int _MirrorNormalOffsetSwizzle;

// A VRChat mirror's view of the water, shifted by the surface's slope like today
float3 SampleMirrorReflection(float4 reflUV, float3 normal, float roughness){
    float mip = perceptualRoughnessToMipmapLevel(roughness * (1.7 - 0.7 * roughness));
    reflUV.xy -= _MirrorNormalOffsetSwizzle == 0 ? normal.xy : _MirrorNormalOffsetSwizzle == 2 ? normal.yz : normal.xz;
    float2 uv = reflUV.xy / (reflUV.w + 1e-8);
    float3 col;
    [branch]
    if (unity_StereoEyeIndex == 0)
        col = MOCHIE_SAMPLE_TEX2D_LOD(_ReflectionTex0, uv, mip * 6).rgb;
    else
        col = MOCHIE_SAMPLE_TEX2D_SAMPLER_LOD(_ReflectionTex1, sampler_ReflectionTex0, uv, mip * 6).rgb;
    return col;
}
#endif

// WaterOptics.cginc
float3 LimitGlare(float3 glare, float3 light);

// GGX in Filament's form, with 1 - NdotH² from a cross product. Unity's GGXTerm adds 1e-7 under the peak, which caps it for
// roughness under about 0.018, thousands of times too low on smooth water
float GetGGX(float3 normal, float3 halfVector, float NdotH, float roughness){
    float3 NxH = cross(normal, halfVector);
    float a = NdotH * roughness;
    float k = roughness / (dot(NxH, NxH) + a * a);
    return k * k * UNITY_INV_PI;
}

// The sun's highlight: GGX on a disc at least as big as the real sun (Karis 2013), so smooth water reflects it as sharply as the sky
float3 GetSunHighlight(WaterLight light, float3 normal, float3 viewDir, float roughBRDF, float3 f0){
    float3 highlight = 0;
    [branch]
    if (_SpecularToggle == 1){
        float3 reflDir = reflect(-viewDir, normal);
        float sinRadius = light.disc.x;
        float cosRadius = light.disc.y;
        float LdotR = dot(light.dir, reflDir);
        float3 toRefl = Unity_SafeNormalize(reflDir - LdotR * light.dir);
        float3 specLightDir = LdotR < cosRadius ? light.dir * cosRadius + toRefl * sinRadius : reflDir;
        float3 halfVector = Unity_SafeNormalize(specLightDir + viewDir);
        float NdotL = saturate(dot(normal, specLightDir));
        float NdotV = abs(dot(normal, viewDir));
        float NdotH = saturate(dot(normal, halfVector));
        float LdotH = saturate(dot(specLightDir, halfVector));
        float a2 = roughBRDF * roughBRDF;
        float sunEnergy = a2 / (a2 + 0.25 * sinRadius * (3 * roughBRDF + sinRadius) / (LdotH + 0.001));
        float V = SmithJointGGXVisibilityTerm(NdotL, NdotV, roughBRDF);
        float D = GetGGX(normal, halfVector, NdotH, roughBRDF);
        float3 F = FresnelTerm(f0, LdotH);
        float3 sun = light.sun * F * (V * D * UNITY_PI * NdotL * sunEnergy);
        // The sun's mirror image is thousands of times brighter than the light on smooth water, so past the light it grows like glare
        highlight = LimitGlare(sun, light.sun) * saturate(light.dir.y * 50) * _SpecStrength * _SpecTint.rgb;
    }
    return highlight;
}

#endif // WATER_LIGHT_INCLUDED
