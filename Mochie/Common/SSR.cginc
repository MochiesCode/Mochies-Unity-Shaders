#ifndef MOCHIE_SSR_INCLUDED
#define MOCHIE_SSR_INCLUDED

// Original made by error.mdl, Toocanzs, and Xiexe.
// Reworked and updated by Mochie

float3 GetSSRNoise(float2 pixelPos){
    int2 texel = frac(pixelPos * _NoiseTexSSR_TexelSize.xy) * _NoiseTexSSR_TexelSize.zw;
    return _NoiseTexSSR.Load(int3(texel, 0)).rgb;
}

float3 GetSSRBlur(float2 uvs, float radius, float noise){
    float2 texelSize = SSR_GRAB_TEXELSIZE.zw;
    float radiusPx = radius * texelSize.y;
    float3 refTotal = 0;
    [branch]
    if (radiusPx < 1){
        refTotal = MOCHIE_SAMPLE_TEX2D_SCREENSPACE(SSR_GRAB_TEX, uvs).rgb;
    }
    else {
        int taps = min(16, (int)ceil(radiusPx * radiusPx * 0.785));
        float2 radiusUV = radiusPx / texelSize;
        float s, c;
        sincos(noise * 6.2831853, s, c);
        float2 dir = float2(c, s);
        [loop]
        for (int i = 0; i < taps; i++){
            float2 uv = uvs + dir * sqrt((i + 0.5) / taps) * radiusUV;
            refTotal += MOCHIE_SAMPLE_TEX2D_SCREENSPACE(SSR_GRAB_TEX, uv).rgb;
            dir = float2(dir.x * -0.7373688 - dir.y * 0.6754903, dir.x * 0.6754903 + dir.y * -0.7373688);
        }
        refTotal /= taps;
    }
    return refTotal;
}

#define SSR_REFINE_STEPS 5

float GetSSRStepGrowth(int steps){
    float totalGrowth = 3.78 * pow(50.0 / steps, 0.85);
    return exp2(log2(totalGrowth) / (steps - 1));
}

float GetSSRBehind(float4 grabPos, float invP23, out float invDepth){
    float rcpW = 1.0 / grabPos.w;
    float2 rawToNDC = UNITY_NEAR_CLIP_VALUE < 0 ? float2(2, -1) : float2(1, 0);
    float ndc = MOCHIE_SAMPLE_TEX2D_SCREENSPACE(_CameraDepthTexture, grabPos.xy * rcpW).r * rawToNDC.x + rawToNDC.y;
    invDepth = max(rcpW + (ndc - grabPos.z * rcpW) * invP23, _ProjectionParams.w);
    return grabPos.w * invDepth - 1;
}

float4 TraceSSR(float3 wPos, float3 rayDir, float FdotR, float roughness, float3 noise, float reach, int steps){
    steps = clamp(steps, 2, 128);
    float growth = GetSSRStepGrowth(steps);
    float firstStep = 1.1 * reach * (growth - 1) / (exp2(steps * log2(growth)) - 1);
    float3 start = wPos + (0.15 * firstStep / FdotR) * rayDir;
    rayDir = normalize(rayDir + 0.2 * (0.5 - noise) * roughness * sqrt(FdotR));

    float4 clipStart = mul(UNITY_MATRIX_VP, float4(start, 1));
    float4 clipDir = mul(UNITY_MATRIX_VP, float4(rayDir, 0));
    float4 grabStart = MOCHIE_GRAB_SCREEN_POS(clipStart);
    float4 grabDir = MOCHIE_GRAB_SCREEN_POS(clipDir);

    float4 edgeStart = clipStart.w + float4(clipStart.xy, -clipStart.xy);
    float4 edgeDir = clipDir.w + float4(clipDir.xy, -clipDir.xy);
    float4 tEdges = edgeDir < 0 ? -edgeStart / edgeDir : 1e20;
    float tNear = clipDir.w < 0 ? (clipStart.w - _ProjectionParams.y) / -clipDir.w : 1e20;
    float tExit = any(edgeStart < 0) ? -1 : min(min(min(tEdges.x, tEdges.y), min(tEdges.z, tEdges.w)), tNear);

    float jitter = exp2(noise.r * log2(growth));
    float stepLen = firstStep * jitter;
    float tNext = firstStep * (jitter - 1) / (growth - 1);
    float invP23 = 1.0 / UNITY_MATRIX_P._m23;
    float tFront = 0;
    bool crossed = false;
    [loop]
    for (int i = 0; i < steps; i++){
        [branch]
        if (tNext > tExit)
            break;
        float invDepth;
        float behind = GetSSRBehind(grabStart + tNext * grabDir, invP23, invDepth);
        if (behind > -0.1 * stepLen * invDepth && behind < stepLen * invDepth){
            crossed = true;
            break;
        }
        tFront = tNext;
        tNext += stepLen;
        stepLen *= growth;
    }
    if (!crossed)
        return 0;
    float lo = tFront, hi = tNext;
    [unroll]
    for (int j = 0; j < SSR_REFINE_STEPS; j++){
        float t = 0.5 * (lo + hi);
        float invDepth;
        float behind = GetSSRBehind(grabStart + t * grabDir, invP23, invDepth);
        if (behind > 0 && behind < stepLen * invDepth)
            hi = t;
        else
            lo = t;
    }
    float4 grabHit = grabStart + hi * grabDir;
    return float4(grabHit.xy / grabHit.w, hi, smoothstep(1.1, 0.9, hi / reach));
}

float GetSSREdgeFade(float2 uvs, float edgeFade){
    edgeFade = max(edgeFade, 1e-4);
    uvs = ScreenUVToEyeUV(uvs);
    float xfade = smoothstep(0, edgeFade, uvs.x) * smoothstep(1, 1-edgeFade, uvs.x);
    float yfade = smoothstep(0, edgeFade, uvs.y) * smoothstep(1, 1-edgeFade, uvs.y);
    return xfade * yfade;
}

#define SSR_FADE_ROUGHNESS 0.1
#define SSR_MAX_ROUGHNESS 0.2

float4 GetSSR(float3 wPos, float3 rayDir, float3 faceNormal, float roughness, float3 albedo, float metallic, float2 pixelPos, int steps, float edgeFade){

    float FdotR = dot(faceNormal, rayDir);

    [branch]
    if (FdotR < 0 || roughness >= SSR_MAX_ROUGHNESS){
        return 0;
    }
    else {
        float3 noise = GetSSRNoise(pixelPos);
        float4 hit = TraceSSR(wPos, rayDir, FdotR, roughness, noise, 20, steps);
        float reflectionAlpha = hit.w * GetSSREdgeFade(hit.xy, edgeFade) * smoothstep(SSR_MAX_ROUGHNESS, SSR_FADE_ROUGHNESS, roughness);

        float4 reflection = 0;
        [branch]
        if (reflectionAlpha > 0){
            float blurRadius = 0.05 * (roughness * roughness) / (0.3 * 0.3);
            reflection.rgb = GetSSRBlur(hit.xy, blurRadius, noise.r);
            reflection.rgb = lerp(reflection.rgb, reflection.rgb*albedo, smoothstep(0, 1.75, metallic));
            reflection.a = reflectionAlpha;
        }

        return max(0, reflection);
    }
}

#endif // MOCHIE_SSR_INCLUDED
