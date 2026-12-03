#ifndef PARTICLE_DEFINES_INCLUDED
#pragma exclude_renderers gles
#define PARTICLE_DEFINES_INCLUDED

#include "UnityStandardUtils.cginc"
#include "UnityPBSLighting.cginc"
#include "AutoLight.cginc"

#include "../Common/Utilities.cginc"
#include "../Common/Fog.cginc"
#include "../Common/Color.cginc"
#include "../Common/Sampling.cginc"
#include "../Common/AudioLink.cginc"
#include "../Common/LightVolumesEditorVariants.cginc"
#include "../Common/LightVolumes.cginc"

#if defined(SHADOWS_DEPTH) && !defined(SPOT)
    #define SHADOW_COORDS(idx1) unityShadowCoord2 _ShadowCoord : TEXCOORD##idx1;
#endif

#define IS_OPAQUE !defined(_ALPHABLEND_ON) && !defined(_ALPHAPREMULTIPLY_ON) && !defined(_ALPHA_ADD_ON) && !defined(_ALPHA_ADD_SOFT_ON) && !defined(_ALPHA_MUL_ON) && !defined(_ALPHA_MULX2_ON)
#define PBR_ENABLED (defined(_REFLECTIONS_ON) || defined(_SPECULAR_HIGHLIGHTS_ON))
#define SHADING_ENABLED (defined(_LIGHTING_ON) || defined(_LIGHTING_SIMPLE_ON))
#define SCREEN_DISTORTION_ENABLED (defined(_DISTORTION_ON) && !defined(SHADER_API_MOBILE))
#define SOFTENING_ENABLED (defined(_FADING_ON) && (defined(UNITY_PASS_FORWARDBASE) || defined(UNITY_PASS_FORWARDADD)) && !defined(SHADER_API_MOBILE))
#define EMPTY_ADD_PASS (defined(UNITY_PASS_FORWARDADD) && (!SHADING_ENABLED || defined(_ALPHA_MUL_ON) || defined(_ALPHA_MULX2_ON)))
#define WORLDPOS_ENABLED (SHADING_ENABLED || defined(_DISTORTION_ON) || PARTICLES_PRO_WORLDPOS)
#define NORMAL_ENABLED (defined(_LIGHTING_ON) || (defined(_LIGHTING_SIMPLE_ON) && defined(UNITY_PASS_FORWARDADD)) || defined(_DISTORTION_ON) || PARTICLES_PRO_NORMAL)

#include "ParticleHooks.cginc"

MOCHIE_DECLARE_TEX2D_SCREENSPACE(_CameraDepthTexture);
MOCHIE_DECLARE_TEX2D_SCREENSPACE(_ParticleGrab); float4 _ParticleGrab_TexelSize;
float4 _CameraDepthTexture_TexelSize;
sampler2D _MainTex;
float4 _MainTex_ST;
int _MainTexUVMode;
float2 _MainTexSpeed;
float _MainTexRotation;
float _MainTexPolarRotation;
float _MainTexPolarSpeed;
float _MainTexPolarRadius;

sampler2D _AlphaMask;
float4 _AlphaMask_ST;
int _AlphaMaskUVMode;
float2 _AlphaMaskSpeed;
float _AlphaMaskRotation;
float _AlphaMaskPolarRotation;
float _AlphaMaskPolarSpeed;
float _AlphaMaskPolarRadius;
int _AlphaMaskChannel;

sampler2D _NormalMapLighting;
float4 _NormalMapLighting_ST;
int _NormalMapLightingUVMode;
float2 _NormalMapLightingSpeed;
float _NormalMapLightingRotation;
float _NormalMapLightingPolarRotation;
float _NormalMapLightingPolarSpeed;
float _NormalMapLightingPolarRadius;
float _NormalMapLightingScale;

sampler2D _SecondTex;
float4 _SecondTex_ST;
int _SecondTexUVMode;
float2 _SecondTexSpeed;
float _SecondTexRotation;
float _SecondTexPolarRotation;
float _SecondTexPolarSpeed;
float _SecondTexPolarRadius;


sampler2D _MetallicMap;
float4 _MetallicMap_ST;
int _MetallicMapUVMode;
float2 _MetallicMapSpeed;
float _MetallicMapRotation;
float _MetallicMapPolarRotation;
float _MetallicMapPolarSpeed;
float _MetallicMapPolarRadius;
float _Metallic;

sampler2D _RoughnessMap;
float4 _RoughnessMap_ST;
int _RoughnessMapUVMode;
float2 _RoughnessMapSpeed;
float _RoughnessMapRotation;
float _RoughnessMapPolarRotation;
float _RoughnessMapPolarSpeed;
float _RoughnessMapPolarRadius;
float _Roughness;

sampler2D _OcclusionMap;
float4 _OcclusionMap_ST;
int _OcclusionMapUVMode;
float2 _OcclusionMapSpeed;
float _OcclusionMapRotation;
float _OcclusionMapPolarRotation;
float _OcclusionMapPolarSpeed;
float _OcclusionMapPolarRadius;
float _Occlusion;

sampler2D _PackedMap;
float4 _PackedMap_ST;
int _PackedMapUVMode;
float2 _PackedMapSpeed;
float _PackedMapRotation;
float _PackedMapPolarRotation;
float _PackedMapPolarSpeed;
float _PackedMapPolarRadius;
int _MetallicChannel;
int _RoughnessChannel;
int _OcclusionChannel;
float _PackedMetallicStrength;
float _PackedRoughnessStrength;
float _PackedOcclusionStrength;

#if defined(_FILAMENT_ON)
    MOCHIE_DECLARE_TEX2D(_DFG);
    float4 _DFG_TexelSize;
#endif
float _ReflectionStrength;
float _SpecularHighlightStrength;
int _SharpHighlights;
int _SharpHighlightSteps;
int _SphericalHarmonics;

sampler2D _NormalMap;
float4 _NormalMap_ST;
int _NormalMapUVMode;
float2 _NormalMapSpeed;
float _NormalMapRotation;
float _NormalMapPolarRotation;
float _NormalMapPolarSpeed;
float _NormalMapPolarRadius;

// Emission
int _Emission;
float4 _EmissionColor;
sampler2D _EmissionMap;
float4 _EmissionMap_ST;
int _EmissionMapUVMode;
float2 _EmissionMapSpeed;
float _EmissionMapRotation;
float _EmissionMapPolarRotation;
float _EmissionMapPolarSpeed;
float _EmissionMapPolarRadius;

// Base
float4 _Color;
float4 _SecondColor;

// Rendering
int _BlendMode;
int _IsCutout;
int _Softening;
int _FlipbookBlending;
int _AlphaSource;
int _TexBlendMode;
int _Filtering;
#if defined(_LIGHTING_SIMPLE_ON)
    int _Culling;
#endif

// Falloff
int _Falloff;
float _NearMinRange;
float _NearMaxRange;
float _MinRange;
float _MaxRange;

// Opacity / cutoff
float _Opacity;
float _Cutoff;
float _SoftenStr;

// Pulse
int _Pulse;
int _Waveform;
float _PulseStr;
float _PulseSpeed;

// Distortion
int _Distortion;
int _DistortMainTex;
int _MeshRefraction;
float _RefractionIOR;
float _DistortionStr;
float _DistortionBlend;
float2 _DistortionSpeed;

// Color manipulation
float _Hue;
float _Saturation;
float _Contrast;
float _HDR;
float _Brightness;
float _AutoShiftSpeed;
int _HueMode;
int _AutoShift;
int _MonoTint;

// AudioLink
float _AudioLink;
float _AudioLinkStrength;
float _AudioLinkRemapMin;
float _AudioLinkRemapMax;

float _AudioLinkFilterBand;
float _AudioLinkFilterStrength;
float _AudioLinkRemapFilterMin;
float _AudioLinkRemapFilterMax;

float _AudioLinkDistortionBand;
float _AudioLinkDistortionStrength;
float _AudioLinkRemapDistortionMin;
float _AudioLinkRemapDistortionMax;

float _AudioLinkOpacityBand;
float _AudioLinkOpacityStrength;
float _AudioLinkRemapOpacityMin;
float _AudioLinkRemapOpacityMax;

float _AudioLinkCutoutBand;
float _AudioLinkCutoutStrength;
float _AudioLinkRemapCutoutMin;
float _AudioLinkRemapCutoutMax;

float _AudioLinkEmissionBand;
float _AudioLinkEmissionStrength;
float _AudioLinkRemapEmissionMin;
float _AudioLinkRemapEmissionMax;

// Misc
float _NaNLmao;
static float3 specularTint;
static float fade;
static float2 panoUV;
static float globalAlpha;
static float falloff;
static float pulse;
static float3 offset;
static float cutoutAlpha;
static float faceSign = 1;

static float blendNeutral = 0;
static float blendWeight = 1;
static float coverage = 1;

struct appdata {
    float4 vertex : POSITION;
    float3 normal : NORMAL;
    float4 tangent : TANGENT;
    float4 color : COLOR;
    float4 uv : TEXCOORD0;
    float4 uv1 : TEXCOORD1;
    float4 uv2 : TEXCOORD2;
    float4 uv3 : TEXCOORD3;
    UNITY_VERTEX_INPUT_INSTANCE_ID
};

struct v2f {
    float4 pos : SV_POSITION;
    float4 uv0 : TEXCOORD0;
    float4 color : COLOR;
    #if defined(_FLIPBOOK_BLENDING)
        float animBlend : TEXCOORD1;
    #endif
    #if defined(_DISTORTION_ON)
        float4 uvGrab : TEXCOORD2;
    #endif
    #if defined(_FALLOFF_ON)
        float falloff : TEXCOORD3;
    #endif
    #if SOFTENING_ENABLED
        float4 projPos : TEXCOORD6;
    #endif
    #if defined(_PULSE_ON)
        float pulse : TEXCOORD7;
    #endif
    #if WORLDPOS_ENABLED
        float3 worldPos : TEXCOORD8;
    #endif
    #if NORMAL_ENABLED
        float3 normal : TEXCOORD9;
    #endif
    #if defined(_NORMALMAP_ON)
        float4 tangent : TEXCOORD10;
    #endif
    #if defined(UNITY_PASS_FORWARDBASE) && defined(_LIGHTING_ON)
        float vertexLights : TEXCOORD5;
    #endif
    #if defined(UNITY_PASS_FORWARDBASE) && defined(_LIGHTING_SIMPLE_ON)
        float3 ambientLight : TEXCOORD5;
        float3 mainLight : TEXCOORD11;
    #endif
    PARTICLES_PRO_V2F
    #if SHADING_ENABLED
        UNITY_SHADOW_COORDS(14)
    #endif
    MOCHIE_FOG_COORDS(15)
    UNITY_VERTEX_INPUT_INSTANCE_ID
    UNITY_VERTEX_OUTPUT_STEREO
};

struct LightingData {
    float3 reflectionCol;
    float3 specHighlightCol;
    float3 directCol;
    float3 indirectCol;
    float3 lightCol;
    float3 lightDir;
    float3 viewDir;
    float atten;
    float NdotL;
    float omr;
    float3 lightVolumeSpecularity;
    bool isRealtime;
};

struct InputData {
    float4 albedo;
    float4 diffuse;
    float3 normal;
    float3 vNormal;
    float roughness;
    float metallic;
    float occlusion;
};

struct audioLinkData {
    bool textureExists;
    float bass;
    float lowMid;
    float upperMid;
    float treble;
};

#define UNITY_PARTICLE_INSTANCE_DATA InstanceData
struct InstanceData {
    float3x4 transform;
    uint color;
    float animBlend;
    float animFrame;
    float3 center;
    float agePercent;
    float4 stableRandom;
};

struct ParticleUV {
    float2 uv;
    PARTICLES_PRO_UV
};

#if !defined(PARTICLES_PRO)
float4 SampleParticleTex(sampler2D tex, ParticleUV p){
    return tex2D(tex, p.uv);
}
#endif

#include "ParticleLighting.cginc"
#include "ParticleBRDF.cginc"
#if defined(PARTICLES_PRO)
    #include "Assets/Mochie Pro/Particle Shader/ParticleProFeatures.cginc"
#endif
#include "ParticleFunctions.cginc"
#include "UnityStandardParticleInstancing.cginc"

#endif // PS_DEFINES_INCLUDED