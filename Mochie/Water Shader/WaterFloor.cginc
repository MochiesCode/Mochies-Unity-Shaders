#ifndef WATER_FLOOR_INCLUDED
#define WATER_FLOOR_INCLUDED

// What the water is seen over, from the depth texture: its position and a normal smooth enough to fade lighting by

#if !defined(WATER_DEPTH_PASS)

float GetRawDepth(float2 depthUV){
    return MOCHIE_SAMPLE_TEX2D_SCREENSPACE(_CameraDepthTexture, depthUV).r;
}

// The seen surface's step to one side, from the nearer of the two depth texels beside it
float3 GetSeenTangent(float2 depthUV, float2 depthTexel, float3 seenRay, float3 rayOffset, float seenEyeDepth, float2 zbParams, float zbSlope){
    float2 rawDepths = float2(GetRawDepth(depthUV + depthTexel), GetRawDepth(depthUV - depthTexel));
    float2 depths = 1.0 / max(rawDepths * zbParams.x + zbParams.y + float2(zbSlope, -zbSlope), _ProjectionParams.w);
    bool nearSide = abs(depths.x - seenEyeDepth) < abs(depths.y - seenEyeDepth);
    float side = nearSide ? 1 : -1;
    return side * ((seenRay + side * rayOffset) * (nearSide ? depths.x : depths.y) - seenRay * seenEyeDepth);
}

float3 FaceCamera(float3 normal, float3 position){
    normal *= rsqrt(max(dot(normal, normal), 1e-20));
    return dot(normal, _WorldSpaceCameraPos - position) < 0 ? -normal : normal;
}

#define FLOOR_NORMAL_RADIUS 0.05

struct DepthNormalFrame {
    float3 position;
    float3 dx, dy;
    float2 uv, uvDx, uvDy;
    float eyeDepth;
};

DepthNormalFrame GetDepthNormalFrame(float3 position, float2 depthUV, float3 tangentX, float3 tangentY){
    DepthNormalFrame f;
    f.position = position;
    f.dx = tangentX;
    f.dy = tangentY;
    f.eyeDepth = max(dot(position - _WorldSpaceCameraPos, -UNITY_MATRIX_V[2].xyz), 1e-5);
    f.uv = depthUV;
    f.uvDx = float2(abs(_CameraDepthTexture_TexelSize.x), 0);
    f.uvDy = float2(0, abs(_CameraDepthTexture_TexelSize.y));
    return f;
}

float GetDepthOffset(DepthNormalFrame f, float2 offset, float3 ray, float3 rayOffset, out bool onScreen){
    float2 uv = f.uv + offset.x * f.uvDx + offset.y * f.uvDy;
    onScreen = all(uv == saturate(uv)) && uv.x == ClampScreenUVToEye(uv).x;
    float2 zbParams = _ZBufferParams.zw;
    [branch]
    if (IsProjectionOblique())
        zbParams = GetObliqueZBufferParams(mul(UNITY_MATRIX_VP, float4(_WorldSpaceCameraPos + ray + rayOffset, 1)).zw, 0);
    return 1.0 / GetInvEyeDepth(GetRawDepth(uv), zbParams);
}

// The chord across the point when its two sides lie on one surface, else the side that stays on it
float3 GetSmoothTangent(DepthNormalFrame f, float2 offset, float3 ray, float3 rayOffset, float3 flatStep, float3 flatNormal, float reach){
    bool plusOnScreen, minusOnScreen;
    float plusDepth = GetDepthOffset(f, offset, ray, rayOffset, plusOnScreen);
    float minusDepth = GetDepthOffset(f, -offset, ray, -rayOffset, minusOnScreen);
    float along = plusDepth - minusDepth;
    float across = plusDepth + minusDepth;
    float rayRay = dot(ray, ray);
    float rayOff = dot(ray, rayOffset);
    float offOff = dot(rayOffset, rayOffset);
    float offLine = f.eyeDepth * across - 2 * plusDepth * minusDepth;
    float chordSq = rayRay * along * along + 2 * rayOff * along * across + offOff * across * across;
    float maxOffLine = 0.35 * reach;
    if (plusOnScreen && minusOnScreen && offLine * offLine * (rayRay * offOff - rayOff * rayOff) < maxOffLine * maxOffLine * chordSq)
        return ray * along + rayOffset * across;
    float rayNormal = dot(ray, flatNormal);
    float offNormal = dot(rayOffset, flatNormal);
    float plusOffPlane = abs(rayNormal * (plusDepth - f.eyeDepth) + offNormal * plusDepth);
    float minusOffPlane = abs(rayNormal * (minusDepth - f.eyeDepth) - offNormal * minusDepth);
    bool plusOnSurface = plusOnScreen && plusOffPlane < 0.7 * reach;
    bool minusOnSurface = minusOnScreen && minusOffPlane < 0.7 * reach;
    if (plusOnSurface && (!minusOnSurface || plusOffPlane < minusOffPlane))
        return ray * (plusDepth - f.eyeDepth) + rayOffset * plusDepth;
    if (minusOnSurface)
        return ray * (f.eyeDepth - minusDepth) + rayOffset * minusDepth;
    return flatStep;
}

// A normal from depth reads FLOOR_NORMAL_RADIUS away, so it doesn't step at every triangle like the flat one does
float3 GetSmoothNormal(DepthNormalFrame f){
    float3 flatNormal = FaceCamera(cross(f.dy, f.dx), f.position);
    float3 ray = (f.position - _WorldSpaceCameraPos) / f.eyeDepth;
    float3 rayDx = GetScreenRayOffset(f.uvDx);
    float3 rayDy = GetScreenRayOffset(f.uvDy);
    float2 pixelSize = float2(length(rayDx), length(rayDy)) * f.eyeDepth;
    float2 eyeUV = ScreenUVToEyeUV(f.uv);
    float2 toEdge = min(eyeUV, 1 - eyeUV) * _ScreenParams.xy - 1;
    float2 steps = clamp(min(FLOOR_NORMAL_RADIUS / max(pixelSize, 1e-6), toEdge), 1, 64);
    float3 tangentX = GetSmoothTangent(f, float2(steps.x, 0), ray, rayDx * steps.x, f.dx * steps.x, flatNormal, pixelSize.x * steps.x);
    float3 tangentY = GetSmoothTangent(f, float2(0, steps.y), ray, rayDy * steps.y, f.dy * steps.y, flatNormal, pixelSize.y * steps.y);
    float3 normal = cross(tangentY, tangentX);
    return dot(normal, normal) > 1e-20 ? FaceCamera(normal, f.position) : flatNormal;
}

#endif

#endif // WATER_FLOOR_INCLUDED
