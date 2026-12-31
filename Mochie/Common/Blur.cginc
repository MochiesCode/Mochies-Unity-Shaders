#ifndef MOCHIE_BLUR_INCLUDED
#define MOCHIE_BLUR_INCLUDED

#include "Sampling.cginc"

#define BLUR_MAX_SAMPLES 64

#define BLUR_GOLDEN_COS -0.7373688781
#define BLUR_GOLDEN_SIN 0.6754902943

struct BlurDisk {
    float2 dir;
    float count;
    float invCount;
    uint loops;
};

BlurDisk InitBlurDisk(float samples){
    BlurDisk d;
    d.dir = float2(1, 0);
    d.count = max(0, samples - 1);
    d.invCount = 1.0 / max(d.count, 1e-4);
    d.loops = (uint)ceil(d.count) + 1;
    return d;
}

float2 NextBlurOffset(inout BlurDisk d, uint i, out float weight){
    float2 offset = d.dir * sqrt(i * d.invCount);
    d.dir = float2(d.dir.x * BLUR_GOLDEN_COS - d.dir.y * BLUR_GOLDEN_SIN, d.dir.x * BLUR_GOLDEN_SIN + d.dir.y * BLUR_GOLDEN_COS);
    weight = saturate(d.count + 1 - i);
    return offset;
}

float GetBlurDiskWeight(BlurDisk d){
    return d.count + 1;
}

//-----------------------------------------------------------------------------------
// Blur sizes
//-----------------------------------------------------------------------------------

float2 GetBlurProjectionScale(){
    float2 scale = 0.5 * abs(float2(UNITY_MATRIX_P._m00, UNITY_MATRIX_P._m11));
    #if UNITY_SINGLE_PASS_STEREO
        scale.x *= 0.5;
    #endif
    return scale;
}

float2 GetBlurRadiusScreen(float radius){
    float2 scale = GetBlurProjectionScale();
    return radius * (unity_OrthoParams.w == 1 ? scale / scale.y : scale / 0.8660254);
}

#define BLUR_SURFACE_BEHIND 5

float GetBlurSurfaceScatter(float surfaceDepth, float backgroundDepth){
    return unity_OrthoParams.w == 1 ? 1 : saturate(1 - surfaceDepth / max(backgroundDepth, 1e-4));
}

float2 GetBlurRadiusSurface(float radius, float surfaceDepth){
    return GetBlurRadiusScreen(radius) * GetBlurSurfaceScatter(surfaceDepth, surfaceDepth + BLUR_SURFACE_BEHIND);
}

float GetBlurSampleCount(float2 radius, float maxSamples){
    float radiusPx = radius.y * _ScreenParams.y;
    float extra = radius.x > 0 ? 0.5 * radiusPx * radiusPx : radiusPx;
    return clamp(1 + extra, 1, min(maxSamples, BLUR_MAX_SAMPLES));
}

//-----------------------------------------------------------------------------------
// Depth aware blurs
//
// Depth aware gather from Dennis Gustafsson's "Bokeh depth of field in a single pass"
//-----------------------------------------------------------------------------------

struct BlurDepth {
    float4 depthST;
    float2 zbParams;
    float2 zbSlope;
    float2 inFrontST;
    bool surface;
    float surfaceDepth;
    float3 centerRay;
    float3 focusOffset;
    float range, fade;
    float maxDistance;
    float invCenterBlur;
};

float2 GetBlurDepthInFrontST(float centerDepth, float tolerance){
    tolerance = max(tolerance, 1e-4);
    float invStart = 1.0 / max(centerDepth - tolerance, 1e-3);
    float invEnd = 1.0 / max(centerDepth - 2 * tolerance, 0.5 / invStart);
    float scale = 1.0 / (invEnd - invStart);
    return float2(1, -invStart) * scale;
}

BlurDepth InitBlurDepthSurface(float surfaceDepth, float centerDepth, float tolerance, float2 zbParams, float2 zbSlope){
    BlurDepth b;
    b.depthST = float4(1, 1, 0, 0);
    b.zbParams = zbParams;
    b.zbSlope = zbSlope;
    b.inFrontST = GetBlurDepthInFrontST(centerDepth, tolerance);
    b.surface = true;
    b.surfaceDepth = surfaceDepth;
    b.centerRay = 0;
    b.focusOffset = 0;
    b.range = 1;
    b.fade = 1;
    b.maxDistance = 1e30;
    b.invCenterBlur = 1.0 / max(GetBlurSurfaceScatter(surfaceDepth, centerDepth), 1e-4);
    return b;
}

BlurDepth InitBlurDepthSurface(float surfaceDepth, float centerDepth, float tolerance){
    return InitBlurDepthSurface(surfaceDepth, centerDepth, tolerance, _ZBufferParams.zw, 0);
}

BlurDepth InitBlurDepthFocus(float3 centerPos, float centerDepth, float3 cameraPos, float3 focusPos, float range, float fade, float tolerance, float maxDistance){
    BlurDepth b;
    b.depthST = float4(1, 1, 0, 0);
    b.zbParams = _ZBufferParams.zw;
    b.zbSlope = 0;
    b.inFrontST = GetBlurDepthInFrontST(centerDepth, tolerance);
    b.surface = false;
    b.surfaceDepth = 0;
    b.centerRay = (centerPos - cameraPos) / max(centerDepth, 1e-4);
    b.focusOffset = focusPos - cameraPos;
    b.range = range;
    fade = fade == 0 ? 0.001 : fade;
    b.fade = fade;
    b.maxDistance = maxDistance;
    b.invCenterBlur = 1.0 / max(1 - smoothstep(range, range - fade, min(distance(centerPos, focusPos), maxDistance)), 1e-4);
    return b;
}

BlurDepth InitBlurDepthFocus(float3 centerPos, float centerDepth, float3 cameraPos, float3 focusPos, float range, float fade, float tolerance){
    return InitBlurDepthFocus(centerPos, centerDepth, cameraPos, focusPos, range, fade, tolerance, 1e30);
}

float GetBlurDepthWeight(BlurDepth b, float rawDepth, float2 uvOffset, float distPx, float radiusPx){
    float invDepth = max(rawDepth * b.zbParams.x + b.zbParams.y + dot(b.zbSlope, uvOffset), _ProjectionParams.w);
    float inFront = saturate(invDepth * b.inFrontST.x + b.inFrontST.y);
    float sampleBlur;
    if (b.surface){
        sampleBlur = saturate(1 - b.surfaceDepth * invDepth);
    }
    else {
        float sampleDepth = 1.0 / invDepth;
        sampleBlur = 1 - smoothstep(b.range, b.range - b.fade, min(length(b.centerRay * sampleDepth - b.focusOffset), b.maxDistance));
    }
    float sampleRadiusPx = sampleBlur * b.invCenterBlur * radiusPx;
    return lerp(1, saturate(sampleRadiusPx - distPx + 1), inFront);
}

float GetBlurDepthWeight(BlurDepth b, MOCHIE_TEX2D_SCREENSPACE depthTex, SamplerState depthSS, float2 uv, float2 uvOffset, float distPx, float radiusPx){
    float rawDepth = MOCHIE_SAMPLE_TEX2D_SCREENSPACE_SAMPLER(depthTex, depthSS, uv * b.depthST.xy + b.depthST.zw).r;
    return GetBlurDepthWeight(b, rawDepth, uvOffset, distPx, radiusPx);
}

//-----------------------------------------------------------------------------------
// Blurs
//-----------------------------------------------------------------------------------

float4 BlurScreenspaceCore(MOCHIE_TEX2D_SCREENSPACE tex, SamplerState ss, float2 uv, float2 radius, float maxSamples,
    bool depthAware, MOCHIE_TEX2D_SCREENSPACE depthTex, SamplerState depthSS, BlurDepth b){
    BlurDisk d = InitBlurDisk(GetBlurSampleCount(radius, maxSamples));
    float radiusPx = radius.y * _ScreenParams.y;
    float weight;
    NextBlurOffset(d, 0, weight);
    float4 col = MOCHIE_SAMPLE_TEX2D_SCREENSPACE_SAMPLER(tex, ss, uv);
    float total = 1;
    [loop]
    for (uint i = 1; i < d.loops; i++){
        float2 offset = NextBlurOffset(d, i, weight) * radius;
        float2 sampleUV = uv + offset;
        if (depthAware)
            weight *= GetBlurDepthWeight(b, depthTex, depthSS, sampleUV, offset, sqrt(i * d.invCount) * radiusPx, radiusPx);
        col += MOCHIE_SAMPLE_TEX2D_SCREENSPACE_SAMPLER(tex, ss, sampleUV) * weight;
        total += weight;
    }
    return col / (depthAware ? total : GetBlurDiskWeight(d));
}

float3 BlurScreenspaceChromaticCore(MOCHIE_TEX2D_SCREENSPACE tex, SamplerState ss, float2 uv, float2 radius, float maxSamples,
    bool depthAware, MOCHIE_TEX2D_SCREENSPACE depthTex, SamplerState depthSS, BlurDepth b){
    BlurDisk d = InitBlurDisk(GetBlurSampleCount(radius, maxSamples));
    float radiusPx = radius.y * _ScreenParams.y;
    float weight;
    NextBlurOffset(d, 0, weight);
    float3 col = MOCHIE_SAMPLE_TEX2D_SCREENSPACE_SAMPLER(tex, ss, uv).rgb;
    float3 total = 1;
    [loop]
    for (uint i = 1; i < d.loops; i++){
        float2 offset = NextBlurOffset(d, i, weight) * radius;
        float2 sampleUV = uv + offset;
        float radiusSq = i * d.invCount;
        if (depthAware)
            weight *= GetBlurDepthWeight(b, depthTex, depthSS, sampleUV, offset, sqrt(radiusSq) * radiusPx, radiusPx);
        float3 channel = float3(radiusSq <= 0.3333333, 0, radiusSq > 0.6666667);
        channel.g = 1 - channel.r - channel.b;
        channel *= weight;
        col += MOCHIE_SAMPLE_TEX2D_SCREENSPACE_SAMPLER(tex, ss, sampleUV).rgb * channel;
        total += channel;
    }
    return col / total;
}

float4 BlurScreenspace(MOCHIE_TEX2D_SCREENSPACE tex, SamplerState ss, float2 uv, float2 radius, float maxSamples){
    return BlurScreenspaceCore(tex, ss, uv, radius, maxSamples, false, tex, ss, InitBlurDepthSurface(1, 2, 1));
}

float3 BlurScreenspaceChromatic(MOCHIE_TEX2D_SCREENSPACE tex, SamplerState ss, float2 uv, float2 radius, float maxSamples){
    return BlurScreenspaceChromaticCore(tex, ss, uv, radius, maxSamples, false, tex, ss, InitBlurDepthSurface(1, 2, 1));
}

BlurDisk InitBlurTexDisk(float2 radius, float maxSamples, inout float2 dx, inout float2 dy){
    float radiusPx = max(radius.x, radius.y) / max(max(length(dx), length(dy)), 1e-8);
    BlurDisk d = InitBlurDisk(clamp(1 + 0.5 * radiusPx * radiusPx, 1, min(maxSamples, BLUR_MAX_SAMPLES)));
    float gapPx = radiusPx * 1.7724539 * rsqrt(GetBlurDiskWeight(d));
    float gradScale = max(1, gapPx * 0.5);
    float g = max(length(dx), length(dy)) * gradScale;
    dx = gradScale > 1 ? float2(g, 0) : dx;
    dy = gradScale > 1 ? float2(0, g) : dy;
    return d;
}

float4 BlurTexGrad(sampler2D tex, float2 uv, float2 radius, float maxSamples, float2 dx, float2 dy){
    BlurDisk d = InitBlurTexDisk(radius, maxSamples, dx, dy);
    float4 col = 0;
    [loop]
    for (uint i = 0; i < d.loops; i++){
        float weight;
        float2 offset = NextBlurOffset(d, i, weight);
        col += tex2Dgrad(tex, uv + offset * radius, dx, dy) * weight;
    }
    return col / GetBlurDiskWeight(d);
}

//-----------------------------------------------------------------------------------
// Quad shared blurs
//-----------------------------------------------------------------------------------

#if defined(SHADER_API_D3D11) && SHADER_TARGET >= 45
    #define BLUR_QUAD_SHARED 1
#endif

struct BlurQuadSpiral {
    uint2 corner;
    bool vertical;
    uint first;
    uint stride;
    float2 dir;
    float2 turn;
};

BlurQuadSpiral InitBlurQuadSpiral(float2 pixelPos, bool vertical){
    BlurQuadSpiral s;
    s.corner = uint2(pixelPos) & 1;
    s.vertical = vertical;
    s.first = vertical ? s.corner.y : s.corner.x + 2 * s.corner.y;
    s.stride = vertical ? 2 : 4;
    float2 turn1 = float2(BLUR_GOLDEN_COS, BLUR_GOLDEN_SIN);
    float2 turn2 = float2(turn1.x * turn1.x - turn1.y * turn1.y, 2 * turn1.x * turn1.y);
    float2 turn3 = float2(turn2.x * turn1.x - turn2.y * turn1.y, turn2.x * turn1.y + turn2.y * turn1.x);
    float2 turn4 = float2(turn2.x * turn2.x - turn2.y * turn2.y, 2 * turn2.x * turn2.y);
    s.dir = s.first == 0 ? turn1 : s.first == 1 ? turn2 : s.first == 2 ? turn3 : turn4;
    s.turn = vertical ? turn2 : turn4;
    return s;
}

float2 NextBlurQuadOffset(inout BlurQuadSpiral s, BlurDisk d, uint i, out float weight){
    float2 offset = s.dir * sqrt(i * d.invCount);
    s.dir = float2(s.dir.x * s.turn.x - s.dir.y * s.turn.y, s.dir.x * s.turn.y + s.dir.y * s.turn.x);
    weight = saturate(d.count + 1 - i);
    return offset;
}

#if BLUR_QUAD_SHARED
    float4 GetBlurQuadSum(float4 v, BlurQuadSpiral s){
        float4 pairSum = 2 * v + ddx_fine(v) * (s.corner.x == 0 ? 1 : -1);
        v = s.vertical ? v : pairSum;
        return 2 * v + ddy_fine(v) * (s.corner.y == 0 ? 1 : -1);
    }
    float2 GetBlurQuadSum(float2 v, BlurQuadSpiral s){ return GetBlurQuadSum(float4(v, 0, 0), s).xy; }
    float GetBlurQuadSum(float v, BlurQuadSpiral s){ return GetBlurQuadSum(float4(v, 0, 0, 0), s).x; }
#endif

bool BlurQuadAny(bool want){
    #if BLUR_QUAD_SHARED
        float any = want ? 1 : 0;
        any = max(any, abs(ddx_fine(any)));
        any = max(any, abs(ddy_fine(any)));
        return any > 0.5;
    #else
        return want;
    #endif
}

bool BlurQuadSplitsDepth(BlurDepth b){
    #if BLUR_QUAD_SHARED
        float invStart = -b.inFrontST.y / b.inFrontST.x;
        float apart = max(abs(ddx_fine(invStart)), abs(ddy_fine(invStart))) * b.inFrontST.x;
        return BlurQuadAny(apart > 0.5);
    #else
        return false;
    #endif
}

float3 BlurScreenspaceQuadCore(MOCHIE_TEX2D_SCREENSPACE tex, SamplerState ss, float2 uv, float2 radius, float maxSamples, float2 pixelPos,
    bool vertical, bool depthAware, MOCHIE_TEX2D_SCREENSPACE depthTex, SamplerState depthSS, BlurDepth b){
    #if BLUR_QUAD_SHARED
        float3 col = 0;
        [branch]
        if (depthAware && BlurQuadSplitsDepth(b)){
            col = BlurScreenspaceCore(tex, ss, uv, radius, maxSamples, depthAware, depthTex, depthSS, b).rgb;
        }
        else {
            BlurDisk d = InitBlurDisk(GetBlurSampleCount(radius, maxSamples));
            BlurQuadSpiral s = InitBlurQuadSpiral(pixelPos, vertical);
            float radiusPx = radius.y * _ScreenParams.y;
            float4 ring = 0;
            float plain = 0;
            [loop]
            for (uint i = 1 + s.first; i < d.loops; i += s.stride){
                float weight;
                float2 offset = NextBlurQuadOffset(s, d, i, weight) * radius;
                float2 sampleUV = uv + offset;
                plain += weight;
                if (depthAware)
                    weight *= GetBlurDepthWeight(b, depthTex, depthSS, sampleUV, offset, sqrt(i * d.invCount) * radiusPx, radiusPx);
                ring += float4(MOCHIE_SAMPLE_TEX2D_SCREENSPACE_SAMPLER(tex, ss, sampleUV).rgb, 1) * weight;
            }
            ring = GetBlurQuadSum(ring, s);
            float ringCount = d.count * (depthAware ? ring.a / max(GetBlurQuadSum(plain, s), 1e-4) : 1);
            float3 center = MOCHIE_SAMPLE_TEX2D_SCREENSPACE_SAMPLER(tex, ss, uv).rgb;
            float3 ringAverage = ring.a > 0 ? ring.rgb / ring.a : center;
            col = lerp(center, ringAverage, ringCount / (1 + ringCount));
        }
        return col;
    #else
        return BlurScreenspaceCore(tex, ss, uv, radius, maxSamples, depthAware, depthTex, depthSS, b).rgb;
    #endif
}

float3 BlurScreenspaceChromaticQuadCore(MOCHIE_TEX2D_SCREENSPACE tex, SamplerState ss, float2 uv, float2 radius, float maxSamples, float2 pixelPos,
    bool vertical, bool depthAware, MOCHIE_TEX2D_SCREENSPACE depthTex, SamplerState depthSS, BlurDepth b){
    #if BLUR_QUAD_SHARED
        float3 col = 0;
        [branch]
        if (depthAware && BlurQuadSplitsDepth(b)){
            col = BlurScreenspaceChromaticCore(tex, ss, uv, radius, maxSamples, depthAware, depthTex, depthSS, b);
        }
        else {
            BlurDisk d = InitBlurDisk(GetBlurSampleCount(radius, maxSamples));
            BlurQuadSpiral s = InitBlurQuadSpiral(pixelPos, vertical);
            float radiusPx = radius.y * _ScreenParams.y;
            float4 ring = 0;
            float3 total = 0;
            [loop]
            for (uint i = 1 + s.first; i < d.loops; i += s.stride){
                float weight;
                float2 offset = NextBlurQuadOffset(s, d, i, weight) * radius;
                float2 sampleUV = uv + offset;
                float radiusSq = i * d.invCount;
                ring.a += weight;
                if (depthAware)
                    weight *= GetBlurDepthWeight(b, depthTex, depthSS, sampleUV, offset, sqrt(radiusSq) * radiusPx, radiusPx);
                float3 channel = float3(radiusSq <= 0.3333333, 0, radiusSq > 0.6666667);
                channel.g = 1 - channel.r - channel.b;
                channel *= weight;
                ring.rgb += MOCHIE_SAMPLE_TEX2D_SCREENSPACE_SAMPLER(tex, ss, sampleUV).rgb * channel;
                total += channel;
            }
            ring = GetBlurQuadSum(ring, s);
            total = GetBlurQuadSum(float4(total, 0), s).rgb;
            float3 ringCount = total * (d.count / max(ring.a, 1e-4));
            float3 center = MOCHIE_SAMPLE_TEX2D_SCREENSPACE_SAMPLER(tex, ss, uv).rgb;
            float3 ringAverage = total > 0 ? ring.rgb / max(total, 1e-8) : center;
            col = lerp(center, ringAverage, ringCount / (1 + ringCount));
        }
        return col;
    #else
        return BlurScreenspaceChromaticCore(tex, ss, uv, radius, maxSamples, depthAware, depthTex, depthSS, b);
    #endif
}

float4 BlurTexGradQuad(sampler2D tex, float2 uv, float2 radius, float maxSamples, float2 dx, float2 dy, float2 pixelPos){
    #if BLUR_QUAD_SHARED
        BlurDisk d = InitBlurTexDisk(radius, maxSamples, dx, dy);
        BlurQuadSpiral s = InitBlurQuadSpiral(pixelPos, false);
        float4 ring = 0;
        float ringWeight = 0;
        [loop]
        for (uint i = 1 + s.first; i < d.loops; i += s.stride){
            float weight;
            float2 offset = NextBlurQuadOffset(s, d, i, weight);
            ring += tex2Dgrad(tex, uv + offset * radius, dx, dy) * weight;
            ringWeight += weight;
        }
        ring = GetBlurQuadSum(ring, s);
        ringWeight = GetBlurQuadSum(ringWeight, s);
        float4 center = tex2Dgrad(tex, uv, dx, dy);
        float4 ringAverage = ringWeight > 0 ? ring / ringWeight : center;
        return lerp(center, ringAverage, d.count / GetBlurDiskWeight(d));
    #else
        return BlurTexGrad(tex, uv, radius, maxSamples, dx, dy);
    #endif
}

#define MOCHIE_BLUR_SCREENSPACE(tex, uv, radius, maxSamples, pixelPos)            BlurScreenspaceQuadCore(tex, sampler##tex, uv, radius, maxSamples, pixelPos, false, false, tex, sampler##tex, InitBlurDepthSurface(1, 2, 1))
#define MOCHIE_BLUR_SCREENSPACE_CHROMATIC(tex, uv, radius, maxSamples, pixelPos)  BlurScreenspaceChromaticQuadCore(tex, sampler##tex, uv, radius, maxSamples, pixelPos, false, false, tex, sampler##tex, InitBlurDepthSurface(1, 2, 1))
#define MOCHIE_BLUR_SCREENSPACE_DEPTH(tex, uv, radius, maxSamples, pixelPos, blurDepth)            BlurScreenspaceQuadCore(tex, sampler##tex, uv, radius, maxSamples, pixelPos, false, true, _CameraDepthTexture, sampler_CameraDepthTexture, blurDepth)
#define MOCHIE_BLUR_SCREENSPACE_CHROMATIC_DEPTH(tex, uv, radius, maxSamples, pixelPos, blurDepth)  BlurScreenspaceChromaticQuadCore(tex, sampler##tex, uv, radius, maxSamples, pixelPos, false, true, _CameraDepthTexture, sampler_CameraDepthTexture, blurDepth)

#endif // MOCHIE_BLUR_INCLUDED
