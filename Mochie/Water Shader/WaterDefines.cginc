#ifndef WATER_DEFINES_INCLUDED
#define WATER_DEFINES_INCLUDED

#if (defined(_TIME_VRCHAT_ON) || defined(_TIME_AUDIOLINK_ON)) && !defined(WATER_DEPTH_PASS)
    #define NETWORK_TIME_INTERPOLATED
#endif

#include "Packages/com.mochie.shaders/Common/Sampling.cginc"

MOCHIE_DECLARE_TEX2D_SCREENSPACE(_CameraDepthTexture);
float4 _CameraDepthTexture_TexelSize;
#define HAS_DEPTH_TEXTURE
#include "UnityCG.cginc"
#include "AutoLight.cginc"
#include "UnityPBSLighting.cginc"
#include "Packages/com.mochie.shaders/Common/Utilities.cginc"
#include "Packages/com.mochie.shaders/Common/Noise.cginc"
#include "Packages/com.mochie.shaders/Common/AudioLink.cginc"
#include "Packages/com.mochie.shaders/Common/Rain.cginc"
#if defined(_LIGHTVOLUMES_ON)
    #include "Packages/com.mochie.shaders/Common/LightVolumes.cginc"
#endif

#define WATER_IOR 1.333

// The grab and depth textures. Opaque water reads neither, and Water Mobile has neither: the water map gives it the water's
// thickness, and what's behind shows through its premultiplied blend
#if !defined(_OPAQUE_MODE_ON) && !defined(WATER_MOBILE)
    #define WATER_SCREEN_READS
#endif

// GLES only has 16 texture units, so on mobile Water Mobile's features that read textures are keywords
#if defined(WATER_MOBILE) && defined(SHADER_API_MOBILE)
    #define WATER_TEXTURE_KEYWORDS
#endif

// The add passes compile once for point, spot and directional lights, and tell them apart from the light itself. Cookies on
// point and directional lights keep their own variants on the surface, since their textures need them
#if defined(UNITY_PASS_FORWARDADD) && !defined(POINT_COOKIE) && !defined(DIRECTIONAL_COOKIE)
    #define WATER_RUNTIME_LIGHT_TYPE
#endif

// Fine derivatives need shader model 5, which Water Mobile doesn't ask for on PC. Its coarse ones are close enough there
#if defined(WATER_MOBILE)
    #define WATER_DDX_FINE(x) ddx(x)
    #define WATER_DDY_FINE(x) ddy(x)
#else
    #define WATER_DDX_FINE(x) ddx_fine(x)
    #define WATER_DDY_FINE(x) ddy_fine(x)
#endif

#include "WaterHooks.cginc"

MOCHIE_DECLARE_TEX2D_SCREENSPACE(_GrabTexture);
#if defined(_NORMALMAP_FLIPBOOK_ON)
    // The flipbook takes the normal maps' place, so the textures that borrow their sampler take the flipbook's
    MOCHIE_DECLARE_TEX2DARRAY(_NormalMapFlipbook);
    MOCHIE_DECLARE_TEX2D_NOSAMPLER(_NormalMap0);
    #define sampler_NormalMap0 sampler_NormalMapFlipbook
#else
    MOCHIE_DECLARE_TEX2D(_NormalMap0);
#endif
MOCHIE_DECLARE_TEX2D_NOSAMPLER(_NormalMap1);

float4 _Color;
float _Roughness;
MOCHIE_DECLARE_TEX2D_NOSAMPLER(_MainTex);
MOCHIE_DECLARE_TEX2D_NOSAMPLER(_RoughnessMap);
MOCHIE_DECLARE_TEX2D_NOSAMPLER(_MetallicMap);
MOCHIE_DECLARE_TEX2D_NOSAMPLER(_OpacityMask);
float4 _MainTex_ST, _MainTex_TexelSize;
float4 _RoughnessMap_ST, _RoughnessMap_TexelSize;
float4 _MetallicMap_ST, _MetallicMap_TexelSize;
float4 _OpacityMask_ST, _OpacityMask_TexelSize;
float2 _MainTexScroll, _OpacityMaskScroll;
float _BaseColorDistortionStrength, _Metallic, _Opacity;
float _DistortionStrength;
float _NormalStr0, _NormalStr1;
float2 _NormalMapScale0, _NormalMapScale1;
float2 _NormalMapScroll0, _NormalMapScroll1;
float _ReflectionsToggle, _ReflStrength;
float _SnellsWindow, _SnellsWindowBrightness;
float4 _ReflTint;
float _SpecStrength, _SpecularToggle;
float4 _SpecTint;
int _UnderwaterToggle;
float _DepthEffectsToggle, _FogToggle, _AbsorptionToggle;

// Underwater is one of the depth effects
bool IsUnderwaterOn(){
    #if defined(WATER_MOBILE)
        return false;
    #else
        return _UnderwaterToggle == 1 && _DepthEffectsToggle == 1;
    #endif
}
float _FalloffDepth;
float4 _WaterArea;

struct appdata {
    float4 vertex : POSITION;
    float2 uv : TEXCOORD0;
    float2 uv1 : TEXCOORD1;
    float2 uv2 : TEXCOORD2;
    float2 uv3 : TEXCOORD3;
    float4 color : COLOR;
    // w is 2 on the underwater mesh's marker cube, which only the underwater and waterline passes draw. There xyz is the corner
    // of a unit cube, and uv6.yzw the surface's center in object space
    float4 marker : TEXCOORD7;
    #if defined(WATER_UNDERWATER_PASS)
        float4 surfaceCenter : TEXCOORD6;
    #endif
    UNITY_VERTEX_INPUT_INSTANCE_ID
};


#if defined(WATER_DEPTH_PASS)
struct v2f {
    float4 pos : SV_POSITION;
    UNITY_VERTEX_OUTPUT_STEREO
};
#else
struct v2f {
    float4 pos : SV_POSITION;
    float3 worldPos : TEXCOORD0;
    float4 rest : TEXCOORD1;
    float4 uvGrab : TEXCOORD2;
    UNITY_FOG_COORDS(3)
    #if defined(NETWORK_TIME_INTERPOLATED)
        nointerpolation float networkTime : TEXCOORD4;
    #endif
    // What every pixel of the draw shares: the waves, the light (w: sunLit, sunShare, the sun disc's cos), absorption per meter
    // (w: the sun disc's sin) and the surface frame. Tessellated passes work them out per pixel instead, since every vertex
    // the tessellator makes would carry them
    #if !defined(WATER_DRAW_VALUES_PER_PIXEL)
        nointerpolation float4 wave0 : TEXCOORD5;
        nointerpolation float4 wave1 : TEXCOORD6;
        nointerpolation float4 wave2 : TEXCOORD7;
        nointerpolation float4 wave3 : TEXCOORD8;
        nointerpolation float4 lightSun : TEXCOORD9;
        nointerpolation float4 lightSky : TEXCOORD10;
        nointerpolation float4 lightDir : TEXCOORD11;
        nointerpolation float4 absorption : TEXCOORD12;
        nointerpolation float4 frame : TEXCOORD13;
    #endif
    // xy: the flow map's uv, zw: the foam map's
    float4 uvExtra : TEXCOORD14;
    // x: the foam from the vertex colors, y: the rest surface's world height
    float2 vertexValues : TEXCOORD15;
    #if defined(_REFLECTIONS_MIRROR_ON)
        float4 reflUV : TEXCOORD16;
    #endif
    #if defined(LIGHTMAP_ON)
        float2 lightmapUV : TEXCOORD17;
    #endif
    UNITY_VERTEX_INPUT_INSTANCE_ID
    UNITY_VERTEX_OUTPUT_STEREO
};
#endif

#include "WaterSurface.cginc"
#include "WaterLight.cginc"
#include "WaterLightmap.cginc"
#if defined(_SCREENSPACE_REFLECTIONS_ON) && !defined(WATER_DEPTH_PASS)
    float4 _GrabTexture_TexelSize;
    float4 _NoiseTexSSR_TexelSize;
    MOCHIE_DECLARE_TEX2D_NOSAMPLER(_NoiseTexSSR);
    int _SSRSteps;
    float _SSRStrength, _EdgeFadeSSR, _VRSSR;
    #define SSR_GRAB_TEX _GrabTexture
    #define SSR_GRAB_TEXELSIZE _GrabTexture_TexelSize
    #include "Packages/com.mochie.shaders/Common/SSR.cginc"
#endif
#include "WaterOptics.cginc"
#include "WaterScreen.cginc"
#include "WaterVisibility.cginc"
#include "WaterFloor.cginc"
#include "WaterCaustics.cginc"
#include "WaterLayers.cginc"
#include "WaterThirdParty.cginc"
#if defined(WATER_PRO)
    #include "Assets/Mochie Pro/Water Shader/WaterDecals.cginc"
    #include "Assets/Mochie Pro/Water Shader/WaterTessValues.cginc"
#endif

#if !defined(WATER_DEPTH_PASS) && !defined(WATER_DRAW_VALUES_PER_PIXEL)
GerstnerWaves GetDrawWaves(v2f i){
    GerstnerWaves w;
    w.wave[0] = i.wave0;
    w.wave[1] = i.wave1;
    w.wave[2] = i.wave2;
    w.wave[3] = i.wave3;
    return w;
}

WaterLight GetDrawLight(v2f i){
    WaterLight light;
    light.sun = i.lightSun.rgb;
    light.sky = i.lightSky.rgb;
    light.dir = i.lightDir.xyz;
    light.sunLit = i.lightSun.w;
    light.sunShare = i.lightSky.w;
    light.disc = float2(i.absorption.w, i.lightDir.w);
    return light;
}

float4 GetDrawFrame(v2f i){
    return i.frame;
}

float4 GetDrawAbsorption(v2f i){
    return i.absorption;
}
#endif

#endif // WATER_DEFINES_INCLUDED
