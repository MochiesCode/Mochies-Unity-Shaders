#ifndef MOCHIE_WETNESS_INCLUDED
#define MOCHIE_WETNESS_INCLUDED

#define WETNESS_STEPS 4
#define WETNESS_MAP_PARTS 4
#define WETNESS_EDGE_WIDTH 0.08
#define WETNESS_UNDER_BIAS 0.02
#define WETNESS_UNDER_SOFTNESS 0.02
#define WETNESS_SHEEN_ROUGHNESS 0.05

#if !defined(WETNESS_MAP)

MOCHIE_DECLARE_TEX2D(_WetnessMap);
float4 _WetnessMap_TexelSize;
float4 _WetnessMapUV;
float _WetnessMapOrigin;
float _WetnessSheen;

float3 GetWetness(float3 worldPos, float3 normal){
    float2 uv = worldPos.xz * _WetnessMapUV.xy + _WetnessMapUV.zw;
    float4 part0 = 0, part1 = 0, part2 = 0, part3 = 0;
    float into = 0;
    if (all(saturate(uv) == uv)){
        float columns = (_WetnessMap_TexelSize.z - 1) / WETNESS_MAP_PARTS;
        float part = columns * _WetnessMap_TexelSize.x;
        uv.x = clamp(uv.x * columns, 0.5, columns - 0.5) * _WetnessMap_TexelSize.x;
        part0 = MOCHIE_SAMPLE_TEX2D_LOD(_WetnessMap, uv, 0);
        part1 = MOCHIE_SAMPLE_TEX2D_LOD(_WetnessMap, uv + float2(part, 0), 0);
        part2 = MOCHIE_SAMPLE_TEX2D_LOD(_WetnessMap, uv + float2(2 * part, 0), 0);
        part3 = MOCHIE_SAMPLE_TEX2D_LOD(_WetnessMap, uv + float2(3 * part, 0), 0);
        into = MOCHIE_SAMPLE_TEX2D_LOD(_WetnessMap, float2(1 - 0.5 * _WetnessMap_TexelSize.x, 0.5), 0).g;
    }
    float y = worldPos.y - _WetnessMapOrigin;
    float under = saturate((part0.x - WETNESS_UNDER_BIAS - y) / WETNESS_UNDER_SOFTNESS);

    float highs[WETNESS_STEPS + 1] = { part0.y, part0.w, part1.z, part2.y, part3.x };
    float times[WETNESS_STEPS + 1] = { part0.z, part1.x, part1.w, part2.z, part3.y };
    float ends[WETNESS_STEPS + 1] = { part0.x, part1.y, part2.x, part2.w, part3.z };
    float rise = max(WETNESS_EDGE_WIDTH * sqrt(saturate(1 - normalize(normal).y * normalize(normal).y)), 0.002);
    float wet = 0;
    [unroll]
    for (int k = WETNESS_STEPS; k >= 0; k--){
        float endAge = k == 0 ? 0 : (into + k - 1) / WETNESS_STEPS;
        float highAge = (into + k - times[k]) / WETNESS_STEPS;
        float age = lerp(endAge, highAge, saturate((y - ends[k]) / max(highs[k] - ends[k], 1e-5)));
        wet = max(wet, saturate(1 - age) * saturate((highs[k] - y) / rise));
    }
    wet *= _WetnessSheen;
    return float3(wet, wet * (1 - under), under);
}

// x darkening, y roughness, z occlusion, w normals
float4 GetWetnessParts(float darkening, int roughnessToggle, float roughness, int occlusionToggle, float occlusion, int normalsToggle, float normals){
    return float4(darkening, roughnessToggle == 1 ? roughness : 0, occlusionToggle == 1 ? occlusion : 0, normalsToggle == 1 ? normals : 0);
}

void ApplyWetness(float3 wetness, float4 parts, float metallic, inout float3 albedo, inout float roughness){
    float soak = wetness.x * (1 - metallic);
    albedo *= 1 - parts.x * soak;
    roughness *= 1 - 0.4 * soak * parts.y;
    roughness = lerp(roughness, WETNESS_SHEEN_ROUGHNESS, wetness.y * parts.y);
    roughness = lerp(roughness, 1, wetness.z);
}

#endif

#endif
