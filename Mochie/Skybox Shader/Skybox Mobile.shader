// By Mochie

Shader "Mochie/Skybox Mobile" {
    Properties {
        [HideInInspector]_MochieMaterialVersion("Material Version", Int) = 20100

        // Simple Settings
        [Enum(Simple,0, Advanced,1)]_SettingsMode("Settings", Int) = 0
        [HideInInspector]_SimpleReady("", Float) = 0
        [Enum(Low,0, Medium,1, High,2, Screenshot,3)]_SimpleQuality("Quality", Int) = 1
        _SimpleTime("Time of Day", Range(0,24)) = 16
        [IntRange]_SimpleDay("Day of Year", Range(1,366)) = 172
        [IntRange]_SimpleYear("Year", Range(1901,2099)) = 2026
        _SimpleLatitude("Latitude", Range(-90,90)) = 45
        _SimpleLongitude("Longitude", Range(-180,180)) = 0
        _SimpleUTCOffset("UTC Offset", Range(-12,14)) = 0
        _SimpleNorth("North", Range(0,360)) = 0
        [ToggleUI]_SimpleRealTime("Real Time", Int) = 0
        _SimpleTemperature("Temperature", Range(-30,45)) = 15
        _SimpleHumidity("Humidity", Range(0,100)) = 35
        _SimpleCloudCover("Cloud Cover", Range(0,100)) = 38
        _SimpleInstability("Instability", Range(0,1)) = 0.65
        _SimpleHighClouds("High Clouds", Range(0,1)) = 0.4
        _SimpleSecondLayer("Second Layer", Range(0,1)) = 0
        _SimpleDetail("Detail Strength", Range(0,2)) = 1
        _SimpleDensity("Density", Range(0.1,2)) = 1
        _SimpleVariation("Variation", Range(0,100)) = 0
        _SimpleWind("Wind", Range(0,40)) = 5
        _SimpleHaze("Haze", Range(0,1)) = 0.4
        [Enum(Ocean,0, Grass,1, Forest,2, Desert,3, Snow,4, City,5, Custom,6)]_SimpleGround("Ground Color", Int) = 0
        [HideInInspector]_SimpleMoonPhase("Moon Phase", Range(0,1)) = 0.5
        _SimpleLightPollution("Light Pollution", Range(1,9)) = 3

        // Shader Variant
        [Enum(Unity,0, VRChat,1, AudioLink,2)]_TimeSource("Time Source", Int) = 0
        [Enum(Locked In,0, Realtime,1)]_BuildMode("Build Mode", Int) = 0
        [Enum(Every Pixel,0, Sky Map,1)]_RenderMode("Rendering", Int) = 1
        [Enum(1K,1024, 2K,2048, 3K,3072, 4K,4096)]_SkyMapSize("Resolution", Int) = 2048
        [Enum(Slow,16, Normal,8, Fast,4, Fastest,2)]_SkyMapTiles("Update Speed", Int) = 8
        [NoScaleOffset]_SkyMap("Sky Map", 2D) = "black" {}
        [NoScaleOffset]_SkyMapRawDepth("Sky Map Raw Depth", 2D) = "black" {}
        [NoScaleOffset]_SkyMapDepth("Sky Map Depth", 2D) = "black" {}
        [NoScaleOffset]_SkyMapGuide("Sky Map Guide", 2D) = "black" {}
        [NoScaleOffset]_SkyMapState("Sky Map State", 2D) = "black" {}
        [NoScaleOffset]_MobileCubemap("Mobile Cubemap", CUBE) = "black" {}
        [Enum(Cubemap,0, Realtime,1)]_MobileMode("Render Mode", Int) = 0
        [Enum(None,0, ACES,1, AgX,2, Neutral,3, GT7,4)]_Tonemapping("Tonemapping", Int) = 0
        _Exposure("Exposure", Float) = 0.54
        _AutoExposure("Auto Exposure", Range(0,1)) = 0.5
        _Hue("Hue", Range(0,1)) = 0
        [Enum(HSV,0, Oklab,1)]_HueMode("Hue Mode", Int) = 0
        [ToggleUI]_AutoShift("Auto Hue Shift", Int) = 0
        _AutoShiftSpeed("Shift Speed", Float) = 0.25
        _Saturation("Saturation", Float) = 1
        _Brightness("Brightness", Float) = 1

        // Sun
        _SunAzimuth("Azimuth", Range(0,360)) = 60
        _SunElevation("Elevation", Range(-90,90)) = 35
        _SunTint("Tint", Color) = (1,1,1,1)
        _SunStrength("Brightness", Float) = 1
        _SunDiscSize("Disc Size", Range(0,10)) = 1
        _SunDiscStrength("Disc Brightness", Float) = 1

        // Atmosphere
        _Altitude("Altitude", Float) = 200
        _RayleighStrength("Air Density", Range(0,5)) = 1
        _MieStrength("Haze", Range(0,20)) = 1
        _MieAnisotropy("Haze Anisotropy", Range(0,0.95)) = 0.8
        _OzoneStrength("Ozone", Range(0,5)) = 1
        _MultiScatterStrength("Multiple Scattering", Range(0,2)) = 1
        _SkyTint("Tint", Color) = (1,1,1,1)
        _GroundColor("Ground Color", Color) = (0.22,0.24,0.25,1)
        _GroundOpacity("Ground Opacity", Range(0,1)) = 1
        _HorizonFade("Horizon Fade", Range(0,1)) = 0.1

        // Fog
        [ToggleUI]_FogToggle("Fog", Int) = 0
        [Enum(Custom,0, Scene Fog,1)]_FogColorSource("Color Source", Int) = 0
        _FogColor("Color", Color) = (1,1,1,1)
        _FogDensity("Density", Float) = 10
        _FogHeight("Height", Float) = 800
        _FogSunStrength("Sunlight", Float) = 0.5

        // Clouds
        [ToggleUI]_CloudsToggle("Clouds", Int) = 1
        [NoScaleOffset]_CloudMap("Cloud Map", 2D) = "gray" {}
        _CloudMapScale("Map Scale", Float) = 45
        _CloudOffset("Offset", Vector) = (0,0,0,0)
        _CloudCoverage("Coverage", Range(0,1)) = 0.4
        _CloudEdge("Edge", Float) = 1.4
        _CloudShapeStrength("Shape Strength", Float) = 0.5
        _CloudBillow("Billow", Float) = 0.5
        _CloudSharpness("Sharpness", Float) = 18
        _CloudBottomVariation("Bottom Variation", Range(0,1)) = 0.06
        _CloudBottomRoughness("Bottom Roughness", Range(0,1)) = 0.5
        _CloudBaseSpread("Base Spread", Float) = 200
        _CloudFractus("Fractus", Range(0,1)) = 0
        _Cloud2Coverage("Second Layer Coverage", Range(0,1)) = 0
        _Cloud2Bottom("Second Layer Bottom", Float) = 3200
        _Cloud2Top("Second Layer Top", Float) = 3800
        _Cloud2Type("Second Layer Type", Range(0,1)) = 0.35
        _Cloud2Speed("Second Layer Speed", Float) = 1.5
        _CloudType("Type", Range(0,1)) = 1
        _CloudBottom("Bottom", Float) = 1500
        _CloudTop("Top", Float) = 5500
        _CloudHeightVariation("Height Variation", Range(0,1)) = 0.6
        _CloudDensity("Density", Float) = 70
        _CloudShapeScale("Shape Scale", Float) = 10
        _CloudDetailScale("Detail Scale", Float) = 1.6
        _CloudDetailStrength("Detail Strength", Range(0,1)) = 0.2
        _CloudWindDirection("Wind Direction", Range(0,360)) = 45
        _CloudWindSpeed("Wind Speed", Float) = 10
        _WindTurn("Wind Turn", Float) = 6
        [IntRange]_CloudSteps("Steps", Range(32,384)) = 160
        _CloudMaxDistance("Max Distance", Float) = 80

        // Cloud Lighting
        _CloudSunStrength("Sunlight", Float) = 0.6
        _CloudAmbientStrength("Ambient", Float) = 1
        _CloudAmbientColor("Skylight Color", Color) = (1,1,1,1)
        _CloudShade("Ground Shade", Range(0,1)) = 0
        _CloudGroundBounce("Ground Bounce", Float) = 2
        _CloudPhaseForward("Forward Scattering", Range(0,0.99)) = 0.8
        _CloudPhaseBack("Back Scattering", Range(0,0.99)) = 0.3
        _CloudPhaseBlend("Phase Blend", Range(0,1)) = 0.35
        _CloudMultiScatter("Multiple Scattering", Range(0,1)) = 0.55
        _CloudAerialStrength("Aerial Perspective", Float) = 1

        // Cirrus
        [ToggleUI]_CirrusToggle("Cirrus", Int) = 1
        _CirrusAltitude("Altitude", Float) = 9000
        _CirrusScale("Scale", Float) = 50
        _CirrusRotation("Rotation", Range(0,360)) = 20
        _CirrusSpeed("Speed", Float) = 2
        _CirrusCoverage("Coverage", Range(0,1)) = 0.4
        _CirrusSoftness("Softness", Range(0,1)) = 0.6
        _CirrusFibers("Fibers", Range(0,1)) = 0.85
        _CirrusDensity("Density", Float) = 0.25
        _CirrusBrightness("Brightness", Float) = 0.7

        // Night
        _NightColor("Night Color", Color) = (0.06,0.075,0.115,1)
        _NightGroundColor("Night Ground Light", Color) = (0,0,0,1)

        // Moon
        [ToggleUI]_MoonToggle("Moon", Int) = 1
        [Enum(Opposite the Sun,0, Manual,1)]_MoonSource("Position", Int) = 0
        _MoonAzimuth("Azimuth", Range(0,360)) = 200
        _MoonElevation("Elevation", Range(-90,90)) = 40
        _MoonTint("Tint", Color) = (1,1,1,1)
        _MoonSize("Size", Float) = 2
        _MoonBrightness("Brightness", Float) = 2
        _MoonGlow("Glow", Float) = 1
        [Enum(From Sun,0, Manual,1)]_MoonPhaseSource("Phase", Int) = 0
        _MoonPhase("Phase Amount", Range(0,1)) = 0.5
        _MoonLightColor("Light Color", Color) = (0.75,0.85,1,1)
        _MoonLightStrength("Light Strength", Float) = 0.006

        // Stars
        [ToggleUI]_StarsToggle("Stars", Int) = 1
        _StarBrightness("Brightness", Float) = 1
        _StarDensity("Density", Range(0,1)) = 0.6
        _StarTwinkle("Twinkle", Range(0,1)) = 0.5
        _StarTilt("Pole Elevation", Range(-90,90)) = 45
        _StarAzimuth("Pole Azimuth", Range(0,360)) = 0
        _StarRotation("Rotation", Range(0,360)) = 0
        _StarSpeed("Speed", Float) = 0.01
        [HideInInspector]_StarPrecession("", Float) = 0.3632
        [HideInInspector]_SkyPlanet0("", Vector) = (0,0,1,99)
        [HideInInspector]_SkyPlanet1("", Vector) = (0,0,1,99)
        [HideInInspector]_SkyPlanet2("", Vector) = (0,0,1,99)
        [HideInInspector]_SkyPlanet3("", Vector) = (0,0,1,99)
        [HideInInspector]_SkyPlanet4("", Vector) = (0,0,1,99)
        [HideInInspector]_SkyPlanet5("", Vector) = (0,0,1,99)
        [HideInInspector]_SkyPlanet6("", Vector) = (0,0,1,99)
        [HideInInspector]_SkyPlanetEpoch("", Float) = -1
        _MilkyWayBrightness("Milky Way Brightness", Float) = 0.25

        [HideInInspector]_NaNLmao("", Float) = 0
        [HideInInspector]_SkyMapRestart("", Float) = 0
        [HideInInspector]_SkyMapPicture("", Float) = 0
        [HideInInspector][NoScaleOffset]_AtmosphereDepth("", 2D) = "black" {}
        [HideInInspector][NoScaleOffset]_AtmosphereMultiscatter("", 2D) = "black" {}
        [HideInInspector][NoScaleOffset]_MoonTex("", 2D) = "black" {}
        [HideInInspector][NoScaleOffset]_MilkyWayTex("", 2D) = "black" {}
        [HideInInspector][NoScaleOffset]_StarMap("", 2D) = "black" {}
        [HideInInspector][NoScaleOffset]_HighCloudTex("", 2D) = "black" {}
        [HideInInspector][NoScaleOffset]_CloudShapeTex("", 3D) = "white" {}
        [HideInInspector][NoScaleOffset]_CloudDetailTex("", 3D) = "white" {}
    }
    SubShader {
        Tags {
            "Queue"="Background"
            "RenderType"="Background"
            "PreviewType"="Skybox"
        }
        Cull Off
        ZWrite Off

        Pass {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma shader_feature_local _MOBILE_CUBEMAP_ON
            #pragma shader_feature_local _ _TIME_VRCHAT_ON _TIME_AUDIOLINK_ON
            #pragma target 5.0
            #define SKYBOX_MOBILE
            #include "SkyboxDefines.cginc"
            #include "SkyboxPass.cginc"
            ENDCG
        }
    }
    CustomEditor "Mochie.SkyboxEditor"
}
