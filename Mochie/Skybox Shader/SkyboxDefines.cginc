#ifndef SKYBOX_DEFINES_INCLUDED
#define SKYBOX_DEFINES_INCLUDED

#if defined(_DRAW_STATE) || defined(_DRAW_SKY) || defined(_DRAW_RAW_DEPTH) || defined(_DRAW_DEPTH)
    #define SKYBOX_CACHE
#endif

#include "UnityCG.cginc"
#include "../Common/Utilities.cginc"
#include "../Common/Color.cginc"

#define PLANET_RADIUS 6360.0
#define ATMOSPHERE_HEIGHT 100.0
#define ATMOSPHERE_RADIUS (PLANET_RADIUS + ATMOSPHERE_HEIGHT)
#define ATMOSPHERE_HORIZON 1132.2544

Texture2D _AtmosphereDepth, _AtmosphereMultiscatter;
Texture2D _CloudMap, _HighCloudTex, _MoonTex, _MilkyWayTex;
Texture2D<float4> _StarMap;
Texture3D _CloudShapeTex, _CloudDetailTex;
SamplerState sampler_linear_clamp;
SamplerState sampler_linear_repeat;
SamplerState sampler_linear_repeat_aniso8;

uint _SkyMapTiles;
float _SkyMapRestart, _SkyMapPicture;

// The time of day changes these in-game, so locked builds keep them
float _SunAzimuth, _SunElevation;
uint _MoonSource, _MoonPhaseSource;
float _MoonAzimuth, _MoonElevation;
float _StarRotation, _StarTilt, _StarAzimuth, _StarSpeed, _StarPrecession;
float4 _SkyPlanet0, _SkyPlanet1, _SkyPlanet2, _SkyPlanet3, _SkyPlanet4, _SkyPlanet5, _SkyPlanet6;

// Locked builds bake these in (SkyboxLock.cs). fxc warns about the code they turn off as it folds them
#if defined(SKYBOX_LOCKED)
    #pragma warning (disable : 4008 4122)
#endif
#if !defined(SKYBOX_LOCKED)
    uint _Tonemapping;
    float _Exposure, _AutoExposure, _Hue, _Saturation, _Brightness, _AutoShiftSpeed;
    uint _HueMode, _AutoShift;

    // Sun
    float3 _SunTint;
    float _SunStrength, _SunDiscSize, _SunDiscStrength;

    // Atmosphere
    float _Altitude;
    float _RayleighStrength, _MieStrength, _MieAnisotropy, _OzoneStrength, _MultiScatterStrength;
    float3 _SkyTint, _GroundColor;
    float _GroundOpacity, _HorizonFade;
    uint _FogToggle, _FogColorSource;
    float3 _FogColor;
    float _FogDensity, _FogHeight, _FogSunStrength;

    // Clouds
    uint _CloudsToggle;
    float _CloudMapScale;
    float2 _CloudOffset;
    float _CloudCoverage, _CloudType;
    float _CloudBottom, _CloudTop, _CloudHeightVariation;
    float _CloudEdge, _CloudShapeStrength, _CloudBillow, _CloudSharpness, _CloudBottomVariation, _CloudBottomRoughness;
    float _CloudBaseSpread, _CloudFractus, _Cloud2Coverage, _Cloud2Bottom, _Cloud2Top, _Cloud2Type;
    float _CloudDensity, _CloudShapeScale, _CloudDetailScale, _CloudDetailStrength;
    float _CloudWindDirection, _CloudWindSpeed, _WindTurn, _Cloud2Speed;
    uint _CloudSteps;
    float _CloudMaxDistance;
    float _CloudSunStrength, _CloudAmbientStrength, _CloudGroundBounce, _CloudShade;
    float3 _CloudAmbientColor;
    float _CloudPhaseForward, _CloudPhaseBack, _CloudPhaseBlend;
    float _CloudMultiScatter, _CloudAerialStrength;

    // Cirrus
    uint _CirrusToggle;
    float _CirrusAltitude, _CirrusScale, _CirrusRotation, _CirrusSpeed;
    float _CirrusCoverage, _CirrusSoftness, _CirrusFibers, _CirrusDensity, _CirrusBrightness;

    // Night
    float3 _NightColor, _NightGroundColor;
    uint _MoonToggle;
    float _MoonSize, _MoonBrightness, _MoonGlow, _MoonPhase;
    float3 _MoonTint, _MoonLightColor;
    float _MoonLightStrength;
    uint _StarsToggle;
    float _StarBrightness, _StarDensity, _StarTwinkle;
    float _MilkyWayBrightness;
#endif

#if defined(_MOBILE_CUBEMAP_ON)
    #define MOBILE_CUBEMAP
    TextureCube _MobileCubemap;
    SamplerState sampler_MobileCubemap;
#endif

#include "SkyboxHooks.cginc"

#if !defined(SKYBOX_CACHE) || defined(_DRAW_DEPTH)
    Texture2D _SkyMap;
    float4 _SkyMap_TexelSize;
#endif
#if defined(_DRAW_DEPTH)
    Texture2D _SkyMapRawDepth;
#elif !defined(SKYBOX_CACHE)
    Texture2D _SkyMapDepth, _SkyMapGuide;
#endif
#if !defined(_DRAW_STATE)
    Texture2D _SkyMapState;
#endif

struct appdata {
    float4 vertex : POSITION;
    UNITY_VERTEX_INPUT_INSTANCE_ID
};

struct v2f {
    float4 pos : SV_POSITION;
    float3 dir : TEXCOORD0;
    nointerpolation float4 sunDir : TEXCOORD1; // w exposure
    nointerpolation float4 moonDir : TEXCOORD2; // w stars
    nointerpolation float4 lightDir : TEXCOORD3; // w moon phase
    nointerpolation float3 sunColor : TEXCOORD4;
    nointerpolation float3 moonColor : TEXCOORD5;
    nointerpolation float3 lightColor : TEXCOORD6;
    nointerpolation float3 skyUp : TEXCOORD7;
    nointerpolation float3 skySide : TEXCOORD8;
    nointerpolation float3 groundLight : TEXCOORD9;
    nointerpolation float3 glow : TEXCOORD10;
    nointerpolation float3 nightColor : TEXCOORD11;
    #if defined(SKYBOX_MOBILE)
        float3 rayleigh : TEXCOORD12; // the air's light without its phase
        float3 mie : TEXCOORD13;
        float3 airLight : TEXCOORD14; // multiple scattering, the moon's air and the night
        float3 cirrusWeight : TEXCOORD15;
        float3 cirrusBehind : TEXCOORD16;
        float3 cloudAir : TEXCOORD17;
        float3 cloudExtinction : TEXCOORD18; // per kilometer
    #else
        nointerpolation float3 pictures : TEXCOORD12; // newer, older, fade
        nointerpolation float2 ages : TEXCOORD13; // newer, older, below 0 until all of it shows
    #endif
    SKYBOX_PRO_V2F
    UNITY_VERTEX_OUTPUT_STEREO
};

struct SkyLight {
    float3 color;
    float transmittance;
};

#include "SkyboxAtmosphere.cginc"
#include "SkyboxClouds.cginc"
#include "SkyboxCirrus.cginc"
#include "SkyboxCache.cginc"
#include "SkyboxSpace.cginc"
#include "SkyboxLighting.cginc"
#if defined(SKYBOX_PRO)
    #include "Assets/Mochie Pro/Skybox Shader/SkyboxProFeatures.cginc"
#endif
#include "SkyboxFunctions.cginc"
#if defined(SKYBOX_MOBILE)
    #include "SkyboxMobile.cginc"
#endif

#endif
