#ifndef SCREENFX_DEFINES_INCLUDED
#define SCREENFX_DEFINES_INCLUDED

#include "UnityCG.cginc"
#include "../Common/Sampling.cginc"

#define MAIN_PASS defined(MAIN)
#define BLUR_ENABLED defined(_BLUR_PIXEL_ON) || defined(_BLUR_DITHER_ON) || defined(_BLUR_RADIAL_ON)

// Global
MOCHIE_DECLARE_TEX2D_SCREENSPACE(_MSFXGrab); float4 _MSFXGrab_TexelSize, _MSFXGrab_ST;
MOCHIE_DECLARE_TEX2D_SCREENSPACE(_CameraDepthTexture); float4 _CameraDepthTexture_TexelSize;

float SampleDepthTex(float2 uv){
    uv.y = _ProjectionParams.x * 0.5 + 0.5 - uv.y * _ProjectionParams.x;
    return MOCHIE_SAMPLE_TEX2D_SCREENSPACE(_CameraDepthTexture, uv);
}

int _BlendMode, _FalloffMode;
float _MinRange, _MaxRange;
float _Opacity;
float4 _BoxSize;
float4 _BoxOffset;
float _BlendDistance;

// Color Filtering
int _FilterModel, _AutoShift, _ColorUseGlobal, _NoiseUseGlobal, _ClampToggle, _HueMode;
float4 _Color;
float3 _RGB, _NoiseRGB;
float _FilterStrength, _Noise, _NoiseStrength;
float _ColorMinRange, _ColorMaxRange;
int _ColorFalloffMode;
float4 _ColorBoxSize, _ColorBoxOffset;
float _ColorBlendDistance;
float _Contrast, _HDR;
float _Invert, _InvertR, _InvertG, _InvertB, _Saturation;
float _Hue, _AutoShiftSpeed, _Brightness;
float _SaturationR, _SaturationG, _SaturationB;
float _ScanLine, _ScanLineThick, _ScanLineSpeed;
float _NoiseMinRange, _NoiseMaxRange;
int _NoiseFalloffMode;
float4 _NoiseBoxSize, _NoiseBoxOffset;
float _NoiseBlendDistance;
float _ClampMax;
float _MonoTint;

// Shake
int _ShakeModel, _ShakeUseGlobal;
sampler2D _ShakeNoiseTex;
float _ShakeMinRange, _ShakeMaxRange;
int _ShakeFalloffMode;
float4 _ShakeBoxSize, _ShakeBoxOffset;
float _ShakeBlendDistance;
float _Amplitude, _AmplitudeMult;
float _ShakeSpeedX, _ShakeSpeedY, _ShakeSpeedXY;

// Distortion
int _DistortionModel, _DistortionUseGlobal;
sampler2D _NormalMap; float4 _NormalMap_ST, _NormalMap_TexelSize;
float _DistortionMinRange, _DistortionMaxRange;
int _DistortionFalloffMode;
float4 _DistortionBoxSize, _DistortionBoxOffset;
float _DistortionBlendDistance;
float _DistortionStr, _DistortionSpeed;
float _DistortionRadius, _DistortionP2O, _DistortionFade;

// Blur
int _FocusPlayer, _BlurUseGlobal, _BlurY, _BlurSamples, _CrushBlur;
int _BlurModel, _RGBSplit, _DoF, _PixelBlurSamples;
float _BlurMinRange, _BlurMaxRange;
int _BlurFalloffMode;
float4 _BlurBoxSize, _BlurBoxOffset;
float _BlurBlendDistance;
float _BlurOpacity, _BlurStr;
float _DoFP2O, _DoFRadius, _DoFFade, _BlurDepthAware;
float _PixelationStr, _RippleGridStr;
float _BlurRadius;

// Audio Link
float _AudioLinkStrength;
float _AudioLinkMin, _AudioLinkMax;

int _AudioLinkFilteringBand;
float _AudioLinkFilteringStrength;
float _AudioLinkFilteringMin, _AudioLinkFilteringMax;

int _AudioLinkShakeBand;
float _AudioLinkShakeStrength;
float _AudioLinkShakeMin, _AudioLinkShakeMax;

int _AudioLinkDistortionBand;
float _AudioLinkDistortionStrength;
float _AudioLinkDistortionMin, _AudioLinkDistortionMax;

int _AudioLinkBlurBand;
float _AudioLinkBlurStrength;
float _AudioLinkBlurMin, _AudioLinkBlurMax;

int _AudioLinkNoiseBand;
float _AudioLinkNoiseStrength;
float _AudioLinkNoiseMin, _AudioLinkNoiseMax;

// outputs
static float3 wPos;
static float3 wNorm;
static float depth;

// VRC
int _MirrorRenderMode;
int _CameraRenderMode;
float _VRChatCameraMode;

#include "ScreenFXHooks.cginc"

struct audioLinkData {
    bool textureExists;
    float bass;
    float lowMid;
    float upperMid;
    float treble;
};

struct appdata {
    float4 vertex : POSITION;
    float4 uv : TEXCOORD0;
    UNITY_VERTEX_INPUT_INSTANCE_ID
};

struct v2f {
    float4 pos : SV_POSITION;
    float4 uv : TEXCOORD0;
    float3 cameraPos : TEXCOORD3;
    float3 objPos : TEXCOORD4;
    float objDist : TEXCOORD5;
    float3 raycast : TEXCOORD6;
    float pulseSpeed : TEXCOORD7;
    float globalF : TEXCOORD8;
    float colorF : TEXCOORD9;
    float shakeF: TEXCOORD10;
    float distortionF : TEXCOORD11;
    float blurF : TEXCOORD12;
    SCREENFX_PRO_V2F
    float noiseF : TEXCOORD23;
    float3 viewDir : TEXCOORD24;
    float3 worldPos : TEXCOORD25;
    SCREENFX_PRO_V2F_TRIPLANAR
    #if defined(_AUDIOLINK_ON)
        nointerpolation float4 audioLinkBands : TEXCOORD27;
    #endif
    UNITY_VERTEX_INPUT_INSTANCE_ID
    UNITY_VERTEX_OUTPUT_STEREO
};

#include "../Common/Utilities.cginc"
#include "../Common/Color.cginc"
#include "../Common/Blur.cginc"
#include "ScreenFXFunctions.cginc"
#if defined(SCREENFX_PRO)
    #include "Assets/Mochie Pro/ScreenFX Shader/ScreenFXProFeatures.cginc"
#endif
#include "ScreenFXPass.cginc"

#endif