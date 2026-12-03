#ifndef PARTICLE_LIGHTING_INCLUDED
#define PARTICLE_LIGHTING_INCLUDED

#if SHADING_ENABLED
float3 GetUnitySH(float3 normal){
    float3 SH = 1;
    [branch]
    if (_SphericalHarmonics != 0){
        #if defined(BAKERY_SHNONLINEAR)
            SH = max(0, ShadeSHNL(normal));
        #else
            SH = max(0, ShadeSH9(float4(normal, 1)));
        #endif
    }
    return SH;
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
#endif

#if defined(_LIGHTING_ON)
float3 GetSH(v2f i, InputData id, float3 viewDir){
    [branch]
    if (_UdonLightVolumeEnabled == 1 && _LightVolumesToggle == 1){
        LightVolumeSHSpecular(i.worldPos, lightVolumeL0, lightVolumeL1r, lightVolumeL1g, lightVolumeL1b, lvSpec, id.albedo, 1-id.roughness, id.metallic, id.normal, viewDir, i.normal*faceSign*_LightVolumeBias, 1);
        [branch]
        if (_LightVolumeStrength < 1){
            float3 lvSH = LightVolumeEvaluate(id.normal, lightVolumeL0, lightVolumeL1r, lightVolumeL1g, lightVolumeL1b);
            float3 unitySH = GetUnitySH(id.normal);
            return lerp(unitySH, lvSH, _LightVolumeStrength);
        }
        else {
            return LightVolumeEvaluate(id.normal, lightVolumeL0, lightVolumeL1r, lightVolumeL1g, lightVolumeL1b);
        }
    }
    else {
        return GetUnitySH(id.normal);
    }
}

float3 GetRealtimeIndirectLighting(v2f i, InputData id, float3 viewDir){
    float3 indirectCol = 0;
    #if UNITY_LIGHT_PROBE_PROXY_VOLUME
        if (unity_ProbeVolumeParams.x == 1){
            indirectCol = max(0, SHEvalLinearL0L1_SampleProbeVolume(float4(id.normal, 1), i.worldPos));
        }
        else {
            indirectCol = GetSH(i, id, viewDir);
        }
    #else
        indirectCol = GetSH(i, id, viewDir);
    #endif
    return indirectCol;
}

float3 GetVertexLightColor(InputData id, v2f i){
    float3 vLightCol = 0;
    #if defined(UNITY_PASS_FORWARDBASE)
        [branch]
        if (i.vertexLights > 0.5){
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

void InitializeLightingData(v2f i, InputData id, inout LightingData ld, float atten){

    float3 viewDir = normalize(_WorldSpaceCameraPos.xyz - i.worldPos);
    float omr = unity_ColorSpaceDielectricSpec.a - id.metallic * unity_ColorSpaceDielectricSpec.a;
    float3 lightDir = Unity_SafeNormalize(UnityWorldSpaceLightDir(i.worldPos));
    float NdotL = saturate(dot(id.normal, lightDir));
    bool isRealtime = any(_WorldSpaceLightPos0.xyz);

    float3 directCol = (_LightColor0 * atten * NdotL) + GetVertexLightColor(id, i);
    #if defined(UNITY_PASS_FORWARDBASE)
        float3 indirectCol = GetRealtimeIndirectLighting(i, id, viewDir) * id.occlusion;
    #else
        float3 indirectCol = 0;
    #endif

    ld.lightCol = (indirectCol + directCol) * omr;
    ld.directCol = directCol;
    ld.indirectCol = indirectCol;
    ld.lightDir = lightDir;
    ld.viewDir = viewDir;
    ld.NdotL = NdotL;
    ld.atten = atten;
    ld.omr = omr;
    ld.isRealtime = isRealtime;
}
#endif

#if defined(_LIGHTING_SIMPLE_ON)
#if UNITY_LIGHT_PROBE_PROXY_VOLUME
float3 SampleProbeVolumeLOD(float3 normal, float3 worldPos){
    float texelSizeX = unity_ProbeVolumeParams.z;
    float3 position = (unity_ProbeVolumeParams.y == 1.0) ? mul(unity_ProbeVolumeWorldToObject, float4(worldPos, 1.0)).xyz : worldPos;
    float3 texCoord = (position - unity_ProbeVolumeMin.xyz) * unity_ProbeVolumeSizeInv.xyz;
    texCoord.x = clamp(texCoord.x * 0.25, 0.5 * texelSizeX, 0.25 - 0.5 * texelSizeX);
    float4 SHAr = UNITY_SAMPLE_TEX3D_SAMPLER_LOD(unity_ProbeVolumeSH, unity_ProbeVolumeSH, texCoord, 0);
    float4 SHAg = UNITY_SAMPLE_TEX3D_SAMPLER_LOD(unity_ProbeVolumeSH, unity_ProbeVolumeSH, texCoord + float3(0.25, 0, 0), 0);
    float4 SHAb = UNITY_SAMPLE_TEX3D_SAMPLER_LOD(unity_ProbeVolumeSH, unity_ProbeVolumeSH, texCoord + float3(0.5, 0, 0), 0);
    float4 n = float4(normal, 1);
    return float3(dot(SHAr, n), dot(SHAg, n), dot(SHAb, n));
}
#endif

float3 GetSimpleAmbientLight(float3 worldPos, float3 normal){
    float3 ambient = 0;
    #if UNITY_LIGHT_PROBE_PROXY_VOLUME
        [branch]
        if (unity_ProbeVolumeParams.x == 1){
            ambient = max(0, SampleProbeVolumeLOD(normal, worldPos));
        }
        else
    #endif
    {
        [branch]
        if (_UdonLightVolumeEnabled == 1 && _LightVolumesToggle == 1){
            float3 L0, L1r, L1g, L1b;
            LightVolumeSH(worldPos, L0, L1r, L1g, L1b, normal*_LightVolumeBias, normal, 1);
            ambient = LightVolumeEvaluate(normal, L0, L1r, L1g, L1b);
            [branch]
            if (_LightVolumeStrength < 1)
                ambient = lerp(GetUnitySH(normal), ambient, _LightVolumeStrength);
        }
        else {
            ambient = GetUnitySH(normal);
        }
    }
    return ambient;
}

#if defined(UNITY_PASS_FORWARDBASE)
void SetSimpleLight(inout v2f o, float3 worldPos, float3 normal){
    if (_Culling == 1 || (_Culling == 0 && dot(normal, _WorldSpaceCameraPos.xyz - worldPos) < 0))
        normal = -normal;
    float3 lightDir = Unity_SafeNormalize(UnityWorldSpaceLightDir(worldPos));
    o.mainLight = _LightColor0.rgb * saturate(dot(normal, lightDir));
    o.ambientLight = GetSimpleAmbientLight(worldPos, normal);
    #if defined(VERTEXLIGHT_ON)
        o.ambientLight += Shade4PointLightsNoPopIn(unity_4LightPosX0, unity_4LightPosY0,
            unity_4LightPosZ0, unity_LightColor[0].rgb,
            unity_LightColor[1].rgb, unity_LightColor[2].rgb,
            unity_LightColor[3].rgb, unity_4LightAtten0,
            worldPos, normal
        );
    #endif
}
#endif

float3 GetSimpleLight(v2f i, float atten){
    #if defined(UNITY_PASS_FORWARDBASE)
        return i.ambientLight + i.mainLight * atten;
    #else
        float3 normal = normalize(i.normal) * faceSign;
        float3 lightDir = Unity_SafeNormalize(UnityWorldSpaceLightDir(i.worldPos));
        return _LightColor0.rgb * atten * saturate(dot(normal, lightDir));
    #endif
}
#endif

#endif