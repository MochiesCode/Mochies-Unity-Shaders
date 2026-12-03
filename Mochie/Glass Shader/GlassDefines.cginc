#include "UnityCG.cginc"
#include "AutoLight.cginc"
#include "UnityPBSLighting.cginc"
#include "../Common/Sampling.cginc"
#include "../Common/Color.cginc"

#define AREALIT_ENABLED defined(_AREALIT_ON)
#define LTCGI_ENABLED defined(LTCGI)

#if AREALIT_ENABLED
    #include "Assets/AreaLit/Shader/Lighting.hlsl"
#endif
#define EPSILON 1.192092896e-07
#define GRABPASS_ENABLED defined(_GRABPASS_ON) && !defined(SHADER_API_MOBILE)
#define IS_OPAQUE !defined(_GRABPASS_ON) && !defined(_PREMULTIPLIED_ON)
#define SSR_ENABLED defined(_SSR_ON) && !defined(SHADER_API_MOBILE)

MOCHIE_DECLARE_TEX2D_SCREENSPACE(_GlassGrab);
float4 _GlassGrab_TexelSize;
sampler2D _RainSheet;
sampler2D _MainTex;
SamplerState sampler_trilinear_repeat_aniso8;
MOCHIE_DECLARE_TEX2D_NOSAMPLER(_RoughnessMap);
MOCHIE_DECLARE_TEX2D_NOSAMPLER(_OcclusionMap);
MOCHIE_DECLARE_TEX2D_NOSAMPLER(_MetallicMap);
sampler2D _NormalMap;
sampler2D _PackedMap;
sampler2D _RainMask;
sampler2D _DropletMask;
sampler2D _EmissionMap;
#if defined(_FILAMENT_ON)
    MOCHIE_DECLARE_TEX2D(_DFG);
    float4 _DFG_TexelSize;
#endif
float4 _EmissionMap_ST;
float4 _RainMask_ST;
float4 _RoughnessMap_ST;
float4 _OcclusionMap_ST;
float4 _MetallicMap_ST;
float4 _NormalMap_ST;
float4 _PackedMap_ST;
float4 _RainSheet_ST;
float4 _MainTex_ST;
float4 _BaseColorTint;
float4 _SpecularityTint;
float4 _GrabpassTint;
float4 _EmissionColor;
float _EmissionStrength;
float _EmissionParallaxDepth;
float _NormalStrength;
float _Roughness;
float _Metallic;
float _Occlusion;
float _PackedRoughnessStrength;
float _PackedMetallicStrength;
float _PackedOcclusionStrength;
int _RoughnessChannel;
int _MetallicChannel;
int _OcclusionChannel;
int _Workflow;
float _Rows, _Columns;
float _XScale, _YScale;
float _Strength, _Speed;
float _Refraction;
float _Blur;
float _BlurSamples, _BlurDepthAware;
float _RainMaskChannel;
float _RippleStrength;
float _RippleScale;
float _RippleSpeed;
float _DynamicDroplets;
float _RippleSize;
float _RippleDensity;
float _RainThreshold;
float _RainThresholdSize;
float _TexCoordSpace;
float _TexCoordSpaceSwizzle;
float _GlobalTexCoordScale;
float _RefractionIOR;
float _RefractVertexNormal;
float _GSAAToggle;
float _GSAAStrength;
float _SpecularStrength;
float _ReflectionStrength;
float _SSREdgeFade;
int _SSRSteps;
float _SSRStrength;
int _VRSSR;

int _LightmappedSpecularity;
int _IgnoreRealtimeGI;
float _BakeryLMSpecStrength;
float _LightmapDistortion;
float _IndirectStrength;
float _IndirectSaturation;

float4 _LTCGI_DiffuseColor;
float4 _LTCGI_SpecularColor;
float _LTCGIStrength;
float _LTCGIRoughness;

float _AreaLitStrength;
float _AreaLitRoughnessMult;
sampler2D _AreaLitMask;
float4 _AreaLitMask_ST;

float rainStrength;

MOCHIE_DECLARE_TEX2D_SCREENSPACE(_CameraDepthTexture);
float4 _CameraDepthTexture_TexelSize;

#if SSR_ENABLED
    MOCHIE_DECLARE_TEX2D_NOSAMPLER(_NoiseTexSSR);
    float4 _NoiseTexSSR_TexelSize;
#endif

struct appdata {
    float4 vertex : POSITION;
    float4 uv : TEXCOORD0;
    float4 uv1 : TEXCOORD1;
    float4 uv2 : TEXCOORD2;
    float3 normal : NORMAL;
    float4 tangent : TANGENT;
    UNITY_VERTEX_INPUT_INSTANCE_ID
};

struct v2f {
    float4 pos : SV_POSITION;
    float4 uv : TEXCOORD0;
    float4 uvGrab : TEXCOORD1;
    float3 worldPos : TEXCOORD2;
    float4 lightmapUV : TEXCOORD6;
    float3 tangentViewDir : TEXCOORD7;
    float3 normal : NORMAL;
    float4 tangent: TANGENT;
    #if defined(EDITOR_VISUALIZATION)
        float2 vizUV    : TEXCOORD18;
        float4 lightCoord   : TEXCOORD19;
    #endif
    UNITY_FOG_COORDS(10)
    UNITY_SHADOW_COORDS(11)
    UNITY_VERTEX_INPUT_INSTANCE_ID 
    UNITY_VERTEX_OUTPUT_STEREO
};

#include "../Common/Utilities.cginc"
#include "../Common/Rain.cginc"
#include "../Common/LightVolumesEditorVariants.cginc"
#include "../Common/LightVolumes.cginc"
#include "../Common/Blur.cginc"
#include "../Common/Parallax.cginc"
#if SSR_ENABLED
    #define SSR_GRAB_TEX _GlassGrab
    #define SSR_GRAB_TEXELSIZE _GlassGrab_TexelSize
    #include "../Common/SSR.cginc"
#endif
#include "GlassIndirect.cginc"
#include "GlassFunctions.cginc"