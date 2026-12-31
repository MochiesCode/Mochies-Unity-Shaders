#ifndef WATER_LIGHTMAP_INCLUDED
#define WATER_LIGHTMAP_INCLUDED

// Lightmaps on the water: the texel decoded as SH (L0 + L1) gives the water's light at each point, shadows included, through
// the same split into sun and sky as the probes'

int _SpecularOcclusionToggle;
float _SpecularOcclusionStrength;

// Without a lightmap, opaque water's Specular Occlusion takes the sun's realtime shadow. Unity only shadows
// opaque queues, and SHADOWS_SCREEN is a dynamic branch in the main pass, so it costs no variants
#if defined(WATER_SCREEN_SHADOWS) && defined(_OPAQUE_MODE_ON)
    #if defined(UNITY_NO_SCREENSPACE_SHADOWS)
        UNITY_DECLARE_SHADOWMAP(_ShadowMapTexture);
    #elif defined(UNITY_STEREO_INSTANCING_ENABLED) || defined(UNITY_STEREO_MULTIVIEW_ENABLED)
        Texture2DArray _ShadowMapTexture;
    #else
        Texture2D _ShadowMapTexture;
    #endif

    // The screen's shadows are read at the pixel's own texel, which needs no sampler
    float GetSunShadow(float3 worldPos, float2 depthUV){
        #if defined(UNITY_NO_SCREENSPACE_SHADOWS)
            float4 coord = mul(unity_WorldToShadow[0], float4(worldPos, 1));
            return lerp(_LightShadowData.r, 1, UNITY_SAMPLE_SHADOW(_ShadowMapTexture, coord.xyz));
        #elif defined(UNITY_STEREO_INSTANCING_ENABLED) || defined(UNITY_STEREO_MULTIVIEW_ENABLED)
            float3 size;
            _ShadowMapTexture.GetDimensions(size.x, size.y, size.z);
            return _ShadowMapTexture.Load(int4(min(depthUV * size.xy, size.xy - 1), unity_StereoEyeIndex, 0)).r;
        #else
            float2 size;
            _ShadowMapTexture.GetDimensions(size.x, size.y);
            return _ShadowMapTexture.Load(int3(min(depthUV * size, size - 1), 0)).r;
        #endif
    }
#endif

#if defined(LIGHTMAP_ON) && !defined(WATER_DEPTH_PASS)

#include "Packages/com.mochie.shaders/Common/Bicubic.cginc"
#include "Packages/com.mochie.shaders/Common/Color.cginc"

float _BicubicSampling, _LightmapDistortion, _IndirectStrength, _IndirectSaturation;

// Bakery's RNM never reads unity_Lightmap, so it can't borrow that one's sampler
#if defined(BAKERY_RNM)
    SamplerState custom_bilinear_clamp_sampler;
    #define WATER_LIGHTMAP_SAMPLER custom_bilinear_clamp_sampler
#else
    #define WATER_LIGHTMAP_SAMPLER samplerunity_Lightmap
#endif

Texture2D _WaterMapShoreFix;
float4 _WaterMapShoreFixUV;

// The water map's shore fix: where waves lift the water over land, the lightmap under its rest surface is black inside the
// ground, so the read moves off land by the baked offset in meters. How the lightmap's uv follows the rest position across the
// screen turns it into lightmap uv. The derivatives come first, outside the branch
float2 GetShoreFixLightmapUV(float2 lightmapUV, float2 rest){
    float2 lx = ddx(lightmapUV), ly = ddy(lightmapUV);
    float2 rx = ddx(rest), ry = ddy(rest);
    float2 uv = rest * _WaterMapShoreFixUV.xy + _WaterMapShoreFixUV.zw;
    #if !defined(WATER_TEXTURE_KEYWORDS) || defined(_SHORE_FIX_ON)
        [branch]
        if (_WaterMapShoreFixUV.x > 0 && all(saturate(uv) == uv)){
            float2 offset = _WaterMapShoreFix.SampleLevel(water_trilinear_clamp_sampler, uv, 0).xy;
            float det = rx.x * ry.y - ry.x * rx.y;
            // Seen edge on, the rest position's steps across the screen nearly line up and the lightmap's change per meter is lost
            if (abs(det) > 0.001 * length(rx) * length(ry)){
                float2 steps = float2(ry.y * offset.x - ry.x * offset.y, rx.x * offset.y - rx.y * offset.x) / det;
                lightmapUV += lx * steps.x + ly * steps.y;
            }
        }
    #endif
    return lightmapUV;
}

float4 SampleWaterLightmap(Texture2D tex, float2 uv){
    float4 col = tex.Sample(WATER_LIGHTMAP_SAMPLER, uv);
    #if defined(SHADER_API_D3D11) && !defined(WATER_MOBILE)
        [branch]
        if (_BicubicSampling == 1)
            col = SampleLightmapTexBicubic(TEXTURE2D_PARAM(tex, WATER_LIGHTMAP_SAMPLER), uv);
    #endif
    return col;
}

#if defined(UNITY_COMPILER_HLSLCC) && !defined(SHADER_API_GLCORE)
float4 SampleWaterLightmap(Texture2D<min16float4> tex, float2 uv){
    return tex.Sample(WATER_LIGHTMAP_SAMPLER, uv);
}
#endif

#if defined(BAKERY_SH) || defined(BAKERY_RNM)
    Texture2D _RNM0, _RNM1, _RNM2;
#endif

// Bakery's SH, RNM and MonoSH and Unity's directional lightmaps carry a direction, plain ones only L0. RNM's three directions
// are in the mesh's tangent space, which on flat water runs along the mesh's UVs around up
void GetLightmapSH(float2 uv, float3 up, out float3 L0, out float3 L1r, out float3 L1g, out float3 L1b){
    L1r = 0;
    L1g = 0;
    L1b = 0;
    #if defined(BAKERY_RNM)
        // Each map holds the light along one of three directions 54.7 degrees from the normal. Their sum along those
        // directions gives L1, half of it, and L0 keeps the flat light at the normal exact
        float3 rnm0 = GetSaturation(DecodeLightmap(SampleWaterLightmap(_RNM0, uv)), _IndirectSaturation);
        float3 rnm1 = GetSaturation(DecodeLightmap(SampleWaterLightmap(_RNM1, uv)), _IndirectSaturation);
        float3 rnm2 = GetSaturation(DecodeLightmap(SampleWaterLightmap(_RNM2, uv)), _IndirectSaturation);
        float2x2 along = GetMeshUVDirections();
        float3 t = normalize(mul((float3x3)unity_ObjectToWorld, float3(along[0].x, 0, along[0].y)));
        float3 b = normalize(mul((float3x3)unity_ObjectToWorld, float3(along[1].x, 0, along[1].y)));
        float3 basis0 = t * 0.816496581 + up * 0.577350269;
        float3 basis1 = t * -0.408248290 + b * 0.707106781 + up * 0.577350269;
        float3 basis2 = t * -0.408248290 - b * 0.707106781 + up * 0.577350269;
        L1r = 0.5 * (basis0 * rnm0.r + basis1 * rnm1.r + basis2 * rnm2.r);
        L1g = 0.5 * (basis0 * rnm0.g + basis1 * rnm1.g + basis2 * rnm2.g);
        L1b = 0.5 * (basis0 * rnm0.b + basis1 * rnm1.b + basis2 * rnm2.b);
        L0 = (rnm0 + rnm1 + rnm2) * 0.577350269 - float3(dot(L1r, up), dot(L1g, up), dot(L1b, up));
        return;
    #endif
    float3 color = GetSaturation(DecodeLightmap(SampleWaterLightmap(unity_Lightmap, uv)), _IndirectSaturation);
    L0 = color;
    #if defined(BAKERY_SH)
        float3 nL1x = SampleWaterLightmap(_RNM0, uv).rgb * 2 - 1;
        float3 nL1y = SampleWaterLightmap(_RNM1, uv).rgb * 2 - 1;
        float3 nL1z = SampleWaterLightmap(_RNM2, uv).rgb * 2 - 1;
        L1r = float3(nL1x.r, nL1y.r, nL1z.r) * (color.r * 2);
        L1g = float3(nL1x.g, nL1y.g, nL1z.g) * (color.g * 2);
        L1b = float3(nL1x.b, nL1y.b, nL1z.b) * (color.b * 2);
    #elif defined(BAKERY_MONOSH)
        float3 dir = SampleWaterLightmap(unity_LightmapInd, uv).xyz * 2 - 1;
        L1r = dir * (color.r * 2);
        L1g = dir * (color.g * 2);
        L1b = dir * (color.b * 2);
    #elif defined(DIRLIGHTMAP_COMBINED)
        // Unity's half Lambert: color * (dot(n, dir) + 0.5) / w
        float4 dirTex = SampleWaterLightmap(unity_LightmapInd, uv);
        float3 dir = dirTex.xyz - 0.5;
        float rcpW = 1 / max(dirTex.w, 1e-4);
        L0 = color * (0.5 * rcpW);
        L1r = dir * (color.r * rcpW);
        L1g = dir * (color.g * rcpW);
        L1b = dir * (color.b * rcpW);
    #endif
}

// The lightmap's light through the probes' split. Bakery's SH, MonoSH and RNM keep a baked light's L1 at half its color like the
// probes, and its share facing up is a quarter of it plus half its cosine (RNM: its cosine), so the sky keeps the rest. Unity can't
// shadow a realtime sun on the water, so it takes the lightmap's shadows: the share of the baked sun's brightness the texel got
WaterLight GetLightmapLight(float3 L0, float3 L1r, float3 L1g, float3 L1b){
    WaterLight light = GetWaterLight(L0, L1r, L1g, L1b);
    #if defined(BAKERY_SH) || defined(BAKERY_MONOSH) || defined(BAKERY_RNM)
        [branch]
        if (_BakedSunDir.w > 0){
            float3 dir = _BakedSunDir.xyz;
            float3 baked = max(2 * float3(dot(L1r, dir), dot(L1g, dir), dot(L1b, dir)), 0);
            #if defined(BAKERY_RNM)
                float3 bakedUp = baked * saturate(dir.y);
            #else
                float3 bakedUp = baked * (0.25 + 0.5 * saturate(dir.y));
            #endif
            light.sky = max(L0 + float3(L1r.y, L1g.y, L1b.y) - bakedUp, 0);
            if (HasRealtimeSun())
                light.sun *= saturate(dot(baked, float3(0.2126, 0.7152, 0.0722)) / _BakedSunDir.w);
            SetSunShare(light);
        }
    #endif
    return light;
}

// Specular Occlusion: the reflections dim where the lightmap at the normal is darkest, and the sun's
// highlight fades in the lightmap's shade, read around the texel without the distortion against the Sunlight Threshold
float _GodRaysLightmapThresholdMin, _GodRaysLightmapThresholdMax;

float3 GetFlatLightmap(float2 uv){
    #if defined(BAKERY_RNM)
        return (DecodeLightmap(_RNM0.SampleLevel(WATER_LIGHTMAP_SAMPLER, uv, 0)) + DecodeLightmap(_RNM1.SampleLevel(WATER_LIGHTMAP_SAMPLER, uv, 0))
            + DecodeLightmap(_RNM2.SampleLevel(WATER_LIGHTMAP_SAMPLER, uv, 0))) * 0.57735;
    #else
        return DecodeLightmap(unity_Lightmap.Sample(WATER_LIGHTMAP_SAMPLER, uv));
    #endif
}

float3 GetOcclusionLight(float2 uv){
    float2 size;
    #if defined(BAKERY_RNM)
        _RNM0.GetDimensions(size.x, size.y);
    #else
        unity_Lightmap.GetDimensions(size.x, size.y);
    #endif
    float4 offsets = float4(3, 1, -1, 3) / size.xyxy;
    float4 uv0 = uv.xyxy + offsets;
    float4 uv1 = uv.xyxy - offsets;
    return (GetFlatLightmap(uv0.xy) + GetFlatLightmap(uv0.zw) + GetFlatLightmap(uv1.xy) + GetFlatLightmap(uv1.zw)) * 0.25;
}

float GetLightmapSunlight(float3 lightmap){
    float minBrightness = _GodRaysLightmapThresholdMin;
    float maxBrightness = max(_GodRaysLightmapThresholdMax, minBrightness + 0.0001);
    return smoothstep(minBrightness, maxBrightness, dot(lightmap, float3(0.2125, 0.7154, 0.0721)));
}

void GetSpecularOcclusion(float3 lightmap, float2 uv, out float reflections, out float highlight){
    reflections = lerp(1, saturate(GetHDR(Desaturate(lightmap)).r * 20), _SpecularOcclusionStrength);
    highlight = lerp(1, smoothstep(0.5, 1, GetLightmapSunlight(GetOcclusionLight(uv))), _SpecularOcclusionStrength);
}

#if defined(BAKERY_LMSPEC)
float _BakeryLMSpecStrength;
float _BakeryLMSpecRoughness;

// Lightmap Specular: the highlight of the lightmap's light from its dominant direction. Plain lightmaps have none
float3 GetLightmapHighlight(float3 L0, float3 L1r, float3 L1g, float3 L1b, float3 normal, float3 viewDir, float roughBRDF, float3 f0){
    float lmRough = saturate(sqrt(roughBRDF) + _BakeryLMSpecRoughness);
    roughBRDF = max(lmRough * lmRough, 0.003);
    float3 dir = L1r * 0.2126 + L1g * 0.7152 + L1b * 0.0722;
    float len2 = dot(dir, dir);
    WaterLight light = (WaterLight)0;
    light.dir = len2 > 1e-10 ? dir * rsqrt(max(len2, 1e-10)) : float3(0, 1, 0);
    light.sun = len2 > 1e-10 ? max(L0 + float3(dot(L1r, light.dir), dot(L1g, light.dir), dot(L1b, light.dir)), 0) : 0;
    light.disc = float2(0, 1);
    return GetSunHighlight(light, normal, viewDir, roughBRDF, f0);
}
#endif

#endif

#endif // WATER_LIGHTMAP_INCLUDED
