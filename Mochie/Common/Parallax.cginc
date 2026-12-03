#ifndef MOCHIE_PARALLAX_INCLUDED
#define MOCHIE_PARALLAX_INCLUDED

#include "Sampling.cginc"
#include "Utilities.cginc"

#ifndef PARALLAX_SAMPLE_HEIGHT
    #define PARALLAX_SAMPLE_HEIGHT(tex, samp, uv, lod) MOCHIE_SAMPLE_TEX2D_SAMPLER_LOD(tex, samp, uv, lod)
#endif

#ifndef PARALLAX_FILTER_HEIGHT
    #define PARALLAX_FILTER_HEIGHT(height)
#endif

#define PARALLAX_DEPTH_SCALE 0.7042
#define PARALLAX_MAX_SLOPE 8

float GetParallaxFalloff(int falloffToggle, float3 worldPos, float minRange, float maxRange){
    return falloffToggle == 1 ? SmoothFalloff(minRange, maxRange, distance(worldPos, GetCameraPos())) : 1;
}

float4 GetParallaxChannelMask(int channel){
    return float4(channel == 0, channel == 1, channel == 2, channel == 3);
}

float GetParallaxHeightLod(float2 dx, float2 dy, float2 texelCount){
    dx *= texelCount;
    dy *= texelCount;
    return 0.5 * log2(abs(dx.x * dy.y - dx.y * dy.x));
}

float SampleParallaxHeight(Texture2D heightMap, SamplerState samp, float4 channelMask, float2 uv, float lod, float heightOffset){
    float height = dot(PARALLAX_SAMPLE_HEIGHT(heightMap, samp, uv, lod), channelMask) + heightOffset;
    PARALLAX_FILTER_HEIGHT(height);
    return height;
}

float2 GetParallaxRay(float3 dpx, float3 dpy, float3 normal, float3 viewDir, float2 dx, float2 dy, out float2 rayPixels, out float rayLength){
    float D = dot(normal, cross(dpx, dpy));
    D = abs(D) < 1e-30 ? 1e-30 : D;
    float worldPerUV = sqrt(abs(D) / max(abs(dx.x * dy.y - dx.y * dy.x), 1e-30));
    float NdotV = max(dot(normal, viewDir), rsqrt(1 + PARALLAX_MAX_SLOPE * PARALLAX_MAX_SLOPE));
    rayPixels = float2(dot(cross(dpy, normal), viewDir), dot(cross(normal, dpx), viewDir)) * (-PARALLAX_DEPTH_SCALE * worldPerUV / (D * NdotV));
    rayLength = PARALLAX_DEPTH_SCALE * worldPerUV / NdotV;
    return dx * rayPixels.x + dy * rayPixels.y;
}

float2 GetParallaxRay(float3 dpx, float3 dpy, float3 normal, float3 viewDir, float2 dx, float2 dy, out float2 rayPixels){
    float rayLength;
    return GetParallaxRay(dpx, dpy, normal, viewDir, dx, dy, rayPixels, rayLength);
}

float2 GetParallaxDerivative(float2 moved, float2 original){
    return dot(moved, moved) < 4 * dot(original, original) ? moved : original;
}

float4 GetParallaxDerivative(float4 moved, float4 original){
    return float4(GetParallaxDerivative(moved.xy, original.xy), GetParallaxDerivative(moved.zw, original.zw));
}

float2 GetParallaxOcclusionOffset(Texture2D heightMap, SamplerState samp, int channel, float2 uv, float2 dx, float2 dy, float2 ray, float2 rayPixels, float2 texelCount, float strength, float heightOffset, float maxSteps, int refineSteps, out float surfaceHeight){
    float2 uvOffset = 0;
    surfaceHeight = 0;
    float4 channelMask = GetParallaxChannelMask(channel);

    [branch]
    if (strength > 0){
        ray *= strength;
        rayPixels *= strength;
        float steps = min(max(ceil(min(length(rayPixels), length(ray * texelCount))), 2), maxSteps);
        float stepSize = 1.0 / steps;
        float2 uvDelta = ray * stepSize;
        float lod = GetParallaxHeightLod(dx, dy, texelCount);

        float2 offsetA = 0, offsetB = 0;
        float rayHeightA = 1, rayHeightB = 1;
        float heightA = 1, heightB = 1;
        [loop]
        for (int j = 0; j < (int)steps; j++){
            offsetA = offsetB;
            rayHeightA = rayHeightB;
            heightA = heightB;
            offsetB += uvDelta;
            rayHeightB -= stepSize;
            heightB = SampleParallaxHeight(heightMap, samp, channelMask, uv + offsetB, lod, heightOffset);
            if (heightB >= rayHeightB)
                break;
        }

        float aboveA = max(rayHeightA - (rayHeightA == 1 ? heightB : heightA), 0);
        float aboveB = rayHeightB - heightB;

        float quarterPixelsSq = 16 * dot(rayPixels, rayPixels) * stepSize * stepSize;
        int refineRounds = aboveB <= 0 && quarterPixelsSq > 1 ? min(refineSteps, (int)ceil(0.5 * log2(quarterPixelsSq))) - 1 : 0;
        [loop]
        for (int k = 0; k < refineRounds; k++){
            float2 offsetM = (offsetA + offsetB) * 0.5;
            float rayHeightM = (rayHeightA + rayHeightB) * 0.5;
            float aboveM = rayHeightM - SampleParallaxHeight(heightMap, samp, channelMask, uv + offsetM, lod, heightOffset);
            if (aboveM > 0){
                offsetA = offsetM;
                rayHeightA = rayHeightM;
                aboveA = aboveM;
            }
            else {
                offsetB = offsetM;
                rayHeightB = rayHeightM;
                aboveB = aboveM;
            }
        }

        float t = aboveB <= 0 ? aboveA / max(aboveA - aboveB, 1e-6) : 1;
        uvOffset = lerp(offsetA, offsetB, t);
        surfaceHeight = lerp(rayHeightA, rayHeightB, t);
    }

    return uvOffset;
}

float2 GetParallaxOcclusionOffset(Texture2D heightMap, SamplerState samp, int channel, float2 uv, float2 dx, float2 dy, float2 ray, float2 rayPixels, float2 texelCount, float strength, float heightOffset, float maxSteps, int refineSteps){
    float surfaceHeight;
    return GetParallaxOcclusionOffset(heightMap, samp, channel, uv, dx, dy, ray, rayPixels, texelCount, strength, heightOffset, maxSteps, refineSteps, surfaceHeight);
}

//-----------------------------------------------------------------------------------
// WRITE DEPTH
//-----------------------------------------------------------------------------------

#define PARALLAX_DEPTH_ENABLED (defined(_PARALLAX_DEPTH_ON) && !defined(SHADER_API_MOBILE))

#if defined(UNITY_REVERSED_Z)
    #define SV_PARALLAX_DEPTH SV_DepthLessEqual
#else
    #define SV_PARALLAX_DEPTH SV_DepthGreaterEqual
#endif
#ifndef PARALLAX_DEPTH_POSITION
    #if PARALLAX_DEPTH_ENABLED
        #define PARALLAX_DEPTH_POSITION centroid
    #else
        #define PARALLAX_DEPTH_POSITION
    #endif
#endif

float3 GetParallaxViewDir(float3 worldPos){
    float3 eyePos = -mul(transpose((float3x3)UNITY_MATRIX_V), UNITY_MATRIX_V._m03_m13_m23);
    return UNITY_MATRIX_P._m33 == 1 ? normalize(UNITY_MATRIX_V[2].xyz) : normalize(eyePos - worldPos);
}

float GetParallaxDepth(float rasterDepth, float3 worldPos, float3 viewDir, float rayDistance){
    float4 surfacePos = mul(UNITY_MATRIX_VP, float4(worldPos, 1));
    float4 hitPos = mul(UNITY_MATRIX_VP, float4(worldPos - viewDir * rayDistance, 1));
    float offset = hitPos.z / hitPos.w - surfacePos.z / surfacePos.w;
    #if defined(UNITY_REVERSED_Z)
        offset = min(offset, 0);
    #else
        offset = max(offset * 0.5, 0);
    #endif
    return rasterDepth + offset;
}

#endif
