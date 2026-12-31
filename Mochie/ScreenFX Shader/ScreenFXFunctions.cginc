#ifndef SCREENFX_FUNCTIONS_INCLUDED
#define SCREENFX_FUNCTIONS_INCLUDED

bool IsHiddenFromCamera(){
    return IsInMirror() || (_CameraRenderMode == 1 && _VRChatCameraMode > 0) || (_CameraRenderMode == 2 && _VRChatCameraMode == 0);
}

float GetGlobalFalloff(float3 cameraPos, float3 objPos, float objDist){
    if (_FalloffMode == 1){
        return GetBoxFalloff(cameraPos, objPos, _BoxSize.xyz, _BoxOffset.xyz, _BlendDistance);
    }
    else {
        return SmoothFalloff(_MinRange, _MaxRange, objDist);
    }
}

float GetFalloff(int useGlobal, float globalFalloff, int falloffMode, float minRange, float maxRange, float3 boxSize, float3 boxOffset, float blendDistance, float3 cameraPos, float3 objPos, float objDist){
    if (useGlobal == 1)
        return globalFalloff;
    if (falloffMode == 1)
        return GetBoxFalloff(cameraPos, objPos, boxSize, boxOffset, blendDistance);
    return SmoothFalloff(minRange, maxRange, objDist);
}

float GetFalloff(int useGlobal, float globalFalloff, float minRange, float maxRange, float distance){
    return lerp(SmoothFalloff(minRange, maxRange, distance), globalFalloff, useGlobal);
}

float2 GetFrontFaceUV(float3 raycast){
    float2 facePos = unity_OrthoParams.w == 1 ? -raycast.xy / float2(20, 10) : raycast.xy / raycast.z * float2(0.5 / 1.4, 0.5);
    return float2(0.5 - facePos.x, 0.5 + facePos.y);
}

#define SCREENFX_DISTORTION_SCALE (64.0 / 1080.0)

// ---------------------------
// Audio Link
// ---------------------------

#include "../Common/AudioLink.cginc"

float GetAudioLinkBand(audioLinkData ald, float strength, int band, float remapMin, float remapMax){
    if (!ald.textureExists)
        return 1;
    float4 bands = float4(ald.bass, ald.lowMid, ald.upperMid, ald.treble);
    float remapped = Remap(bands[band], _AudioLinkMin, _AudioLinkMax, remapMin, remapMax);
    return lerp(1, remapped, strength*_AudioLinkStrength);
}

void InitializeAudioLink(inout audioLinkData al, float time){
    float versionBand = 1;
    float versionTime = 1;
    al.textureExists = AudioLinkIsAvailable();
    if (al.textureExists){
        al.bass = AudioLinkData(ALPASS_AUDIOBASS);
        al.lowMid = AudioLinkData(ALPASS_AUDIOLOWMIDS);
        al.upperMid = AudioLinkData(ALPASS_AUDIOHIGHMIDS);
        al.treble = AudioLinkData(ALPASS_AUDIOTREBLE);
    }
}

void TransferAudioLink(inout v2f o, audioLinkData ald){
    #if defined(_AUDIOLINK_ON)
        o.audioLinkBands = float4(ald.bass, ald.lowMid, ald.upperMid, ald.treble);
    #endif
}

audioLinkData GetAudioLinkData(v2f i){
    audioLinkData ald = (audioLinkData)0;
    #if defined(_AUDIOLINK_ON)
        ald.textureExists = AudioLinkIsAvailable();
        ald.bass = i.audioLinkBands.x;
        ald.lowMid = i.audioLinkBands.y;
        ald.upperMid = i.audioLinkBands.z;
        ald.treble = i.audioLinkBands.w;
    #endif
    return ald;
}


// ---------------------------
// Triplanar/Depth
// ---------------------------

void GetDepth(v2f i, out float3 wPos, out float3 wNorm, out float depth){
    float2 uv = i.uv.xy;
    depth = Linear01Depth(SampleDepthTex(uv));
    float3 raycast = i.raycast * (_ProjectionParams.z / i.raycast.z);
    float4 vPos = float4(raycast * depth, 1);
    wPos = mul(unity_CameraToWorld, vPos).xyz;
    wNorm = normalize(cross(ddy(wPos), ddx(wPos)));
}

float GetRadius(v2f i, float3 pos, float range, float falloff){
    GetDepth(i, wPos, wNorm, depth);
    float dist = distance(wPos, pos);
    falloff = falloff == 0 ? 0.001 : falloff;
    dist = smoothstep(range, range - falloff, dist);
    return dist;
}

void GetTriplanarGradients(out float3 dpdx, out float3 dpdy){
    dpdx = ddx(wPos);
    dpdy = ddy(wPos);
    float pixelSize = 2.0 / (abs(UNITY_MATRIX_P._m11) * _ScreenParams.y);
    if (unity_OrthoParams.w != 1)
        pixelSize *= depth * _ProjectionParams.z;
    float maxLength = 4 * pixelSize;
    dpdx *= min(1, maxLength * rsqrt(max(dot(dpdx, dpdx), 1e-12)));
    dpdy *= min(1, maxLength * rsqrt(max(dot(dpdy, dpdy), 1e-12)));
}

float3 GetTriplanarWeights(){
    float3 weights = abs(wNorm);
    weights /= dot(weights, 1);
    weights = weights < 0.02 ? 0 : weights;
    return weights / dot(weights, 1);
}

float GetTriplanarLod(float2 dx, float2 dy, float2 texSize){
    dx *= texSize;
    dy *= texSize;
    return 0.5 * log2(max(max(dot(dx, dx), dot(dy, dy)), 1e-8));
}

float2 GetTriplanarDistortion(float3 dpdx, float3 dpdy, bool visible){
    float3 pos = wPos + GetTime().y*_DistortionSpeed;
    float3 weights = visible ? GetTriplanarWeights() : 0;
    float2 st = _NormalMap_ST.xy;
    float2 texSize = _NormalMap_TexelSize.zw;
    float2 normalX = 0;
    float2 normalY = 0;
    float2 normalZ = 0;
    [branch]
    if (weights.x > 0)
        normalX = UnpackNormal(tex2Dlod(_NormalMap, float4(pos.yz * st, 0, GetTriplanarLod(dpdx.yz * st, dpdy.yz * st, texSize)))).rg;
    [branch]
    if (weights.y > 0)
        normalY = UnpackNormal(tex2Dlod(_NormalMap, float4(pos.xz * st, 0, GetTriplanarLod(dpdx.xz * st, dpdy.xz * st, texSize)))).rg;
    [branch]
    if (weights.z > 0)
        normalZ = UnpackNormal(tex2Dlod(_NormalMap, float4(pos.xy * st, 0, GetTriplanarLod(dpdx.xy * st, dpdy.xy * st, texSize)))).rg;
    return normalX * weights.x + normalY * weights.y + normalZ * weights.z;
}

// ---------------------------
// Color Filters
// ---------------------------
float3 GetInversion(float3 col){
    col.rgb = abs(_Invert - col.rgb);
    col.r = abs(_InvertR - col.r);
    col.g = abs(_InvertG - col.g);
    col.b = abs(_InvertB - col.b);
    return col;
}
// dot(col, float3(0.3,0.59,0.11))
void ApplySaturation(inout float3 col){
    float3 satCol = GetSaturation(col, _Saturation);
    float satR = GetSaturation(satCol, _SaturationR).r;
    float satG = GetSaturation(satCol, _SaturationG).g;
    float satB = GetSaturation(satCol, _SaturationB).b;
    col = float3(satR, satG, satB);
}

void ApplyGeneralFilters(inout float3 col){
    ApplySaturation(col);
    [branch]
    if (_HDR > 0)
        col = lerp(col, GetHDR(col), _HDR);
    col = GetContrast(col, _Contrast);
    col *= _Brightness;
}

void ApplyNoise(v2f i, inout float3 col, audioLinkData ald){
    float3 noiseCol = col;
    noiseCol += GetScanNoise(i.uv, _ScanLine, _ScanLineThick, _ScanLineSpeed);
    noiseCol += GetNoiseRGB(i.uv, _NoiseRGB);
    noiseCol += GetNoiseScreenFX(i.uv, _Noise);
    float interpolator = _NoiseStrength * i.noiseF * i.pulseSpeed;
    #if defined(_AUDIOLINK_ON)
        interpolator *= GetAudioLinkBand(ald, _AudioLinkNoiseStrength, _AudioLinkNoiseBand, _AudioLinkNoiseMin, _AudioLinkNoiseMax);
    #endif
    col = lerp(col, noiseCol, interpolator);
}

void ApplyColor(v2f i, inout float3 col, audioLinkData ald){
    float3 rgb = GetInversion(col) * _Color;
    _Hue += lerp(0, frac(GetTime().y*_AutoShiftSpeed), _AutoShift);
    float3 hsv = rgb;
    if ((_Hue > 0 && _Hue < 1) || _AutoShift == 1 || _MonoTint == 1){
        if (_HueMode == 0)
            hsv = HueShift(rgb, _Hue, _MonoTint);
        else
            hsv = HueShiftOklab(rgb, _Hue, _MonoTint);
    }
    float3 filteredCol = hsv*_RGB;
    ApplyGeneralFilters(filteredCol);
    float interpolator = _FilterStrength * i.colorF;
    SCREENFX_PRO_PULSE_COLOR(interpolator, i)
    #if defined(_AUDIOLINK_ON)
        interpolator *= GetAudioLinkBand(ald, _AudioLinkFilteringStrength, _AudioLinkFilteringBand, _AudioLinkFilteringMin, _AudioLinkFilteringMax);
    #endif
    col = lerp(col, filteredCol, interpolator);
}

void ApplyClamp(v2f i, inout float3 col){
    if (_ClampToggle == 1)
        col = clamp(col, 0, _ClampMax / max(i.colorF, 1e-4));
}

void ApplyTransparency(v2f i, inout float4 col){
    switch (_BlendMode){
        case 1: col.a = _Opacity; break;
        case 2: col.rgb *= i.globalF * _Opacity; col.a = i.globalF * _Opacity; break;
        case 3: case 4: col.rgb *= i.globalF; col.rgb *= _Opacity; break;
        case 5: col = lerp(1, col, i.globalF*_Opacity); break;
        case 6: col = lerp(0.5, col, i.globalF*_Opacity); break;
        default: break;
    }
}

bool IsMainPassFadedOut(v2f o){
    float falloff = 0;
    #if defined(_COLOR_ON)
        falloff = max(falloff, o.colorF);
    #endif
    #if defined(_SHAKE_ON)
        falloff = max(falloff, o.shakeF);
    #endif
    #if defined(_DISTORTION_ON) || defined(_DISTORTION_WORLD_ON)
        falloff = max(falloff, o.distortionF);
    #endif
    #if BLUR_ENABLED
        falloff = max(falloff, o.blurF);
    #endif
    #if defined(_NOISE_ON)
        falloff = max(falloff, o.noiseF);
    #endif
    if (_BlendMode > 1)
        falloff = max(falloff, o.globalF);
    SCREENFX_PRO_MAIN_FALLOFF(o, falloff)
    return falloff <= 0;
}

// ---------------------------
// Shake
// ---------------------------

#define SHAKE_NOISE_CENTER 0.405

// Random offsets per second at a speed of 1
#define SHAKE_KEYS_PER_SPEED 5.0

float ShakeHash(uint n){
    n = n * 747796405u + 2891336453u;
    n = ((n >> ((n >> 28u) + 4u)) ^ n) * 277803737u;
    n = (n >> 22u) ^ n;
    return n * (2.0 / 4294967295.0) - 1.0;
}

// Catmull-Rom through random keys
float ShakeNoiseSmooth(float x, uint axis){
    float k = floor(x);
    float f = x - k;
    uint n = uint(k) * 2u + axis;
    float p0 = ShakeHash(n - 2u);
    float p1 = ShakeHash(n);
    float p2 = ShakeHash(n + 2u);
    float p3 = ShakeHash(n + 4u);
    return p1 + 0.5 * f * (p2 - p0 + f * (2.0 * p0 - 5.0 * p1 + 4.0 * p2 - p3 + f * (3.0 * (p1 - p2) + p3 - p0)));
}

float2 GetShakeSway(){
    float2 speed = float2(_ShakeSpeedX, _ShakeSpeedY);
    float2 x = fmod(GetTime().y, 3600.0) * speed * SHAKE_KEYS_PER_SPEED;
    float2 sway;
    if (_ShakeModel == 1)
        sway = float2(ShakeHash(uint(x.x) * 2u), ShakeHash(uint(x.y) * 2u + 1u));
    else
        sway = float2(ShakeNoiseSmooth(x.x, 0u), ShakeNoiseSmooth(x.y, 1u));
    return sway * (speed > 0);
}

#define SHAKE_SWAY_SCALE (50.0 / 1080.0)

void ApplyNoiseShake(inout v2f o, audioLinkData ald){
    if (_ShakeModel == 2){
        float amplitude = _Amplitude * 0.2;
        #if defined(_AUDIOLINK_ON)
            amplitude *= GetAudioLinkBand(ald, _AudioLinkShakeStrength, _AudioLinkShakeBand, _AudioLinkShakeMin, _AudioLinkShakeMax);
        #endif
        float2 noiseUV = GetTime().x * _ShakeSpeedXY;
        float2 offset = tex2Dlod(_ShakeNoiseTex, float4(noiseUV, 0, 0)).rg - SHAKE_NOISE_CENTER;
        o.uv.xy += EyeUVOffsetToScreenUV(offset * o.pulseSpeed * o.shakeF * amplitude) * o.uv.w;
    }
}

void ApplyShake(inout v2f i, audioLinkData ald){
    if (_ShakeModel != 2){
        float amplitude = _Amplitude * i.shakeF;
        #if defined(_AUDIOLINK_ON)
            amplitude *= GetAudioLinkBand(ald, _AudioLinkShakeStrength, _AudioLinkShakeBand, _AudioLinkShakeMin, _AudioLinkShakeMax);
        #endif
        i.uv.xy += GetShakeSway() * amplitude * GetBlurRadiusScreen(SHAKE_SWAY_SCALE);
    }
}

// ---------------------------
// Distortion
// ---------------------------

void ApplyMapDistortion(inout v2f i, audioLinkData ald){
    float2 uv1 = TRANSFORM_TEX(GetFrontFaceUV(i.raycast), _NormalMap) + GetTime().y * _DistortionSpeed;
    uv1.x *= 1.4;
    float strength = _DistortionStr * i.distortionF;
    #if defined(_AUDIOLINK_ON)
        strength *= GetAudioLinkBand(ald, _AudioLinkDistortionStrength, _AudioLinkDistortionBand, _AudioLinkDistortionMin, _AudioLinkDistortionMax);
    #endif
    float2 distMap = UnpackNormal(tex2D(_NormalMap, uv1)).rg;
    i.uv.xy += distMap * strength * GetBlurRadiusScreen(SCREENFX_DISTORTION_SCALE);
}

void ApplyWGDistortion(inout v2f i, audioLinkData ald){
    float strength = _DistortionStr * i.distortionF;
    #if defined(_AUDIOLINK_ON)
        strength *= GetAudioLinkBand(ald, _AudioLinkDistortionStrength, _AudioLinkDistortionBand, _AudioLinkDistortionMin, _AudioLinkDistortionMax);
    #endif
    float3 distortPos = lerp(i.cameraPos, i.objPos, _DistortionP2O);
    float radius = GetRadius(i, distortPos, _DistortionRadius, _DistortionFade);
    float3 dpdx, dpdy;
    GetTriplanarGradients(dpdx, dpdy);
    float2 distMap = GetTriplanarDistortion(dpdx, dpdy, radius * strength != 0);
    i.uv.xy += distMap * (strength * radius) * GetBlurRadiusScreen(SCREENFX_DISTORTION_SCALE);
}

// ---------------------------
// Blur
// ---------------------------
void EncodeHDR(inout float3 rgb) {
    rgb *= 1.0 / 8;
    float m = max(max(rgb.r, rgb.g), max(rgb.b, 1e-6));
    m = ceil(m * 255) / 255;
    rgb /= m;
}

void ApplyCrush(inout float3 col, float strength){
    float3 crushCol = GammaToLinearSpace(col);
    EncodeHDR(crushCol);
    col = lerp(col, crushCol, strength);
}

float GetDoF(v2f i){
    float3 focusPos = lerp(i.cameraPos, i.objPos, _DoFP2O);
    return saturate(GetRadius(i, focusPos, _DoFRadius, _DoFFade));
}

void ApplyRipplePixelate(inout v2f i, audioLinkData ald){
    #if defined(_AUDIOLINK_ON)
        float audioLinkMultiplier = GetAudioLinkBand(ald, _AudioLinkBlurStrength, _AudioLinkBlurBand, _AudioLinkBlurMin, _AudioLinkBlurMax);
        _RippleGridStr *= audioLinkMultiplier;
        _PixelationStr *= audioLinkMultiplier;
    #endif
    if (_RippleGridStr > 0){
        _RippleGridStr *= i.blurF;
        i.uv.xy += EyeUVOffsetToScreenUV(sin(i.pos.xy) * _RippleGridStr/1000);
    }
    if (_PixelationStr > 0){
        _PixelationStr *= i.blurF;
        _PixelationStr = lerp(1e-08, 0.01, _PixelationStr);
        float2 blockSize = _PixelationStr * float2(_ScreenParams.y / _ScreenParams.x, 1);
        float2 eyeUV = ScreenUVToEyeUV(i.uv.xy);
        eyeUV = (floor(eyeUV / blockSize) + 0.5) * blockSize;
        i.uv.xy = EyeUVToScreenUV(eyeUV);
    }
}

void ApplyPixelBlur(v2f i, inout float3 blurCol, audioLinkData ald){
    #if defined(_AUDIOLINK_ON)
        float audioLinkMultiplier = GetAudioLinkBand(ald, _AudioLinkBlurStrength, _AudioLinkBlurBand, _AudioLinkBlurMin, _AudioLinkBlurMax);
        _BlurStr *= audioLinkMultiplier;
    #endif
    #if defined(_BLUR_Y_ON)
        float2 radius = float2(0, GetBlurRadiusScreen(_BlurStr * 0.033).y);
        bool vertical = true;
    #else
        float2 radius = GetBlurRadiusScreen(_BlurStr * 0.018);
        bool vertical = false;
    #endif
    #if defined(_DOF_ON)
        [branch]
        if (_BlurDepthAware == 1){
            float eyeDepth = depth * _ProjectionParams.z;
            float3 focusPos = lerp(i.cameraPos, i.objPos, _DoFP2O);
            BlurDepth blurDepth = InitBlurDepthFocus(wPos, eyeDepth, unity_CameraToWorld._m03_m13_m23, focusPos, _DoFRadius, _DoFFade, 0.02 * eyeDepth);
            blurDepth.depthST = float4(1, -_ProjectionParams.x, 0, 0.5 + 0.5 * _ProjectionParams.x);
            #if defined(_CHROMATIC_ABBERATION_ON)
                blurCol = BlurScreenspaceChromaticQuadCore(_MSFXGrab, sampler_MSFXGrab, i.uv.xy, radius, _PixelBlurSamples, i.pos.xy, vertical, true, _CameraDepthTexture, sampler_CameraDepthTexture, blurDepth);
            #else
                blurCol = BlurScreenspaceQuadCore(_MSFXGrab, sampler_MSFXGrab, i.uv.xy, radius, _PixelBlurSamples, i.pos.xy, vertical, true, _CameraDepthTexture, sampler_CameraDepthTexture, blurDepth);
            #endif
        }
        else
    #endif
    {
        #if defined(_CHROMATIC_ABBERATION_ON)
            blurCol = BlurScreenspaceChromaticQuadCore(_MSFXGrab, sampler_MSFXGrab, i.uv.xy, radius, _PixelBlurSamples, i.pos.xy, vertical, false, _MSFXGrab, sampler_MSFXGrab, InitBlurDepthSurface(1, 2, 1));
        #else
            blurCol = BlurScreenspaceQuadCore(_MSFXGrab, sampler_MSFXGrab, i.uv.xy, radius, _PixelBlurSamples, i.pos.xy, vertical, false, _MSFXGrab, sampler_MSFXGrab, InitBlurDepthSurface(1, 2, 1));
        #endif
    }
    ApplyCrush(blurCol, _CrushBlur);
}

void ApplyDitherBlur(inout v2f i, audioLinkData ald){
    #if defined(_BLUR_DITHER_ON) && !defined(_CHROMATIC_ABBERATION_ON)
        _BlurStr *= 0.01 * i.blurF;
        #if defined(_AUDIOLINK_ON)
            float audioLinkMultiplier = GetAudioLinkBand(ald, _AudioLinkBlurStrength, _AudioLinkBlurBand, _AudioLinkBlurMin, _AudioLinkBlurMax);
            _BlurStr *= audioLinkMultiplier;
        #endif
        float2 noise = GetNoiseRGB(i.uv, _BlurStr).rg;
        #if defined(_BLUR_Y_ON)
            noise.r = 0;
        #endif
        i.uv.xy += EyeUVOffsetToScreenUV(noise);
    #endif
}

void ApplyRGBDitherBlur(v2f i, inout float3 col, audioLinkData ald){
    _BlurStr *= 0.01;
    #if defined(_AUDIOLINK_ON)
        float audioLinkMultiplier = GetAudioLinkBand(ald, _AudioLinkBlurStrength, _AudioLinkBlurBand, _AudioLinkBlurMin, _AudioLinkBlurMax);
        _BlurStr *= audioLinkMultiplier;
    #endif
    float3 noise = GetNoiseRGB(i.uv, _BlurStr);
    #if defined(_BLUR_Y_ON)
        float2 redUV = float2(i.uv.x, i.uv.y+(noise.r*0.3333));
        float2 greenUV = float2(i.uv.x, i.uv.y+(noise.g*0.6666));
        float2 blueUV = float2(i.uv.x, i.uv.y+noise.b);
    #else
        float2 redUV = i.uv.xy + EyeUVOffsetToScreenUV(float2(noise.r, 0));
        float2 greenUV = float2(i.uv.x, i.uv.y+noise.g);
        float2 blueUV = i.uv.xy + EyeUVOffsetToScreenUV(noise.bb);
    #endif
    float red = MOCHIE_SAMPLE_TEX2D_SCREENSPACE(_MSFXGrab, redUV).r;
    float green = MOCHIE_SAMPLE_TEX2D_SCREENSPACE(_MSFXGrab, greenUV).g;
    float blue = MOCHIE_SAMPLE_TEX2D_SCREENSPACE(_MSFXGrab, blueUV).b;
    col = float3(red, green, blue);
}

float2 GetRadialBlurCenter(){
    #if defined(USING_STEREO_MATRICES)
        float3 forward = -(unity_StereoMatrixV[0]._m20_m21_m22 + unity_StereoMatrixV[1]._m20_m21_m22);
    #else
        float3 forward = -UNITY_MATRIX_V._m20_m21_m22;
    #endif
    float4 center = MOCHIE_GRAB_SCREEN_POS(mul(UNITY_MATRIX_VP, float4(forward, 0)));
    return center.xy / center.w;
}

void ApplyRadialBlur(v2f i, uint sampleCount, float radius, float str, inout float3 blurCol){
    float2 uv = i.uv.xy;
    float2 offset = GetRadialBlurCenter();
    uv -= offset;
    str *= 0.4;

    float2 eyeUV = uv;
    #if UNITY_SINGLE_PASS_STEREO
        eyeUV.x *= 2;
    #endif
    float dist = length(eyeUV)/radius;

    float stepScale = str * dist / sampleCount;
    for (uint j = 1; j < sampleCount; ++j) {
        float2 uvb = (uv*(1-j*stepScale))+offset;
        blurCol += MOCHIE_SAMPLE_TEX2D_SCREENSPACE(_MSFXGrab, uvb).rgb;
    }
    blurCol /= sampleCount;
}

void ApplyBlur(v2f i, inout float3 col, float3 blurCol, audioLinkData ald){
    _BlurStr *= i.blurF;
    #if defined(_BLUR_PIXEL_ON)
        ApplyPixelBlur(i, blurCol, ald);
    #elif defined(_BLUR_DITHER_ON) && defined(_CHROMATIC_ABBERATION_ON)
        ApplyRGBDitherBlur(i, blurCol, ald);
    #elif defined(_BLUR_RADIAL_ON)
        #if defined(_AUDIOLINK_ON)
            float audioLinkMultiplier = GetAudioLinkBand(ald, _AudioLinkBlurStrength, _AudioLinkBlurBand, _AudioLinkBlurMin, _AudioLinkBlurMax);
            _BlurStr *= audioLinkMultiplier;
        #endif
        ApplyRadialBlur(i, _BlurSamples, _BlurRadius, _BlurStr, blurCol);
    #endif
    col = lerp(col, blurCol, _BlurOpacity);
}

#endif
