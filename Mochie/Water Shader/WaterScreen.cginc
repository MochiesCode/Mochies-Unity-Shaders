#ifndef WATER_SCREEN_INCLUDED
#define WATER_SCREEN_INCLUDED

#if !defined(WATER_DEPTH_PASS)

float2 GetDepthTextureUV(float2 screenUV){
    #if UNITY_UV_STARTS_AT_TOP
        if (_CameraDepthTexture_TexelSize.y < 0)
            screenUV.y = 1 - screenUV.y;
    #endif
    #if !(defined(SHADER_API_GLCORE) || defined(SHADER_API_GLES) || defined(SHADER_API_GLES3))
        screenUV.y = _ProjectionParams.x * 0.5 + 0.5 - screenUV.y * _ProjectionParams.x;
    #endif
    return screenUV;
}

// The depth texture's texel under a grab uv, so depth tests see whole texels
float2 AlignWithDepthTexel(float2 uv){
    #if UNITY_UV_STARTS_AT_TOP
        if (_CameraDepthTexture_TexelSize.y < 0)
            uv.y = 1 - uv.y;
    #endif
    uv = (floor(uv * _CameraDepthTexture_TexelSize.zw) + 0.5) * abs(_CameraDepthTexture_TexelSize.xy);
    #if UNITY_UV_STARTS_AT_TOP
        if (_CameraDepthTexture_TexelSize.y < 0)
            uv.y = 1 - uv.y;
    #endif
    return uv;
}

float GetInvBackgroundDepth(v2f i, float2 screenUV){
    float rawDepth = MOCHIE_SAMPLE_TEX2D_SCREENSPACE(_CameraDepthTexture, GetDepthTextureUV(screenUV)).r;
    return GetInvEyeDepth(rawDepth, GetZBufferParamsAtGrabUV(i.uvGrab, screenUV));
}

float2 GrabPosToUV(float4 grabPos){
    return grabPos.xy * (1.0 / max(grabPos.w, 0.00001));
}

// How much of a shift from baseUV fits on the screen, keeping it within half the room to the edge
float GetShiftFit(float2 baseUV, float2 shiftedUV){
    float2 baseEyeUV = ScreenUVToEyeUV(baseUV);
    float2 shift = ScreenUVToEyeUV(shiftedUV) - baseEyeUV;
    float2 room = (shift < 0 ? baseEyeUV : 1 - baseEyeUV) * 0.5;
    float2 fits = room / max(abs(shift), 1e-6);
    return saturate(min(fits.x, fits.y));
}

// The world space ray step for a screen uv step
float3 GetScreenRayOffset(float2 uvOffset){
    float2 ndcOffset = GrabUVOffsetToNDC(ScreenUVToEyeUV(uvOffset) - ScreenUVToEyeUV(0));
    return mul((float3x3)UNITY_MATRIX_I_V, float3(ndcOffset.x / UNITY_MATRIX_P._m00, ndcOffset.y / UNITY_MATRIX_P._m11, 0));
}

// The deepest the refraction bends for
#define MAX_BEND_DEPTH 2

// How far a tilted surface shifts the refracted ray at a depth, against a flat one
float3 GetBendOffset(float3 viewDir, float3 normal, float3 down, float depth){
    float cosI = dot(viewDir, -down);
    float rcpCosT = rsqrt(1 - (1 - cosI * cosI) / (WATER_IOR * WATER_IOR));
    float3 tilt = normal + down * dot(normal, -down);
    float3 across = -viewDir - cosI * down;
    across *= rsqrt(max(dot(across, across), 1e-8));
    float sidewaysBend = cosI * rcpCosT / WATER_IOR - 1;
    float steepnessBend = sidewaysBend * rcpCosT * rcpCosT;
    float3 offset = (sidewaysBend * tilt + (steepnessBend - sidewaysBend) * dot(tilt, across) * across) * (depth * _DistortionStrength);
    return offset * min(1, depth * rsqrt(max(dot(offset, offset), 1e-10)));
}

// How far a ray that rises through a crest's face shifts at a distance past it, from the face's whole bend
float3 GetCrestBendOffset(float3 viewDir, float3 normal, float distance){
    float3 rayDir = -viewDir;
    float3 bent = refract(rayDir, normal, 1.0 / WATER_IOR);
    return (bent - rayDir * dot(bent, rayDir)) * (distance * _DistortionStrength);
}

#endif

#endif // WATER_SCREEN_INCLUDED
