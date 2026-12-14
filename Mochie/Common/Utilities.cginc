#ifndef UTILITIES_INCLUDED
#define UTILITIES_INCLUDED

#include "Time.cginc"

float2 Rotate2D(float2 coords, float rot){
    rot *= (UNITY_PI/180.0);
    float sinVal = sin(rot);
    float cosX = cos(rot);
    float2x2 mat = float2x2(cosX, -sinVal, sinVal, cosX);
    mat = ((mat*0.5)+0.5)*2-1;
    return mul(coords, mat);
}

float2 Rotate2DCentered(float2 coords, float rot){
    rot *= (UNITY_PI/180.0);
    float sinVal = sin(rot);
    float cosX = cos(rot);
    float2x2 mat = float2x2(cosX, -sinVal, sinVal, cosX);
    coords -= 0.5;
    coords = mul(coords, mat);
    coords += 0.5;
    return coords;
}

float3x3 AngleAxis3x3(float angle, float3 axis){
    float c, s;
    sincos(angle, s, c);

    float t = 1 - c;
    float x = axis.x;
    float y = axis.y;
    float z = axis.z;

    return float3x3(
        t * x * x + c,      t * x * y - s * z,  t * x * z + s * y,
        t * x * y + s * z,  t * y * y + c,      t * y * z - s * x,
        t * x * z - s * y,  t * y * z + s * x,  t * z * z + c
    );
}

float2 ScaleOffsetScrollUV(float2 uv, float2 scale, float2 offset, float2 scroll){
    return (uv + offset + (frac(GetTime().y * scroll * 0.1))) * scale;
}

float2 ScaleOffsetUV(float2 uv, float2 scale, float2 offset){
    return uv * scale + offset;
}

float2 ScaleOffsetRotateUV(float2 uv, float2 scale, float2 offset, float rot){
    uv -= offset + 0.5;
    uv = Rotate2D(uv, rot) + 0.5;
    uv = (uv - 0.5) / (abs(scale) > 0.0001 ? scale : 0.0001) + 0.5;
    return uv;
}

float2 ScaleOffsetRotateScrollUV(float2 uv, float2 scale, float2 offset, float rot, float2 scroll){
    uv = Rotate2DCentered(uv, rot);
    uv = uv * scale + offset;
    uv += frac(GetTime().y * scroll);
    return uv;
}

float _VRChatMirrorMode;

bool IsInMirror(){
    return unity_CameraProjection[2][0] != 0.f || unity_CameraProjection[2][1] != 0.f;
}

bool IsInVR(){
    bool isVR = false;
    #if UNITY_SINGLE_PASS_STEREO || defined(UNITY_STEREO_INSTANCING_ENABLED) || defined(UNITY_STEREO_MULTIVIEW_ENABLED)
        isVR = true;
    #endif
    return isVR;
}

void MirrorCheck(){
    if (IsInMirror()) discard;
}

bool IsLeftEye(){
    return IsInVR() && unity_StereoEyeIndex == 0;
}

bool IsRightEye(){
    return IsInVR() && unity_StereoEyeIndex == 1;
}

bool IsNotVR(){
    return !IsInVR() && _VRChatMirrorMode != 1;
}

float Average(float3 col){
    return (col.r + col.g + col.b)/3.0;
}

float Average(float4 value){
    return (value.x + value.y + value.z + value.w)/4.0;
}

float AverageRGB(float3 col){
    return (col.r + col.g + col.b)/3.0;
}

float maxRGB(float3 col){
    return max(max(col.r, col.g), col.b);
}

float max2(float2 p){
    return max(p.x, p.y);
}

float max3(float3 p){
    return max(max(p.x, p.y), p.z);
}

float max4(float4 p){
    return max(max(max(p.x, p.y), p.z), p.w);
}

#if !defined(SHADER_API_METAL) && !defined(SHADER_API_VULKAN)
float Pow5 (float x){
    return x*x * x*x * x;
}

float2 Pow5 (float2 x){
    return x*x * x*x * x;
}

float3 Pow5 (float3 x){
    return x*x * x*x * x;
}

float4 Pow5 (float4 x){
    return x*x * x*x * x;
}
#endif

// By d4rkpl4y3r
bool IsOutsideClipPlanes(float3 pos, float boundingRadius){
    // bool insideClipPlanes = true;
    uint outsideClipPlanes = 0u;
    [unroll]
    for (int i = 0; i < 6; i++)
    {
        float4 plane = unity_CameraWorldClipPlanes[i];
        // insideClipPlanes = insideClipPlanes && dot(plane.xyz, pos + plane.xyz * (plane.w + boundingRadius)) > 0;
        // we can skip the comparison by just or-ing the results as the sign bit is what we want
        outsideClipPlanes |= asuint(dot(plane.xyz, pos + plane.xyz * (plane.w + boundingRadius)));
    }
    // return !insideClipPlanes;
    return outsideClipPlanes & 0x80000000u;
}

// ---------------------------
// Remapping/Interpolation
// ---------------------------
float4 lerp3(float4 a, float4 b, float4 c, float t){
    if (t <= 1)
        return lerp(a, b, t);
    else
        return lerp(b, c, t*0.5);
}

float3 lerp3(float3 a, float3 b, float3 c, float t){
    if (t <= 1)
        return lerp(a, b, t);
    else
        return lerp(b, c, t*0.5);
}

float2 lerp3(float2 a, float2 b, float2 c, float t){
    if (t <= 1)
        return lerp(a, b, t);
    else
        return lerp(b, c, t*0.5);
}

float2 lerp3(float a, float b, float c, float t){
    if (t <= 1)
        return lerp(a, b, t);
    else
        return lerp(b, c, t*0.5);
}

float linearstep(float j, float k, float x) {
    x = clamp((x - j) / (abs(k - j) > 0.0001 ? k - j : 0.0001), 0.0, 1.0); 
    return x;
}

float2 linearstep(float2 j, float2 k, float2 x) {
    x = clamp((x - j) / (abs(k - j) > 0.0001 ? k - j : 0.0001), 0.0, 1.0); 
    return x;
}

float3 linearstep(float3 j, float3 k, float3 x) {
    x = clamp((x - j) / (abs(k - j) > 0.0001 ? k - j : 0.0001), 0.0, 1.0); 
    return x;
}

float4 linearstep(float4 j, float4 k, float4 x) {
    x = clamp((x - j) / (abs(k - j) > 0.0001 ? k - j : 0.0001), 0.0, 1.0); 
    return x;
}

float cubicstep(float x){
    float curve = linearstep(-1,1,1-pow(UNITY_PI * x / 2.0, 0.5));
    return pow(curve, 5);
}

float expstep(float x, float k, float n){
    return exp( -k*pow(x,n) );
}

float smoothlerp(float x, float y, float z){
    return lerp(x, y, smoothstep(0, 1, z));
}

float smootherstep(float edge0, float edge1, float x) {
    x = clamp((x - edge0) / (abs(edge1 - edge0) > 0.0001 ? edge1 - edge0 : 0.0001), 0.0, 1.0);
    return x * x * x * (x * (x * 6 - 15) + 10);    
}
float2 smootherstep(float2 edge0, float2 edge1, float2 x) {
    x = clamp((x - edge0) / (abs(edge1 - edge0) > 0.0001 ? edge1 - edge0 : 0.0001), 0.0, 1.0);
    return x * x * x * (x * (x * 6 - 15) + 10);    
}
float3 smootherstep(float3 edge0, float3 edge1, float3 x) {
    x = clamp((x - edge0) / (abs(edge1 - edge0) > 0.0001 ? edge1 - edge0 : 0.0001), 0.0, 1.0);
    return x * x * x * (x * (x * 6 - 15) + 10);    
}
float4 smootherstep(float4 edge0, float4 edge1, float4 x) {
    x = clamp((x - edge0) / (abs(edge1 - edge0) > 0.0001 ? edge1 - edge0 : 0.0001), 0.0, 1.0);
    return x * x * x * (x * (x * 6 - 15) + 10);
}

// From poi's helper functions
float Remap(float x, float minO, float maxO, float minN, float maxN){
    return minN + (x - minO) * (maxN - minN) / (abs(maxO - minO) > 0.0001 ? maxO - minO : 0.0001);
}

float2 Remap(float2 x, float2 minO, float2 maxO, float2 minN, float2 maxN){
    return minN + (x - minO) * (maxN - minN) / (abs(maxO - minO) > 0.0001 ? maxO - minO : 0.0001);
}

float3 Remap(float3 x, float3 minO, float3 maxO, float3 minN, float3 maxN){
    return minN + (x - minO) * (maxN - minN) / (abs(maxO - minO) > 0.0001 ? maxO - minO : 0.0001);
}

float4 Remap(float4 x, float4 minO, float4 maxO, float4 minN, float4 maxN){
    return minN + (x - minO) * (maxN - minN) / (abs(maxO - minO) > 0.0001 ? maxO - minO : 0.0001);
}

float RemapClamped(float x, float minO, float maxO, float minN, float maxN){
    return clamp(minN + (x - minO) * (maxN - minN) / (abs(maxO - minO) > 0.0001 ? maxO - minO : 0.0001), minN, maxN);
}

float2 RemapClamped(float2 x, float2 minO, float2 maxO, float2 minN, float2 maxN){
    return clamp(minN + (x - minO) * (maxN - minN) / (abs(maxO - minO) > 0.0001 ? maxO - minO : 0.0001), minN, maxN);
}

float3 RemapClamped(float3 x, float3 minO, float3 maxO, float3 minN, float3 maxN){
    return clamp(minN + (x - minO) * (maxN - minN) / (abs(maxO - minO) > 0.0001 ? maxO - minO : 0.0001), minN, maxN);
}

float4 RemapClamped(float4 x, float4 minO, float4 maxO, float4 minN, float4 maxN){
    return clamp(minN + (x - minO) * (maxN - minN) / (abs(maxO - minO) > 0.0001 ? maxO - minO : 0.0001), minN, maxN);
}

float RemapPositive(float x){
    return (x + 1) * 0.5;
}

float2 RemapPositive(float2 x){
    return (x + 1) * 0.5;
}

float3 RemapPositive(float3 x){
    return (x + 1) * 0.5;
}

float4 RemapPositive(float4 x){
    return (x + 1) * 0.5;
}

float RoundTo(float x, float y){
    return ceil(x*y)/y;
}

float3 GetObjPos(){
    return mul(unity_ObjectToWorld, float4(0,0,0,1));
}

float3 GetCameraPos(){
    float3 cameraPos = _WorldSpaceCameraPos;
    #if UNITY_SINGLE_PASS_STEREO || defined(UNITY_STEREO_INSTANCING_ENABLED) || defined(UNITY_STEREO_MULTIVIEW_ENABLED)
        cameraPos = (unity_StereoWorldSpaceCameraPos[0] + unity_StereoWorldSpaceCameraPos[1]) * 0.5;
    #endif
    return cameraPos;
}

float GetNearPlaneReach(){
    float4x4 projection = UNITY_MATRIX_P;
    float2 tangents = (1 + abs(float2(projection[0][2], projection[1][2]))) / abs(float2(projection[0][0], projection[1][1]));
    return _ProjectionParams.y * sqrt(1 + dot(tangents, tangents));
}

float3 GetNearPlanePoint(float3 eyeToPoint){
    float3 forward = -UNITY_MATRIX_V[2].xyz;
    return _WorldSpaceCameraPos + eyeToPoint * (_ProjectionParams.y / max(dot(eyeToPoint, forward), 1e-6));
}

float SmoothFalloff(float minRange, float maxRange, float distance){
    return smoothstep(maxRange, clamp(minRange, 0, maxRange-0.001), distance);
}

float GetBoxFalloff(float3 cameraPos, float3 objPos, float3 boxSize, float3 boxOffset, float blendDistance){
    float3 axisX = normalize(mul((float3x3)unity_ObjectToWorld, float3(1,0,0)));
    float3 axisY = normalize(mul((float3x3)unity_ObjectToWorld, float3(0,1,0)));
    float3 axisZ = normalize(mul((float3x3)unity_ObjectToWorld, float3(0,0,1)));
    float3 delta = cameraPos - objPos;
    float3 localPos = float3(dot(delta, axisX), dot(delta, axisY), dot(delta, axisZ)) - boxOffset;
    float3 extents = max(0.001, boxSize * 0.5);
    if (blendDistance <= 0.0)
        return all(abs(localPos) <= extents) ? 1.0 : 0.0;
    float3 distToEdge = extents - abs(localPos);
    float dist = min(distToEdge.x, min(distToEdge.y, distToEdge.z));
    float blend = clamp(blendDistance, 0.001, min(extents.x, min(extents.y, extents.z)));
    return smoothstep(0, blend, dist);
}

float GetBoxFalloff(float3 cameraPos, float3 objPos, float3 boxSize, float3 boxOffset){
    return GetBoxFalloff(cameraPos, objPos, boxSize, boxOffset, 0.0);
}

float GetBoxFalloff(float3 boxSize, float3 boxOffset, float blendDistance){
    return GetBoxFalloff(GetCameraPos(), GetObjPos(), boxSize, boxOffset, blendDistance);
}

float GetBoxFalloff(float3 boxSize, float3 boxOffset){
    return GetBoxFalloff(GetCameraPos(), GetObjPos(), boxSize, boxOffset, 0.0);
}

float Safe_DotClamped(float3 a, float3 b){
    return max(0.00001, dot(a,b));
}

float2 ApplyScaleOffset(float2 uv, float4 scaleOffset){
    return uv.xy * scaleOffset.xy + scaleOffset.zw;
}

//-----------------------------------------------------------------------------------
// Depth that's right in mirrors
//
// Popov's "An Efficient Depth Linearization Method for Oblique View Frustums"
//-----------------------------------------------------------------------------------

float2 GrabUVOffsetToNDC(float2 uvOffset){
    #if UNITY_UV_STARTS_AT_TOP
        uvOffset.y = -uvOffset.y;
    #endif
    return uvOffset * 2;
}

float2 GetGrabNDCOffset(float4 grabPos, float2 grabUV){
    return GrabUVOffsetToNDC(grabUV - grabPos.xy / grabPos.w);
}

float2 GetObliqueRaySlope(){
    return float2(UNITY_MATRIX_P._m20 / UNITY_MATRIX_P._m00, UNITY_MATRIX_P._m21 / UNITY_MATRIX_P._m11);
}

bool IsProjectionOblique(){
    return UNITY_MATRIX_P._m20 != 0 || UNITY_MATRIX_P._m21 != 0;
}

float2 GetObliqueZBufferParams(float2 clipZW, float2 ndcOffset){
    float zw = UNITY_MATRIX_P._m23;
    float rayZ = (clipZW.x - zw) / clipZW.y + dot(GetObliqueRaySlope(), ndcOffset);
    float2 rawToNDC = UNITY_NEAR_CLIP_VALUE < 0 ? float2(2, -1) : float2(1, 0);
    return float2(rawToNDC.x, rawToNDC.y - rayZ) / zw;
}

float2 GetZBufferParamsOnRay(float2 clipZW, float2 ndcOffset){
    float2 zbParams = _ZBufferParams.zw;
    [branch]
    if (IsProjectionOblique())
        zbParams = GetObliqueZBufferParams(clipZW, ndcOffset);
    return zbParams;
}

float2 GetZBufferParamsGrabUVSlope(){
    float2 slope = 0;
    [branch]
    if (IsProjectionOblique()){
        slope = GrabUVOffsetToNDC(-GetObliqueRaySlope() / UNITY_MATRIX_P._m23);
    }
    return slope;
}

float2 GetZBufferParamsAtGrabUV(float4 grabPos, float2 grabUV){
    float2 zbParams = _ZBufferParams.zw;
    [branch]
    if (IsProjectionOblique())
        zbParams = GetObliqueZBufferParams(grabPos.zw, GetGrabNDCOffset(grabPos, grabUV));
    return zbParams;
}

float GetInvEyeDepth(float rawDepth, float2 zbParams){
    return max(rawDepth * zbParams.x + zbParams.y, _ProjectionParams.w);
}

float LinearEyeDepthOnRay(float rawDepth, float2 clipZW, float2 ndcOffset){
    return 1.0 / GetInvEyeDepth(rawDepth, GetZBufferParamsOnRay(clipZW, ndcOffset));
}

float LinearEyeDepthOnRay(float rawDepth, float2 clipZW){
    return LinearEyeDepthOnRay(rawDepth, clipZW, 0);
}

#if defined(HAS_DEPTH_TEXTURE)

// Clean world normals by Neitri - https://github.com/netri/Neitri-Unity-Shaders/blob/master/Wireframe%20Overlay.shader
float4x4 inverse(float4x4 input){
    #define minor(a,b,c) determinant(float3x3(input.a, input.b, input.c))
    float4x4 cofactors = float4x4(
        minor(_22_23_24, _32_33_34, _42_43_44), 
        -minor(_21_23_24, _31_33_34, _41_43_44),
        minor(_21_22_24, _31_32_34, _41_42_44),
        -minor(_21_22_23, _31_32_33, _41_42_43),

        -minor(_12_13_14, _32_33_34, _42_43_44),
        minor(_11_13_14, _31_33_34, _41_43_44),
        -minor(_11_12_14, _31_32_34, _41_42_44),
        minor(_11_12_13, _31_32_33, _41_42_43),

        minor(_12_13_14, _22_23_24, _42_43_44),
        -minor(_11_13_14, _21_23_24, _41_43_44),
        minor(_11_12_14, _21_22_24, _41_42_44),
        -minor(_11_12_13, _21_22_23, _41_42_43),

        -minor(_12_13_14, _22_23_24, _32_33_34),
        minor(_11_13_14, _21_23_24, _31_33_34),
        -minor(_11_12_14, _21_22_24, _31_32_34),
        minor(_11_12_13, _21_22_23, _31_32_33)
    );
    #undef minor
    return transpose(cofactors) / determinant(input);
}

float3 GetWorldSpacePixelPos(float4 vertex, float2 screenOffset){
    float3 viewPos = UnityObjectToViewPos(vertex.xyz);
    float4 clipPos = mul(UNITY_MATRIX_P, float4(viewPos, 1));
    viewPos.xy += screenOffset * clipPos.w / float2(UNITY_MATRIX_P._m00, UNITY_MATRIX_P._m11);
    float3 worldDir = mul((float3x3)UNITY_MATRIX_I_V, viewPos);
    float2 screenUV = clipPos.xy / clipPos.w + screenOffset;
    screenUV.y *= _ProjectionParams.x;
    screenUV = screenUV * 0.5f + 0.5f;
    #if UNITY_SINGLE_PASS_STEREO
        screenUV = EyeUVToScreenUV(saturate(screenUV));
    #endif
    float depth = LinearEyeDepthOnRay(MOCHIE_SAMPLE_TEX2D_SCREENSPACE(_CameraDepthTexture, screenUV).r, clipPos.zw, screenOffset) / clipPos.w;
    float3 worldSpacePos = worldDir * depth + _WorldSpaceCameraPos;
    return worldSpacePos;
}

float3 GetWorldSpacePixelPosSP(float4 vertex, float2 scrnPos, float2 ndcOffset){
    float4 worldPos = mul(unity_ObjectToWorld, float4(vertex.xyz, 1));
    float2 clipZW = mul(UNITY_MATRIX_VP, worldPos).zw;
    float3 worldDir = worldPos.xyz - _WorldSpaceCameraPos;
    float depth = LinearEyeDepthOnRay(MOCHIE_SAMPLE_TEX2D_SCREENSPACE(_CameraDepthTexture, scrnPos).r, clipZW, ndcOffset) / clipZW.y;
    float3 worldSpacePos = worldDir * depth + _WorldSpaceCameraPos;
    return worldSpacePos;
}

float3 GetWorldSpacePixelPosSP(float4 vertex, float2 scrnPos){
    return GetWorldSpacePixelPosSP(vertex, scrnPos, 0);
}

void GetWorldNormals(float4 localPos, out float3 worldNormal, out float3 worldPos){
    float2 offset = 1.01 / _ScreenParams.xy; 
    worldPos = GetWorldSpacePixelPos(localPos, float2(0,0));
    float3 worldPos1 = GetWorldSpacePixelPos(localPos, float2(0, offset.y));
    float3 worldPos2 = GetWorldSpacePixelPos(localPos, float2(-offset.x, 0));
    worldNormal = normalize(cross(worldPos1 - worldPos, worldPos2 - worldPos));
}

#endif

float3 GetForwardVector(){
    #if UNITY_SINGLE_PASS_STEREO || defined(UNITY_STEREO_INSTANCING_ENABLED) || defined(UNITY_STEREO_MULTIVIEW_ENABLED)
        float3 p1 = mul(unity_StereoCameraToWorld[0], float4(0, 0, 1, 1));
        float3 p2 = mul(unity_StereoCameraToWorld[0], float4(0, 0, 0, 1));
    #else
        float3 p1 = mul(unity_CameraToWorld, float4(0, 0, 1, 1));
        float3 p2 = mul(unity_CameraToWorld, float4(0, 0, 0, 1));
    #endif
    return normalize(p2 - p1);
}

float2 GetPolarCoords(float2 uv, float2 center, float radialScale, float lengthScale) {
    float2 delta = uv - center;
    float radius = length(delta) * 2 * radialScale;
    float angle = atan2(delta.x, delta.y) * 1.0/6.28 * lengthScale;
    return float2(radius, angle);
}

float2x2 GetRotationMatrix(float axis){
    float c, s, ang;
    ang = (axis+90) * (UNITY_PI/180.0);
    sincos(ang, c, s);
    return float2x2(c,-s,s,c);
}

float3 Rotate3D(float3 coords, float3 axis){
    if (any(axis)){
        coords.xy = mul(GetRotationMatrix(axis.x), coords.xy);
        coords.xz = mul(GetRotationMatrix(axis.y), coords.xz);
        coords.yz = mul(GetRotationMatrix(axis.z), coords.yz);
    }
    return coords;
}

void Rotate3D2(inout float3 coords0, inout float3 coords1, float3 axis){
    if (any(axis)){
        float2x2 rotMatX = GetRotationMatrix(axis.x);
        float2x2 rotMatY = GetRotationMatrix(axis.y);
        float2x2 rotMatZ = GetRotationMatrix(axis.z);
        coords0.xy = mul(rotMatX, coords0.xy);
        coords0.xz = mul(rotMatY, coords0.xz);
        coords0.yz = mul(rotMatZ, coords0.yz);
        coords1.xy = mul(rotMatX, coords1.xy);
        coords1.xz = mul(rotMatY, coords1.xz);
        coords1.yz = mul(rotMatZ, coords1.yz);
    }
}

void Rotate3D3(inout float3 coords0, inout float3 coords1, inout float3 coords2, float3 axis){
    if (any(axis)){
        float2x2 rotMatX = GetRotationMatrix(axis.x);
        float2x2 rotMatY = GetRotationMatrix(axis.y);
        float2x2 rotMatZ = GetRotationMatrix(axis.z);
        coords0.xy = mul(rotMatX, coords0.xy);
        coords0.xz = mul(rotMatY, coords0.xz);
        coords0.yz = mul(rotMatZ, coords0.yz);
        coords1.xy = mul(rotMatX, coords1.xy);
        coords1.xz = mul(rotMatY, coords1.xz);
        coords1.yz = mul(rotMatZ, coords1.yz);
        coords2.xy = mul(rotMatX, coords2.xy);
        coords2.xz = mul(rotMatY, coords2.xz);
        coords2.yz = mul(rotMatZ, coords2.yz);
    }
}

float3 RotateToLight(float3 coords, float3 lightDir){
    float3 L = normalize(lightDir);
    L.y = max(L.y, 0.001);
    L = normalize(L);
    float3 A = float3(-L.z, 0.0, L.x);
    float3 crossAV = cross(A, coords);
    float dotAV = dot(A, coords);
    return coords * L.y + crossAV + A * (dotAV / (1.0 + L.y));
}

float3 GetNoiseRGB(float2 p, float3 str) {
    float3 rgb = 0;
    float3 p3 = frac(float3(p.xyx) * (float3(443.8975, 397.2973, 491.1871)+frac(GetTime().y)));
    p3 += dot(p3, p3.yxz + 19.19);
    rgb = frac(float3((p3.x + p3.y)*p3.z, (p3.x + p3.z)*p3.y, (p3.y + p3.z)*p3.x));
    rgb = (rgb-0.5)*2*str;
    return rgb;
}

float3 GetNoiseRGB(float2 p) {
    float3 rgb = 0;
    float3 p3 = frac(float3(p.xyx) * (float3(443.8975, 397.2973, 491.1871)+frac(GetTime().y)));
    p3 += dot(p3, p3.yxz + 19.19);
    rgb = frac(float3((p3.x + p3.y)*p3.z, (p3.x + p3.z)*p3.y, (p3.y + p3.z)*p3.x));
    rgb = (rgb-0.5)*2;
    return rgb;
}

float GetNoise(float2 p){
    float n = frac(sin(p.x*100+p.y*6574)*5647);
    n = linearstep(-1, 1, n);
    return n;
}

float GetNoise(float2 p, float str){
    float n = frac(sin(p.x*100+p.y*6574)*5647);
    n = linearstep(-1, 1, n)*str;
    return n;
}

float GetNoiseScreenFX(float2 p, float str){
    float n = GetNoiseRGB(p, str);
    return n;
}

float GetScanNoise(float2 p, float str, float thickness, float speed){
    float2 n = frac(p.yx * float2(443.8975*thickness*smoothstep(-100, 1, GetNoise(p)), 397.2973) + frac(GetTime().y*speed));
    float noise = (n + n) * 0.5;
    noise = (noise-0.5)*2*str;
    return noise;
}

float3 FlowUV (float2 uv, float time, float phase) {
    float progress = frac(time + phase);
    float waveform = 1-abs(1-2 * progress);
    uv += (time - progress) * float2(0.24, 0.2083333);
    float3 uvw = float3(uv, waveform);
    return uvw;
}

float2 GetFlipbookUV(float2 uv, float columns, float rows, float speed){
    float2 size = float2(1/columns, 1/rows);
    uint totalFrames = columns * rows;
    uint index = GetTime().y * speed;
    uint indexX = index % columns;
    uint indexY = floor((index % totalFrames) / columns);
    float2 offset = float2(size.x*indexX,-size.y*indexY);
    float2 flipbookUV = frac(uv)*size;
    flipbookUV.y = flipbookUV.y + size.y*(rows - 1);
    flipbookUV += offset;
    return flipbookUV;
}

float GetRimValue(float3 viewDir, float3 normal, float rimWidth, float rimEdge){
    float VdotL = abs(dot(viewDir, normal));
    float rim = pow(max(1-VdotL, 0.0001), (1-rimWidth) * 10);
    rimEdge = min(rimEdge, 0.499);
    rim = smoothstep(rimEdge, 1-rimEdge, rim);
    return rim;
}

float Dither8x8Bayer(int x, int y){
    const float dither[ 64 ] = {
        1, 49, 13, 61,  4, 52, 16, 64,
        33, 17, 45, 29, 36, 20, 48, 32,
        9, 57,  5, 53, 12, 60,  8, 56,
        41, 25, 37, 21, 44, 28, 40, 24,
        3, 51, 15, 63,  2, 50, 14, 62,
        35, 19, 47, 31, 34, 18, 46, 30,
        11, 59,  7, 55, 10, 58,  6, 54,
        43, 27, 39, 23, 42, 26, 38, 22
    };
    return dither[y * 8 + x] / 64;
}

float Dither(float2 pos, float alpha) {
    return alpha - Dither8x8Bayer(fmod(pos.x, 8), fmod(pos.y, 8));
}

// Interleaved gradient noise (Jimenez 2014)
float InterleavedGradientNoise(float2 pos){
    return frac(52.9829189 * frac(dot(pos, float2(0.06711056, 0.00583715))));
}

float3 DitherTo8Bit(float3 color, float2 pos){
    float noise = (InterleavedGradientNoise(pos) + InterleavedGradientNoise(pos + float2(47, 17)) - 1) / 255;
    #if defined(UNITY_COLORSPACE_GAMMA)
        return max(color + noise, 0);
    #else
        return pow(max(pow(max(color, 0), 1 / 2.2) + noise, 0), 2.2);
    #endif
}

void ApplyVertRounding(inout float4 worldPos, inout float4 localPos, float precision, float strength, float mask){
    precision = abs(precision) > 0.0001 ? precision : 0.0001;
    worldPos.xyz = lerp(worldPos.xyz, ceil(worldPos.xyz*precision)/precision, strength * mask);
    localPos = mul(unity_WorldToObject, worldPos);
}

float2 GetGrabPos(float4 grabPos){
    #if UNITY_UV_STARTS_AT_TOP
        float scale = -1.0;
    #else
        float scale = 1.0;
    #endif
    float halfPosW = grabPos.w * 0.5;
    grabPos.y = (grabPos.y - halfPosW) * _ProjectionParams.x * scale + halfPosW;
    #if SHADER_API_D3D9 || SHADER_API_D3D11
        grabPos.w += 0.00000000001;
    #endif
    return(grabPos / grabPos.w).xy;
}

float GetWave(int wave, float speed, float amp){
    float pulse = 1;
    switch (wave){
        case 0: break;													// None
        case 1: pulse = 0.5*(sin(GetTime().y * speed)+1); break; 			// Sin
        case 2: pulse = round((sin(GetTime().y * speed)+1)*0.5); break;		// Square
        case 3: pulse = abs((GetTime().y * (speed * 0.333)%2)-1); break;	// Triangle
        case 4: pulse = frac(GetTime().y * (speed * 0.2)); break; 			// Saw
        case 5: pulse = 1-frac(GetTime().y * (speed * 0.2)); break; 		// Reverse Saw
        default: break;
    }
    return max(0, lerp(1, pulse, amp));
}

float ChannelCheck(float4 rgba, int channel){
    return rgba[channel];
}

float GetHorizonFade(float lightHeight){
    bool directional = _WorldSpaceLightPos0.w == 0 && any(_WorldSpaceLightPos0.xyz);
    // The scene view's light with scene lighting off follows the camera
    bool sceneViewLight = dot(_WorldSpaceLightPos0.xyz, UNITY_MATRIX_V[2].xyz) > 0.99999;
    return directional && !sceneViewLight ? saturate(lightHeight * 50) : 1;
}

// GGXTerm's 1e-7 epsilon dims the peak below 0.0178 (0.0178^4 = 1e-7)
float GetHighlightRoughness(float roughness){
    return max(lerp(0.003, 1, roughness), 0.0178);
}

void ApplyPBRFiltering(inout float value, float contrast, float intensity, float lightness, int shouldApply, inout float previewValue){
    if (shouldApply == 1){
        value = saturate(lerp(0.5, value, contrast));
        value += saturate(value * intensity);
        value = saturate(value + lightness);
        previewValue = value;
    }
}

void ApplyPBRFiltering(inout float3 value, float contrast, float intensity, float lightness, int shouldApply, inout float3 previewValue){
    if (shouldApply == 1){
        value = saturate(lerp(0.5, value, contrast));
        value += saturate(value * intensity);
        value = saturate(value + lightness);
        previewValue = value;
    }
}

#endif