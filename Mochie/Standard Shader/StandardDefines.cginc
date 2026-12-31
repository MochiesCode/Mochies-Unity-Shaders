#ifndef STANDARD_DEFINES_INCLUDED
#define STANDARD_DEFINES_INCLUDED

// OpenGL ES allows 16 textures per stage, variants that would use more drop features in this order
#if defined(STANDARD_MOBILE) && defined(SHADER_API_GLES3) && defined(BASE_PASS)
    #if defined(_WORKFLOW_PACKED_ON)
        #define MOBILE_MAP_SAMPLERS 1
    #else
        #define MOBILE_MAP_SAMPLERS 3
    #endif
    #if !defined(LIGHTMAP_ON)
        #define MOBILE_LIGHTMAP_SAMPLERS 0
    #elif defined(BAKERY_SH) || defined(BAKERY_RNM)
        #define MOBILE_LIGHTMAP_SAMPLERS (4 + defined(SHADOWS_SHADOWMASK))
    #elif defined(DIRLIGHTMAP_COMBINED) || defined(BAKERY_MONOSH)
        #define MOBILE_LIGHTMAP_SAMPLERS (2 + defined(SHADOWS_SHADOWMASK))
    #else
        #define MOBILE_LIGHTMAP_SAMPLERS (1 + defined(SHADOWS_SHADOWMASK))
    #endif
    #define MOBILE_DETAIL_SAMPLERS (defined(_DETAIL_MAINTEX_ON) + defined(_DETAIL_NORMAL_ON) + (defined(_DETAIL_MAINTEX_ON) || defined(_DETAIL_NORMAL_ON)) * (2 - defined(MOBILE_NO_DETAIL_MASK)))
    #define MOBILE_LV_SAMPLERS (defined(_LIGHTVOLUMES_ON) * (4 - defined(VRCLV_DISABLE_CLUSTERING) - defined(VRCLV_DISABLE_SHADOWS) - defined(VRCLV_DISABLE_LIGHT_LUTS)))
    #define MOBILE_SAMPLERS (2 + MOBILE_MAP_SAMPLERS + defined(_NORMALMAP_ON) + defined(_EMISSION_ON) + MOBILE_DETAIL_SAMPLERS + defined(_REFLECTIONS_ON) * (1 + defined(UNITY_SPECCUBE_BLENDING)) + MOBILE_LV_SAMPLERS + MOBILE_LIGHTMAP_SAMPLERS + defined(SHADOWS_SCREEN) + 6 * defined(_AREALIT_ON) + 8 * defined(LTCGI))

    #if defined(_LIGHTVOLUMES_ON) && MOBILE_SAMPLERS > 16
        #define VRCLV_DISABLE_CLUSTERING
    #endif
    #if defined(_LIGHTVOLUMES_ON) && MOBILE_SAMPLERS > 16
        #define VRCLV_DISABLE_SHADOWS
    #endif
    #if (defined(_DETAIL_MAINTEX_ON) || defined(_DETAIL_NORMAL_ON)) && MOBILE_SAMPLERS > 16
        #define MOBILE_NO_DETAIL_MASK
    #endif
    #if defined(_REFLECTIONS_ON) && defined(UNITY_SPECCUBE_BLENDING) && MOBILE_SAMPLERS > 16
        #undef UNITY_SPECCUBE_BLENDING
    #endif
    #if defined(_LIGHTVOLUMES_ON) && MOBILE_SAMPLERS > 16
        #define VRCLV_DISABLE_LIGHT_LUTS
        #define VRCLV_DISABLE_POINT_COOKIES
        #define VRCLV_DISABLE_SPOT_COOKIES
        #define VRCLV_DISABLE_AREA_COOKIES
    #endif
    #if (defined(_DETAIL_MAINTEX_ON) || defined(_DETAIL_NORMAL_ON)) && MOBILE_SAMPLERS > 16
        #undef _DETAIL_MAINTEX_ON
        #undef _DETAIL_NORMAL_ON
    #endif
    #if defined(_AREALIT_ON) && MOBILE_SAMPLERS > 16
        #undef _AREALIT_ON
    #endif
    #if defined(LTCGI) && MOBILE_SAMPLERS > 16
        #undef LTCGI
    #endif
#endif

#include "UnityCG.cginc"
#include "UnityPBSLighting.cginc"
#include "AutoLight.cginc"
#include "../Common/Utilities.cginc"
#include "../Common/Rain.cginc"
#include "../Common/Color.cginc"
#include "../Common/Sampling.cginc"
#include "../Common/LightVolumesEditorVariants.cginc"
#include "../Common/LightVolumes.cginc"

#if defined(SHADOWCASTER_PASS) && defined(_PARALLAX_DEPTH_ON) && !defined(SHADER_API_MOBILE) && !(defined(SHADOWS_CUBE) && !defined(SHADOWS_CUBE_IN_DEPTH_TEX))
    #define _PARALLAX_ON
#endif

#if defined(_STOCHASTIC_ON)
    float _StochasticSharpness;
    #define PARALLAX_SAMPLE_HEIGHT(tex, samp, uv, lod) tex2DstochSharpLOD(tex, samp, uv, lod, _StochasticSharpness)
#endif
#if defined(_WETNESS_ON) && !defined(SHADER_API_MOBILE)
    static float parallaxFlatHeight;
    static float parallaxFlatten;
    #define PARALLAX_FILTER_HEIGHT(height) height = lerp(height, parallaxFlatHeight, parallaxFlatten);
#endif
#include "../Common/Parallax.cginc"

#define IS_OPAQUE !defined(_ALPHATEST_ON) && !defined(_ALPHADITHER_ON) && !defined(_ALPHABLEND_ON) && !defined(_ALPHAPREMULTIPLY_ON)
#define IS_TRANSPARENT defined(_ALPHATEST_ON) || defined(_ALPHADITHER_ON) || defined(_ALPHABLEND_ON) || defined(_ALPHAPREMULTIPLY_ON)
#define DETAIL_MASK_NEEDED defined(_DETAIL_MAINTEX_ON) || defined(_DETAIL_NORMAL_ON) || defined(_DETAIL_METALLIC_ON) || defined(_DETAIL_ROUGHNESS_ON) || defined(_DETAIL_OCCLUSION_ON) || defined(_WORKFLOW_DETAIL_PACKED_ON)
#define RAIN_ENABLED defined(_RAIN_DROPLETS_ON) || defined(_RAIN_RIPPLES_ON) || defined(_RAIN_AUTO_ON)
#define NEEDS_LIGHTMAP_UV defined(LIGHTMAP_ON) || defined(DYNAMICLIGHTMAP_ON) || defined(LTCGI) || defined(_AREALIT_ON)
#define SSR_ENABLED defined(_SSR_ON) && !defined(SHADER_API_MOBILE)
#define WETNESS_ENABLED defined(_WETNESS_ON) && !defined(SHADER_API_MOBILE)
#define REFLECTIONS_ENABLED (defined(BASE_PASS) && (!defined(STANDARD_MOBILE) || defined(_REFLECTIONS_ON)))
#define SPECULAR_HIGHLIGHTS_ENABLED (!defined(STANDARD_MOBILE) || defined(_SPECULAR_HIGHLIGHTS_ON))
#define NORMALMAP_ENABLED (!defined(STANDARD_MOBILE) || defined(_NORMALMAP_ON))
#define AUDIOLINK_ENABLED (!defined(STANDARD_MOBILE) || defined(_AUDIOLINK_ON))
#define AUDIOLINK_VERTEX (defined(_AUDIOLINK_ON) && defined(SHADER_API_MOBILE) && defined(BASE_PASS))
#define VERTEX_MANIPULATION_ENABLED (!defined(STANDARD_MOBILE) && (!defined(SHADER_API_MOBILE) || defined(_VERTEX_MANIPULATION_ON)))
#define AREALIT_ENABLED defined(_AREALIT_ON)
#define LTCGI_ENABLED defined(LTCGI)
#if defined(SHADOWS_DEPTH) && !defined(SPOT)
    #define SHADOW_COORDS(idx1) unityShadowCoord2 _ShadowCoord : TEXCOORD##idx1;
#endif

#define EPSILON 1.192092896e-07
#define GRAYSCALE float3(0.2125, 0.7154, 0.0721)

// Global stuff
Texture2D _DefaultSampler;
SamplerState sampler_DefaultSampler;
Texture2D _DefaultDetailSampler;
SamplerState sampler_DefaultDetailSampler;
Texture2D _DFG;
SamplerState sampler_DFG;
int _BlendMode;
int _AlphaSource;
int _MipMapRescaling;
int _SmoothnessToggle;
int _TriplanarCoordSpace;
int _ApplyHeightOffset;
float _Cutoff;
int _SoftenEdgeToggle;
float _SoftenEdge;
float _SoftenEdgeBias;
float _MipMapScale;
float _AlphaMaskOpacity;
float _ThisValueIsZero;
float4 _MirrorWrap;

// Base Texture Set
MOCHIE_DECLARE_TEX2D_NOSAMPLER(_MainTex);
MOCHIE_DECLARE_TEX2D_NOSAMPLER(_NormalMap);
MOCHIE_DECLARE_TEX2D_NOSAMPLER(_PackedMap);
MOCHIE_DECLARE_TEX2D_NOSAMPLER(_SpecGlossMap);
MOCHIE_DECLARE_TEX2D_NOSAMPLER(_MetallicMap);
MOCHIE_DECLARE_TEX2D_NOSAMPLER(_RoughnessMap);
MOCHIE_DECLARE_TEX2D_NOSAMPLER(_OcclusionMap);
MOCHIE_DECLARE_TEX2D_NOSAMPLER(_HeightMap);

float4 _MainTex_ST;
float4 _MainTex_TexelSize;
float4 _PackedMap_TexelSize;
float4 _HeightMap_TexelSize;
float2 _UVMainScroll;
float _UVMainRotation;
int _UVMainSet;
int _UVMainSwizzle;

half4 _Color;
float4 _SpecCol;
float4 _SpecTint;
half _MetallicStrength;
half _PackedMetallicStrength;
half _RoughnessStrength;
half _PackedRoughnessStrength;
half _OcclusionStrength;
half _PackedOcclusionStrength;
half _NormalStrength;
float _HeightStrength;
float _HeightOffset;
float _HeightSteps;
float _HeightRefineSteps;
float _MaxHeightSteps;
float _MinHeightSteps;
int _HeightFalloff;
float _HeightMinRange;
float _HeightMaxRange;

int _SampleNormal;
int _SampleMetallic;
int _SampleSpecular;
int _SampleOcclusion;
int _SampleRoughness;
int _SmoothnessSource;
int _MetallicChannel;
int _RoughnessChannel;
int _OcclusionChannel;
int _HeightChannel;
int _MetallicMultiplier;
int _RoughnessMultiplier;
int _OcclusionMultiplier;
int _HeightMultiplier;

// Emission
MOCHIE_DECLARE_TEX2D_NOSAMPLER(_EmissionMap);
float4 _EmissionMap_ST;
float2 _UVEmissionScroll;
float _UVEmissionRotation;
int _UVEmissionSet;
int _UVEmissionSwizzle;
int _EmissionPulseWave;
half4 _EmissionColor;
half _EmissionStrength;
float _EmissionPulseSpeed;
float _EmissionPulseStrength;

// Detail Texture Set
MOCHIE_DECLARE_TEX2D_NOSAMPLER(_DetailMainTex);
MOCHIE_DECLARE_TEX2D_NOSAMPLER(_DetailPackedMap);
MOCHIE_DECLARE_TEX2D_NOSAMPLER(_DetailMetallicMap);
MOCHIE_DECLARE_TEX2D_NOSAMPLER(_DetailRoughnessMap);
MOCHIE_DECLARE_TEX2D_NOSAMPLER(_DetailOcclusionMap);
MOCHIE_DECLARE_TEX2D_NOSAMPLER(_DetailNormalMap);

float4 _DetailMainTex_ST;
float2 _UVDetailScroll;
float _UVDetailRotation;
int _UVDetailSet;
int _UVDetailSwizzle;
int _DetailMaskMode;

half4 _DetailColor;
half _DetailMainTexStrength;
half _DetailMetallicStrength;
half _DetailRoughnessStrength;
half _DetailOcclusionStrength;
half _DetailNormalStrength;

int _DetailMetallicChannel;
int _DetailRoughnessChannel;
int _DetailOcclusionChannel;
int _DetailMainTexBlend;
int _DetailMetallicBlend;
int _DetailRoughnessBlend;
int _DetailOcclusionBlend;

// Independant Textures
MOCHIE_DECLARE_TEX2D_NOSAMPLER(_DetailMask);
float4 _DetailMask_ST;
float2 _UVDetailMaskScroll;
float _UVDetailMaskRotation;
int _UVDetailMaskSet;
int _UVDetailMaskSwizzle;
int _DetailMaskChannel;

MOCHIE_DECLARE_TEX2D_NOSAMPLER(_HeightMask);
float4 _HeightMask_ST;
float2 _UVHeightMaskScroll;
float _UVHeightMaskRotation;
int _UVHeightMaskSet;
int _UVHeightMaskSwizzle;
int _HeightMaskChannel;

MOCHIE_DECLARE_TEX2D_NOSAMPLER(_RainMask);
float4 _RainMask_ST;
float2 _UVRainMaskScroll;
float _UVRainMaskRotation;
int _UVRainMaskSet;
int _UVRainMaskSwizzle;
int _RainMaskChannel;

MOCHIE_DECLARE_TEX2D_NOSAMPLER(_EmissionMask);
float4 _EmissionMask_ST;
float2 _UVEmissionMaskScroll;
float _UVEmissionMaskRotation;
int _UVEmissionMaskSet;
int _UVEmissionMaskSwizzle;
int _EmissionMaskChannel;

MOCHIE_DECLARE_TEX2D_NOSAMPLER(_AlphaMask);
float4 _AlphaMask_TexelSize;
float4 _AlphaMask_ST;
float2 _UVAlphaMaskScroll;
float _UVAlphaMaskRotation;
int _UVAlphaMaskSet;
int _UVAlphaMaskSwizzle;
int _AlphaMaskChannel;

MOCHIE_DECLARE_TEX2D(_VertexMask);
float4 _VertexMask_ST;
float2 _UVVertexMaskScroll;
float _UVVertexMaskRotation;
int _UVVertexMaskSet;
int _VertexMaskChannel;

// Specularity
half _ReflectionStrength;
half _SpecularHighlightStrength;
half _FresnelStrength;
half _SpecularOcclusionStrength;
half _ContactHardening;
half _GSAAStrength;
int _ReflectionsToggle;
int _SpecularHighlightsToggle;
int _SpecularOcclusionToggle;
int _FresnelToggle;
int _IgnoreRealtimeGI;
int _GSAAToggle;
int _ShadingModel;

int _SSRToggle;
int _VRSSR;
MOCHIE_DECLARE_TEX2D_SCREENSPACE(_CameraDepthTexture);
MOCHIE_DECLARE_TEX2D_SCREENSPACE(_StandardGrab);
MOCHIE_DECLARE_TEX2D_NOSAMPLER(_NoiseTexSSR);
float4 _CameraDepthTexture_TexelSize;
float4 _StandardGrab_TexelSize;
float4 _NoiseTexSSR_TexelSize;
float _SSRStrength;
int _SSRSteps;
float _SSREdgeFade;

MOCHIE_DECLARE_TEX2D(_ReflectionTex0);
MOCHIE_DECLARE_TEX2D_NOSAMPLER(_ReflectionTex1);
int _MirrorReflectionsToggle;
half _MirrorReflectionStrength;

// Vertex Manipulation
MOCHIE_DECLARE_TEX2D(_WindNoiseTex);
float3 _VertexRotationStatic;
float3 _VertexRotationAnimated;
float3 _VertexOffset;
float3 _WindDirection;
float2 _WindScale0, _WindScale1, _WindScale2;
float2 _WindSpeed0, _WindSpeed1, _WindSpeed2;
float _WindContribution0, _WindContribution1, _WindContribution2;
float _WindSmoothness0, _WindSmoothness1, _WindSmoothness2;
float _WindStrength;
int _VertexManipulationToggle;
int _WindToggle;
int _WindMaskingMode;
int _WindSymmetry;
int _WindLayers;

// Subsurface Scattering
MOCHIE_DECLARE_TEX2D_NOSAMPLER(_ThicknessMap);
float4 _ThicknessMap_ST;
float3 _ScatterCol;
float _ThicknessMapPower;
float _ScatterAmbient;
float _ScatterIntensity;
float _ScatterPow;
float _ScatterDist;
float _ScatterShadow;
float _ScatterDirectionality;
float _WrappingFactor;
int _ScatterBaseColorTint;

// Filtering
MOCHIE_DECLARE_TEX2D_NOSAMPLER(_ColorGradingLUT);
float4 _ColorGradingLUT_TexelSize;
int _SampleCustomLUT;
int _Filtering;
int _HueMode;
int _MonoTint;
half _Saturation;
half _Hue;
half _Contrast;
half _Brightness;
uint _Tonemapping;
half _SaturationDet;
half _HueDet;
half _ContrastDet;
half _BrightnessDet;
half _SaturationEmiss;
half _HueEmiss;
half _ContrastEmiss;
half _BrightnessEmiss;
half _HuePost;
half _SaturationPost;
half _BrightnessPost;
half _ContrastPost;
float _ColorGradingLUTStrength;

// Rain
sampler2D _RainSheet;
sampler2D _DropletMask;
int _UVRainSet;
int _UVRippleSet;
float _UVRainRotation;
int _UVRainSwizzle;
float _UVRippleRotation;
int _UVRippleSwizzle;
float _RippleStrength;
float2 _RippleScale;
float _RippleSpeed;
float2 _RainScale;
float _RainColumns;
float _RainRows;
float _RainSpeed;
float _DynamicDroplets;
float _RainBias;
float _RippleSize;
float _RippleDensity;
float _RainThreshold;
float _RainThresholdSize;
float _RainStrength;
float _PuddleRippleStrength;
float _PuddleRippleSpeed;
float _PuddleRippleSize;
float _PuddleRippleDensity;

// Puddles
MOCHIE_DECLARE_TEX2D_NOSAMPLER(_PuddleTexture);
float4 _PuddleTexture_TexelSize;
float4 _PuddleTexture_ST;
float4 _PuddleTint;
int _PuddleToggle;
int _UVPuddleSet;
int _UVPuddleSwizzle;
int _PuddleUseHeightMap;
int _PuddleHeightBasedTint;
float2 _UVPuddleScroll;
float _UVPuddleRotation;
float _PuddleStrength;
float _PuddleMetallic;
float _PuddleOcclusionStrength;
float _PuddleHeightStrength;
float _PuddleThresholdMin;
float _PuddleThresholdMax;
float _RippleHorizonAdjustment;

#if defined(_WETNESS_ON) && !defined(SHADER_API_MOBILE)
    #include "../Common/Wetness.cginc"
    float _WetnessDarkening;
    float _WetnessRoughness;
    float _WetnessOcclusion;
    float _WetnessNormals;
    int _WetnessRoughnessToggle;
    int _WetnessOcclusionToggle;
    int _WetnessNormalsToggle;
#endif
float _RippleHorizonAdjustmentDistance;

// Render Settings
int _UnityFogToggle;
int _VertexBaseColor;
int _BAKERY_SHNONLINEAR;
int _FlipBackfaceNormals;
half _BakeryLMSpecStrength;
half _BakeryLMSpecRoughness;

// Debug Toggles
int _MaterialDebugMode;
int _DebugFlags;
int _DebugBaseColor;
int _DebugNormals;
int _DebugTangentSpaceNormals;
int _DebugVertexNormals;
int _DebugRoughness;
int _DebugMetallic;
int _DebugOcclusion;
int _DebugHeight;
int _DebugVertexColors;
int _DebugAtten;
int _DebugLighting;
int _DebugAlpha;
int _DebugReflections;
int _DebugSpecular;

static float4 defaultSampler;
static float4 defaultDetailSampler;
static float2 parallaxOffset;
static float finalSurfaceHeight;
#if defined(_PARALLAX_ON)
    static float4 parallaxDX;
    static float4 parallaxDY;
    #if defined(_EMISSION_ON)
        static float2 parallaxEmissionDX;
        static float2 parallaxEmissionDY;
    #endif
#endif
#if WETNESS_ENABLED
    static float3 wetness;
#endif
static float flipbookBase;
static float rainThreshold;
static float rainStrength;

// Outputs for triplanar stuff
static float3 worldVertexPos;
static float3 localVertexPos;
static float3 worldVertexNormal;
static float3 localVertexNormal;
static float localNormalSign = 1;

#if defined(_STOCHASTIC_ON)
    static StochasticSharpData primaryStochastic;
    #if defined(_EMISSION_ON)
        static StochasticSharpData emissionStochastic;
    #endif
#endif
#if defined(_STOCHASTIC_DETAIL_ON)
    float _DetailStochasticSharpness;
    static StochasticSharpData detailStochastic;
#endif

struct appdata {
    float4 vertex : POSITION;
    float3 normal : NORMAL;
    float4 tangent : TANGENT;
    float4 color : COLOR;
    float2 uv0 : TEXCOORD0;
    float2 uv1 : TEXCOORD1;
    float2 uv2 : TEXCOORD2;
    float2 uv3 : TEXCOORD3;
    float2 uv4 : TEXCOORD4;
    #if VERTEX_MANIPULATION_ENABLED
        float4 batchingData : TEXCOORD7;
    #endif
    UNITY_VERTEX_INPUT_INSTANCE_ID
};

struct v2f {
    #if defined(SHADOWCASTER_PASS)
        V2F_SHADOW_CASTER_NOPOS
    #endif
    PARALLAX_DEPTH_POSITION float4 pos : SV_POSITION;
    // Without centroid, MSAA shades edge-on surfaces outside their triangles and they sparkle
    centroid float3 normal : NORMAL;
    centroid float4 tangent : TANGENT;
    centroid float4 color : COLOR;
    centroid float4 uv0 : TEXCOORD0;
    centroid float4 uv1 : TEXCOORD1;
    centroid float4 uv2 : TEXCOORD2;
    centroid float4 uv3 : TEXCOORD3;
    centroid float4 uv4 : TEXCOORD4;
    centroid float4 uv5 : TEXCOORD5;
    centroid float4 lightmapUV : TEXCOORD6;
    centroid float3 worldPos : TEXCOORD7;
    centroid float3 localPos : TEXCOORD8;
    centroid float3 localNorm : TEXCOORD9;
    #if defined(_MATERIAL_DEBUG_ON)
        float3 wind : TEXCOORD12;
    #endif
    #if defined(_EMISSION_ON)
        centroid float2 emissionUV : TEXCOORD13;
    #endif
    #if AUDIOLINK_VERTEX
        float audioLinkEmission : TEXCOORD10;
    #endif
    #if defined(META_PASS)
        #if defined(EDITOR_VISUALIZATION)
            float2 vizUV    : TEXCOORD10;
            float4 lightCoord   : TEXCOORD11;
        #endif
    #else 
        UNITY_SHADOW_COORDS(14)
        UNITY_FOG_COORDS(15)
    #endif
    UNITY_VERTEX_INPUT_INSTANCE_ID
    UNITY_VERTEX_OUTPUT_STEREO
};

struct LightingData {
    half3 reflectionCol;
    half3 specHighlightCol;
    half3 directCol;
    half3 indirectCol;
    half3 subsurfaceCol;
    half3 vLightCol;
    half3 lightCol;
    float3 lightDir;
    half3 specularTint;
    half3 reflAdjust;
    float3 viewDir;
    float2 screenUV;
    half atten;
    float NdotL;
    half omr;
    half3 highlightLightCol;
    half3 lmSpec;
    half3 specularOcclusion;
    half3 areaLitSpecularity;
    half3 areaLitDiffuse;
    half3 ltcgiSpecularity;
    half3 ltcgiDiffuse;
    half3 lightVolumeSpecularity;
    bool isRealtime;
};

struct InputData {
    half4 baseColor;
    half4 diffuse;
    float3 normal;
    half3 tsNormal;
    float3 vNormal;
    half4 roughness;
    half4 metallic;
    half4 occlusion;
    half4 height;
    half4 emission;
    half4 packedMap;
    half4 specular;
    half rainFlipbook;
    half puddleMask;
    half facingAngle;
    half alpha;
    bool isFrontFace;
};

#include "StandardRain.cginc"
#include "StandardThirdParty.cginc"
#include "StandardInput.cginc"
#include "StandardBakery.cginc"
#include "StandardLighting.cginc"
#define SSR_GRAB_TEX _StandardGrab
#define SSR_GRAB_TEXELSIZE _StandardGrab_TexelSize
#include "../Common/SSR.cginc"
#include "StandardBRDF.cginc"
#if !defined(STANDARD_MOBILE) && (!defined(SHADER_API_MOBILE) || defined(_VERTEX_MANIPULATION_ON))
    #include "StandardVertManip.cginc"
#endif
#include "StandardVert.cginc"
#if defined(META_PASS)
    #include "StandardMeta.cginc"
#elif defined(SHADOWCASTER_PASS)
    #include "StandardShadow.cginc"
#else
    #include "StandardFrag.cginc"
#endif

#endif