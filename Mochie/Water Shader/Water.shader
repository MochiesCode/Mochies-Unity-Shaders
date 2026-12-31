// By Mochie

Shader "Mochie/Water" {
    Properties {
        [HideInInspector]_MochieMaterialVersion("Material Version", Int) = 20100

        // Base
        _Color("Surface Tint", Color) = (1,1,1,1)
        _DepthTint("Depth Tint", Color) = (0.173,0.376,0.408,1)
        _Roughness("Roughness", Range(0,1)) = 0
        _MainTex("Base Color", 2D) = "white" {}
        _MainTexScroll("Scrolling", Vector) = (0,0.1,0,0)
        _BaseColorDistortionStrength("Distortion Strength", Float) = 0.1
        [ToggleUI]_BaseColorStochasticToggle("Stochastic Sampling", Int) = 0
        _RoughnessMap("Roughness Map", 2D) = "white" {}
        _Metallic("Metallic", Range(0,1)) = 0
        _MetallicMap("Metallic Map", 2D) = "white" {}
        [ToggleUI]_SpecularOcclusionToggle("Specular Occlusion", Int) = 0
        _SpecularOcclusionStrength("Specular Occlusion Strength", Range(0,1)) = 1
        _Opacity("Opacity", Range(0,1)) = 1
        _OpacityMask("Opacity Mask", 2D) = "white" {}
        _OpacityMaskScroll("Opacity Mask Scrolling", Vector) = (0,0,0,0)
        _DistortionStrength("Refraction Strength", Float) = 1
        [ToggleUI]_SnellsWindow("Snell's Window", Int) = 1
        _SnellsWindowBrightness("Window Brightness", Range(1,10)) = 1.78

        // Normal maps
        [Enum(Textures,0, Flipbook,1)]_NormalMapMode("Normal Map Mode", Int) = 0
        [NoScaleOffset]_NormalMapFlipbook("Normal Map Flipbook", 2DArray) = "" {}
        _NormalMapFlipbookScale("Flipbook Scale", Vector) = (3,3,0,0)
        _NormalMapFlipbookStrength("Flipbook Strength", Float) = 0.2
        _NormalMapFlipbookSpeed("Flipbook Speed", Float) = 8
        [HideInInspector][NoScaleOffset]_NormalMapFlipbookCaustics("Flipbook Caustics", 2DArray) = "" {}
        [HideInInspector]_NormalMapFlipbookCausticsData("Flipbook Caustics Data", Vector) = (0.438651621,8,8,16)
        [NoScaleOffset]_NormalMap0("Normal Map 1", 2D) = "bump" {}
        _NormalStr0("Strength", Float) = 0.3
        _NormalMapScale0("Scale", Vector) = (3,3,0,0)
        _NormalMapScroll0("Scrolling", Vector) = (0.1,0.1,0,0)
        [ToggleUI]_Normal0StochasticToggle("Stochastic Sampling", Int) = 0
        [NoScaleOffset]_NormalMap1("Normal Map 2", 2D) = "bump" {}
        _NormalStr1("Strength", Float) = 0.3
        _NormalMapScale1("Scale", Vector) = (4,4,0,0)
        _NormalMapScroll1("Scrolling", Vector) = (-0.1,0.1,0,0)
        [ToggleUI]_Normal1StochasticToggle("Stochastic Sampling", Int) = 0

        // Flow
        [ToggleUI]_FlowToggle("Flow", Int) = 0
        [NoScaleOffset]_FlowMap("Flow Map", 2D) = "linearGrey" {}
        [Enum(UV0,0, UV1,1, UV2,2, UV3,3)]_FlowMapUV("Flow Map UV Set", Int) = 0
        _FlowSpeed("Speed", Float) = 0.25
        _FlowStrength("Strength", Float) = 0.3
        _FlowMapScale("Scale", Vector) = (2,2,0,0)
        _BlendNoise("Blend Noise", 2D) = "white" {}
        _BlendNoiseScale("Blend Noise Scale", Vector) = (2,2,0,0)
        [Enum(Flowmap Alpha,0, Separate Texture,1)]_BlendNoiseSource("Blend Noise Source", Int) = 0
        [ToggleUI]_VisualizeFlowmap("Visualize Flowmap", Int) = 0
        [ToggleUI]_NormalFlowToggle("Normal Maps Flow", Int) = 1
        [ToggleUI]_BaseColorFlowToggle("Base Color Flow", Int) = 1
        [ToggleUI]_RoughnessFlowToggle("Roughness Flow", Int) = 1
        [ToggleUI]_MetallicFlowToggle("Metallic Flow", Int) = 1
        [ToggleUI]_FoamFlowToggle("Foam Flow", Int) = 1
        [ToggleUI]_EmissionFlowToggle("Emission Flow", Int) = 0

        // Foam
        [ToggleUI]_FoamToggle("Foam", Int) = 1
        [NoScaleOffset]_FoamTex("Foam Texture", 2D) = "white" {}
        _FoamTexScale("Scale", Vector) = (10,10,0,0)
        _FoamTexScroll("Scroll", Vector) = (0,0,0,0)
        _FoamThreshold("Threshold", Range(0,1)) = 0
        [NoScaleOffset]_FoamTex2("Lace Texture", 2D) = "black" {}
        _FoamTex2Scale("Lace Scale", Vector) = (3,3,0,0)
        _FoamThreshold2("Lace Threshold", Range(0,1)) = 0
        [HDR]_FoamColor("Color", Color) = (1,1,1,1)
        _FoamRoughness("Roughness", Range(0,1)) = 1
        _FoamSwayStrength("Sway Strength", Range(0,4)) = 1
        _FoamSwayThreshold("Sway Threshold", Range(0,10)) = 1
        _FoamNoiseTex("Noise Texture", 2D) = "white" {}
        _FoamNoiseTexScale("Scale", Vector) = (3,3,0,0)
        _FoamNoiseTexScroll("Scroll", Vector) = (0.1,0.1,0,0)
        _FoamNoiseTexStrength("Strength", Float) = 0.5
        [ToggleUI]_FoamNormalToggle("Foam Normals", Int) = 1
        _FoamNormalStrength("Foam Normal Strength", Float) = 1
        [ToggleUI]_EdgeFoamToggle("Edge Foam", Int) = 1
        _FoamPower("Power", Float) = 200
        _FoamEdgeStrength("Edge Strength", Float) = 1.5
        [ToggleUI]_CrestFoamToggle("Crest Foam", Int) = 1
        _CrestFoamThreshold("Crest Foam Threshold", Range(0,1)) = 0.185
        _CrestFoamStrength("Crest Foam Strength", Float) = 3
        [ToggleUI]_PlacedFoamToggle("Placed Foam", Int) = 0
        [Enum(Mask,0, Vertex Color,1)]_FoamMode("Placed Foam Source", Int) = 0
        [Enum(Red,0, Green,1, Blue,2, Alpha,3)]_FoamVertexColorChannel("Foam vertex color channel", Int) = 0
        _FoamStrength("Foam Strength", Float) = 1
        _FoamMap("Foam Map", 2D) = "black" {}
        [Enum(UV0,0, UV1,1, UV2,2, UV3,3)]_FoamMapUVSet("Foam Map UV Set", Int) = 0

        // Emission
        [ToggleUI]_EmissionToggle("Emission", Int) = 0
        _EmissionMap("Emission Map", 2D) = "white" {}
        [HDR]_EmissionColor("Emission Color", Color) = (1,1,1,1)
        _EmissionMapScroll("Emission Map Scroll", Vector) = (0,0,0,0)
        _EmissionDistortionStrength("Emission Distortion Strength", Float) = 0
        [ToggleUI]_AudioLink("Audio Link", Int) = 0
        [Enum(Bass,0, Low Mids,1, Upper Mids,2, Highs,3)]_AudioLinkBand("Audio Link Band", Int) = 0
        _AudioLinkStrength("Audio Link Strength", Float) = 1

        // Rain
        [ToggleUI]_RainToggle("Rain", Int) = 0
        _RippleScale("Ripple Scale", Float) = 24
        _RippleSpeed("Ripple Speed", Float) = 10
        _RippleStr("Ripple Strength", Float) = 1.4
        _RippleSize("Ripple Size", Range(2,10)) = 3.18
        _RippleDensity("Ripple Density", Float) = 4.71238898038
        _RippleMask("Ripple Mask", 2D) = "white" {}

        // Edge fade
        [ToggleUI]_EdgeFadeToggle("Edge Fade", Int) = 1
        _EdgeFadePower("Power", Float) = 300
        _EdgeFadeOffset("Offset", Float) = 1

        // Light Volumes
        [Toggle(_LIGHTVOLUMES_ON)]_LightVolumesToggle("Light Volumes", Int) = 0
        _LightVolumeStrength("Light Volume Strength", Range(0,1)) = 1
        [Enum(Off,0, Combined,1, Per Light,2)]_LightVolumeSpecularity("Light Volume Specularity", Int) = 0
        _LightVolumeSpecularityStrength("Light Volume Specularity Strength", Float) = 1
        _LightVolumeBias("Light Volume Bias", Float) = 0

        // AreaLit
        [ToggleUI]_AreaLitToggle("AreaLit", Int) = 0
        _AreaLitMask("Mask", 2D) = "white" {}
        _AreaLitStrength("Strength", Float) = 1
        _AreaLitRoughnessMult("Roughness Multiplier", Float) = 1
        [ToggleUI]_AreaLitSpecularOcclusion("Apply Specular Occlusion", Int) = 0
        [NoScaleOffset]_LightMesh("Light Mesh", 2D) = "black" {}
        [NoScaleOffset]_LightTex0("Light Texture 0", 2D) = "white" {}
        [NoScaleOffset]_LightTex1("Light Texture 1", 2D) = "black" {}
        [NoScaleOffset]_LightTex2("Light Texture 2", 2D) = "black" {}
        [NoScaleOffset]_LightTex3("Light Texture 3", 2DArray) = "black" {}
        [ToggleOff]_OpaqueLights("Opaque Lights", Float) = 1

        // LTCGI
        [ToggleUI]_LTCGI("LTCGI", Int) = 0
        _LTCGI_mat("LTC Mat", 2D) = "black" {}
        _LTCGI_amp("LTC Amp", 2D) = "black" {}
        _LTCGIStrength("LTCGI Strength", Float) = 1
        _LTCGIRoughness("LTCGI Roughness", Float) = 1
        [ToggleUI]_LTCGISpecularOcclusion("Apply Specular Occlusion", Int) = 0
        _LTCGI_SpecularColor("LTCGI Specular Color", Color) = (1,1,1,1)

        // Lightmaps
        [ToggleUI]_BicubicSampling("Bicubic Sampling", Int) = 1
        _LightmapDistortion("Distortion", Float) = 0.1
        _GodRaysLightmapThresholdMin("Sunlight Threshold Min", Float) = 0
        _GodRaysLightmapThresholdMax("Sunlight Threshold Max", Float) = 0.3
        _IndirectStrength("Indirect Strength", Float) = 1
        _IndirectSaturation("Indirect Saturation", Range(0,1)) = 1
        [Enum(None, 0, SH, 1, RNM, 2, MONOSH, 3)] _BakeryMode ("Bakery Mode", Int) = 0
        [ToggleUI]_AdditiveLightVolumesToggle("Additive Light Volumes", Int) = 1
        _AdditiveLightVolumeStrength("Additive Light Volume Strength", Float) = 1
        [ToggleUI]_BAKERY_LMSPEC("Lightmap Specular", Int) = 0
        _BakeryLMSpecStrength("Lightmap Specular Strength", Float) = 1
        _BakeryLMSpecRoughness("Lightmap Specular Roughness", Range(-1,1)) = 0

        // Waves
        [ToggleUI]_VertOffsetToggle("Waves", Int) = 0
        [ToggleUI]_WaveToggle0("Wave 1 Enable", Int) = 1
        [ToggleUI]_WaveToggle1("Wave 2 Enable", Int) = 1
        [ToggleUI]_WaveToggle2("Wave 3 Enable", Int) = 1
        [ToggleUI]_WaveToggle3("Wave 4 Enable", Int) = 1
        _WaveSpeedGlobal("Wave Global Speed", Float) = 3
        _WaveScaleGlobal("Wave Global Scale", Float) = 1.5
        _WaveStrengthGlobal("Wave Global Strength", Float) = 1
        _WaveDirectionGlobal("Wave Global Direction", Range(0,360)) = 0
        _WaveSpeed0("Wave 1 Speed", Float) = 1
        _WaveSpeed1("Wave 2 Speed", Float) = 1.1
        _WaveSpeed2("Wave 3 Speed", Float) = 1.2
        _WaveSpeed3("Wave 4 Speed", Float) = 0.5
        _WaveScale0("Wave 1 Scale", Float) = 4
        _WaveScale1("Wave 2 Scale", Float) = 2
        _WaveScale2("Wave 3 Scale", Float) = 1.5
        _WaveScale3("Wave 4 Scale", Float) = 2
        _WaveStrength0("Wave 1 Strength", Float) = 0.1
        _WaveStrength1("Wave 2 Strength", Float) = 0.1
        _WaveStrength2("Wave 3 Strength", Float) = 0.1
        _WaveStrength3("Wave 4 Strength", Float) = 0.1
        _WaveDirection0("Wave 1 Direction", Range(0,360)) = 0
        _WaveDirection1("Wave 2 Direction", Range(0,360)) = 335
        _WaveDirection2("Wave 3 Direction", Range(0,360)) = 13
        _WaveDirection3("Wave 4 Direction", Range(0,360)) = 350
        _WaveWarpStrength("Warp Strength", Float) = 1.5
        _WaveWarpScale("Warp Scale", Float) = 0.1
        _WaveWarpSpeed("Warp Speed", Float) = 0.1
        _EdgeCalm("Edge Calm", Range(0,10)) = 0
        _VertexOffsetMask("Wave Mask", 2D) = "white" {}
        [Enum(Red,0, Green,1, Blue,2, Alpha,3)]_VertexOffsetMaskChannel("Wave Mask Channel", Int) = 0
        _VertexOffsetMaskStrength("Wave Mask Strength", Range(0,1)) = 1
        [ToggleUI]_SubsurfaceToggle("Subsurface", Int) = 0
        _SubsurfaceStrength("Subsurface Strength", Range(0,1)) = 1
        _SubsurfaceThreshold("Subsurface Threshold", Range(0,1)) = 0.5
        [ToggleUI]_VertOffsetFlipbookToggle("Flipbook", Int) = 0
        [NoScaleOffset]_VertOffsetFlipbook("Wave Flipbook", 2DArray) = "" {}
        _VertOffsetFlipbookStrength("Wave Flipbook Strength", Float) = 0.2
        _VertOffsetFlipbookSpeed("Wave Flipbook Speed", Float) = 8
        [HideInInspector]_RestToUV0("Rest To UV 0", Vector) = (1,0,0,0)
        [HideInInspector]_RestToUV1("Rest To UV 1", Vector) = (0,1,0,0)

        // Wetness
        [ToggleUI]_WetnessToggle("Wetness", Int) = 0
        _WetnessMapSize("Wetness Map Size", Int) = 512
        _WetnessDryingTime("Drying Time", Float) = 7

        // Reflections and specular highlights
        [ToggleUI]_ReflectionsToggle("Reflections", Int) = 1
        [Enum(Environment,0, Cubemap,1, Mirror,2)]_Reflections("Source", Int) = 0
        _ReflStrength("Reflection Strength", Float) = 1
        _ReflTint("Reflection Tint", Color) = (1,1,1,1)
        [Toggle(_SCREENSPACE_REFLECTIONS_ON)]_SSR("Screenspace Reflections", Int) = 0
        _SSRStrength("SSR Strength", Float) = 1
        _EdgeFadeSSR("Edge Fade", Range(0,1)) = 0.1
        [IntRange]_SSRSteps("SSR Steps", Range(4,64)) = 20
        [ToggleUI]_VRSSR("Enable in VR", Int) = 1
        _ReflCube("Cubemap", CUBE) = "gray" {}
        _ReflCubeRotation("Rotation", Vector) = (0,0,0,0)
        [Enum(XY,0, XZ,1, YZ,2)]_MirrorNormalOffsetSwizzle("Swizzle", Int) = 1
        [HideInInspector]_NoiseTexSSR("SSR Noise Tex", 2D) = "black" {}
        [ToggleUI]_SpecularToggle("Specular Highlights", Int) = 1
        _SpecStrength("Specular Strength", Float) = 1
        _SpecTint("Specular Tint", Color) = (1,1,1,1)
        [ToggleUI]_LightDirToggle("Light Direction Override", Int) = 0
        _LightDir("Light Direction", Vector) = (0,0.75,1,0)

        // Fog and absorption
        [ToggleUI]_DepthEffectsToggle("Depth Effects", Int) = 1
        [ToggleUI]_FogToggle("Fog", Int) = 1
        _FogDistance("Fog Distance", Float) = 1
        _FogGradient("Fog Gradient", Range(0,1)) = 1
        [ToggleUI]_AbsorptionToggle("Absorption", Int) = 1
        _AbsorptionColor("Absorption Color", Color) = (0.35,0.8,0.85,1)
        _AbsorptionDistance("Absorption Distance", Float) = 5
        _AbsorptionDepth("Absorption Depth", Range(0,1)) = 0.5

        // Caustics
        [Toggle(_CAUSTICS_ON)]_CausticsToggle("Caustics", Int) = 1
        _CausticsOpacity("Caustics Strength", Float) = 1
        _CausticsIndirect("Caustics Indirect Strength", Range(0,1)) = 0
        _CausticsDisp("Caustics Dispersion", Float) = 0.5
        _CausticsSway("Caustics Wave Sway", Range(0,1)) = 1
        _CausticsColor("Caustics Color", Color) = (1,1,1,1)
        _NormalMapCaustics0("Caustics 1", 2DArray) = "gray" {}
        _NormalMapCaustics1("Caustics 2", 2DArray) = "gray" {}
        _NormalMapCausticsData0("Caustics Data 1", Vector) = (0.294162869, 8, 0, 0)
        _NormalMapCausticsData1("Caustics Data 2", Vector) = (0.399718, 8, 0, 0)

        // Underwater
        [ToggleUI]_UnderwaterToggle("Underwater", Int) = 1
        _FalloffDepth("Depth", Float) = 10
        [ToggleUI]_VolumetricLighting("Volumetric Lighting", Int) = 0
        _FogShade("Shade", Range(0,1)) = 0.75
        _FogSunGlow("Sun Glow", Float) = 0.5
        [ToggleUI]_DoFToggle("Depth of Field", Int) = 0
        [IntRange]_BlurSamples("Samples", Range(1,64)) = 16
        _BlurStr("Strength", Float) = 1.3
        _Radius("Vision Radius", Float) = 1
        _Fade("Fade", Float) = 1.25
        [ToggleUI]_BlurDepthAware("Depth Aware", Int) = 0
        [HideInInspector]_WaterlineStencilComp("Waterline Stencil Comparison", Int) = 3
        [HideInInspector]_UnderwaterStencilRef("Underwater Stencil Reference", Int) = 128
        [HideInInspector]_UnderwaterStencilMask("Underwater Stencil Read Mask", Int) = 160
        [HideInInspector]_WaterArea("Water Area", Vector) = (-1000000, -1000000, 1000000, 1000000)

        // Render settings
        [Enum(Opaque,0, Grabpass,2)]_TransparencyMode("Blending Mode", Int) = 2
        [Enum(Off,0, On,1)]_ZWrite("ZWrite", Int) = 0
        [HideInInspector]_SrcBlend("__src", Float) = 1
        [HideInInspector]_DstBlend("__dst", Float) = 0
        _FogContribution("Fog Contribution", Range(0,1)) = 1
        [Enum(UV,0, World,1)]_TexCoordSpace("Texture Coordinate Space", Int) = 1
        _GlobalTexCoordScaleUV("Global Scale (UV)", Float) = 1
        _GlobalTexCoordScaleWorld("Global Scale (World)", Float) = 0.1
        _QueueOffset("Render Queue Offset", Int) = 0
        [Enum(UnityEngine.Rendering.CullMode)]_CullMode("Cull", Int) = 0
        [Enum(Unity,0, VRChat,1, AudioLink,2)]_TimeSource("Time Source", Int) = 0
        [IntRange]_StencilRef("Stencil Reference", Range(1,255)) = 65
        [HideInInspector]_StencilWaterRef("Stencil Water Reference", Int) = 65
        [HideInInspector]_StencilCompFront("Stencil Comparison Front", Int) = 8
        [HideInInspector]_StencilCompBack("Stencil Comparison Back", Int) = 8
        [HideInInspector]_StencilWriteMask("Stencil Write Mask", Int) = 255

        [HideInInspector]_BakedSunDir("Baked Sun Direction", Vector) = (0,0,0,0)
        [HideInInspector]_WaterSHAr("Water Probes Red", Vector) = (0,0,0,0)
        [HideInInspector]_WaterSHAg("Water Probes Green", Vector) = (0,0,0,0)
        [HideInInspector]_WaterSHAb("Water Probes Blue", Vector) = (0,0,0,0)
        [HideInInspector]_FoamTexCore("Foam Texture Cores", Float) = 0
        [HideInInspector]_FoamTex2Core("Lace Texture Cores", Float) = 0
        // Water map
        _WaterMapSize("Water Map Size", Int) = 1024
        [HideInInspector][ToggleUI]_AutoRebake("Auto Bake", Int) = 0
        [HideInInspector][NoScaleOffset]_WaterMap("Water Map", 2DArray) = "" {}
        [HideInInspector]_WaterMapUV("Water Map UV", Vector) = (0,0,0,0)
        [HideInInspector]_WaterSunMapDir("Water Sun Map Direction", Vector) = (0,0,0,0)
        [HideInInspector]_WaterMapHeight("Water Map Height", Float) = 0
        [HideInInspector][NoScaleOffset]_WaterMapMoments("Water Map Moments", 2D) = "black" {}
        [HideInInspector]_WaterMapMomentsInfo("Water Map Moments Info", Vector) = (0,0,0,0)
        [HideInInspector][NoScaleOffset]_WaterMapShoreFix("Water Map Shore Fix", 2D) = "black" {}
        [HideInInspector]_WaterMapShoreFixUV("Water Map Shore Fix UV", Vector) = (0,0,0,0)
        [HideInInspector][NoScaleOffset]_WaterMapHeights("Water Map Heights", 2D) = "black" {}
        [HideInInspector]_WaterMapHeightsUV("Water Map Heights UV", Vector) = (0,0,0,0)
        [HideInInspector]_TANoiseTex("TA Noise Tex", 2D) = "gray" {}
        [HideInInspector][NoScaleOffset]_WaterAirlightTable("Water Airlight Table", 3D) = "" {}
    }

    SubShader {
        Tags {
            "Queue"="Transparent"
            "RenderType"="Transparent"
            "DisableBatching"="True"
            "PreviewType"="Plane"
            "IgnoreProjector"="True"
        }
        Cull [_CullMode]
        Stencil {
            Ref [_StencilWaterRef]
            ReadMask 128
            WriteMask [_StencilWriteMask]
            CompFront [_StencilCompFront]
            PassFront Replace
            FailFront Keep
            ZFailFront Keep
            CompBack [_StencilCompBack]
            PassBack Replace
            FailBack Keep
            ZFailBack Keep
        }

        Pass {
            Name "WATERLINE CLEAR"
            Tags {"LightMode"="ForwardBase"}
            ColorMask 0
            ZWrite Off
            ZTest Always
            Cull Off
            Stencil {
                Ref 0
                WriteMask 160
                Comp Always
                Pass Replace
            }
            CGPROGRAM
            #pragma vertex vertWaterlineClear
            #pragma fragment fragWaterline
            #pragma multi_compile_instancing
            #pragma target 5.0
            #define WATER_DEPTH_PASS
            #include "WaterDefines.cginc"
            #include "WaterVert.cginc"
            #include "WaterWaterline.cginc"
            ENDCG
        }

        Pass {
            Name "WATERLINE"
            Tags {"LightMode"="ForwardBase"}
            ColorMask 0
            ZWrite Off
            ZTest Always
            Cull Off
            Stencil {
                Ref 128
                WriteMask 128
                Comp Always
                Pass Replace
            }
            CGPROGRAM
            #pragma vertex vertWaterline
            #pragma geometry geomWaterline
            #pragma fragment fragWaterlinePrism
            #pragma shader_feature_local _ _TIME_VRCHAT_ON _TIME_AUDIOLINK_ON
            #pragma shader_feature_local _VERT_FLIPBOOK_ON
            #pragma multi_compile_instancing
            #pragma target 5.0
            #define WATER_DEPTH_PASS
            #include "WaterDefines.cginc"
            #include "WaterVert.cginc"
            #include "WaterWaterline.cginc"
            ENDCG
        }

        Pass {
            Name "CAUSTICS"
            Tags {"LightMode"="ForwardBase"}
            Blend DstColor SrcColor
            ZWrite Off
            // Only the top of the surface casts caustics from here, under water the underwater pass draws them
            Stencil {
                Ref [_StencilWaterRef]
                ReadMask 128
                CompFront [_StencilCompFront]
                PassFront Keep
                CompBack Never
            }
            CGPROGRAM
            #pragma vertex vertCaustics
            #pragma fragment fragCaustics
            #pragma shader_feature_local _CAUSTICS_ON
            #pragma shader_feature_local _ _OPAQUE_MODE_ON
            #pragma shader_feature_local _ _TIME_VRCHAT_ON _TIME_AUDIOLINK_ON
            #pragma shader_feature_local _VERT_FLIPBOOK_ON
            #pragma shader_feature_local _NORMALMAP_FLIPBOOK_ON
            #pragma multi_compile_instancing
            #pragma target 5.0
            #include "WaterDefines.cginc"
            #include "WaterVert.cginc"
            #include "WaterCausticsPass.cginc"
            ENDCG
        }

        Pass {
            Name "DEPTH PREPASS"
            Tags {"LightMode"="ForwardBase"}
            ColorMask 0
            ZWrite On
            // Marks where the surface is in front of the scene, so the underwater pass leaves those pixels to the surface
            Stencil {
                Ref 160
                ReadMask 128
                WriteMask 32
                CompFront [_StencilCompFront]
                PassFront Replace
                CompBack [_StencilCompBack]
                PassBack Replace
            }
            // The surface lands on exactly the same depth, so a constant step is enough. A slope-scaled one lets the far side of the
            // waves through at their silhouettes
            Offset 0, 1
            CGPROGRAM
            #pragma vertex vertDepth
            #pragma fragment fragDepth
            #pragma shader_feature_local _ _TIME_VRCHAT_ON _TIME_AUDIOLINK_ON
            #pragma shader_feature_local _VERT_FLIPBOOK_ON
            #pragma multi_compile_instancing
            #pragma target 5.0
            #define WATER_DEPTH_PASS
            #include "WaterDefines.cginc"
            #include "WaterVert.cginc"
            ENDCG
        }

        GrabPass {
            Tags {"LightMode"="GrabPass"}
        }

        Pass {
            Name "UNDERWATER"
            Tags {"LightMode"="ForwardBase"}
            ZWrite Off
            ZTest Always
            Cull Off
            Stencil {
                Ref [_UnderwaterStencilRef]
                ReadMask [_UnderwaterStencilMask]
                Comp Equal
            }
            CGPROGRAM
            #pragma vertex vertUnderwater
            #pragma fragment fragUnderwater
            #pragma shader_feature_local _CAUSTICS_ON
            #pragma shader_feature_local _LIGHTVOLUMES_ON
            #pragma shader_feature_local _ _TIME_VRCHAT_ON _TIME_AUDIOLINK_ON
            #pragma shader_feature_local _VERT_FLIPBOOK_ON
            #pragma shader_feature_local _NORMALMAP_FLIPBOOK_ON
            #pragma multi_compile_instancing
            #pragma target 5.0
            #define WATER_UNDERWATER_PASS
            #include "WaterDefines.cginc"
            #include "WaterVert.cginc"
            #include "WaterUnderwater.cginc"
            ENDCG
        }

        Pass {
            Tags {"LightMode"="ForwardBase"}
            Blend [_SrcBlend] [_DstBlend]
            ZWrite [_ZWrite]
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_fog
            #pragma shader_feature_local _ _OPAQUE_MODE_ON
            #pragma multi_compile _ LIGHTMAP_ON
            #pragma multi_compile _ DIRLIGHTMAP_COMBINED
            #pragma dynamic_branch _ SHADOWS_SCREEN
            #define WATER_SCREEN_SHADOWS
            #pragma shader_feature_local _ BAKERY_SH BAKERY_RNM BAKERY_MONOSH
            #pragma shader_feature_local _ _REFLECTIONS_MANUAL_ON _REFLECTIONS_MIRROR_ON
            #pragma shader_feature_local _SCREENSPACE_REFLECTIONS_ON
            #pragma shader_feature_local BAKERY_LMSPEC
            #pragma shader_feature_local LTCGI
            #pragma shader_feature_local _AREALIT_ON
            #pragma shader_feature_local _LIGHTVOLUMES_ON
            #pragma shader_feature_local _LIGHTVOLUMES_PERLIGHT_ON
            #pragma shader_feature_local _ _TIME_VRCHAT_ON _TIME_AUDIOLINK_ON
            #pragma shader_feature_local _VERT_FLIPBOOK_ON
            #pragma shader_feature_local _NORMALMAP_FLIPBOOK_ON
            #pragma multi_compile_instancing
            #pragma target 5.0
            #include "WaterDefines.cginc"
            #include "WaterVert.cginc"
            #include "WaterFrag.cginc"
            ENDCG
        }

        // After the surface, so its underside blurs too. The only Always pass, so it's only taken with Underwater and Depth of Field on
        GrabPass {
            Tags {"LightMode"="Always"}
            "_UnderwaterGrab"
        }

        Pass {
            Name "DEPTH OF FIELD"
            Tags {"LightMode"="ForwardBase"}
            ZWrite Off
            ZTest Always
            Cull Off
            Stencil {
                Ref 128
                ReadMask 128
                Comp [_WaterlineStencilComp]
            }
            CGPROGRAM
            #pragma vertex vertUnderwater
            #pragma fragment fragDepthOfField
            #pragma shader_feature_local _ _TIME_VRCHAT_ON _TIME_AUDIOLINK_ON
            #pragma shader_feature_local _VERT_FLIPBOOK_ON
            #pragma multi_compile_instancing
            #pragma target 5.0
            #define WATER_UNDERWATER_PASS
            #define WATER_DOF_PASS
            #include "WaterDefines.cginc"
            #include "WaterVert.cginc"
            #include "WaterUnderwater.cginc"
            ENDCG
        }

        Pass {
            Name "FORWARD ADD"
            Tags {"LightMode"="ForwardAdd"}
            Blend One One
            ZWrite Off
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment fragAdd
            #pragma multi_compile _ POINT_COOKIE DIRECTIONAL_COOKIE
            #pragma shader_feature_local _ _OPAQUE_MODE_ON
            #pragma multi_compile_fog
            #pragma shader_feature_local _ _TIME_VRCHAT_ON _TIME_AUDIOLINK_ON
            #pragma shader_feature_local _VERT_FLIPBOOK_ON
            #pragma shader_feature_local _NORMALMAP_FLIPBOOK_ON
            #pragma multi_compile_instancing
            #pragma target 5.0
            #include "WaterDefines.cginc"
            #include "WaterVert.cginc"
            #include "WaterFrag.cginc"
            ENDCG
        }

        Pass {
            Name "UNDERWATER ADD"
            Tags {"LightMode"="ForwardAdd"}
            Blend One One
            ZWrite Off
            ZTest Always
            Cull Off
            Stencil {
                Ref [_UnderwaterStencilRef]
                ReadMask [_UnderwaterStencilMask]
                Comp Equal
            }
            CGPROGRAM
            #pragma vertex vertUnderwater
            #pragma fragment fragUnderwaterAdd
            #pragma shader_feature_local _ _OPAQUE_MODE_ON
            #pragma shader_feature_local _ _TIME_VRCHAT_ON _TIME_AUDIOLINK_ON
            #pragma shader_feature_local _VERT_FLIPBOOK_ON
            #pragma multi_compile_instancing
            #pragma target 5.0
            #define WATER_UNDERWATER_PASS
            #include "WaterDefines.cginc"
            #include "WaterVert.cginc"
            #include "WaterUnderwater.cginc"
            ENDCG
        }

        Pass {
            Name "SHADOW CASTER"
            Tags {"LightMode"="ShadowCaster"}
            Stencil {
                Comp Always
            }
            CGPROGRAM
            #pragma vertex vertShadow
            #pragma fragment fragShadow
            #pragma multi_compile_shadowcaster
            #pragma shader_feature_local _ _TIME_VRCHAT_ON _TIME_AUDIOLINK_ON
            #pragma shader_feature_local _VERT_FLIPBOOK_ON
            #pragma multi_compile_instancing
            #pragma target 5.0
            #define WATER_DEPTH_PASS
            #define WATER_SHADOW_PASS
            #include "WaterDefines.cginc"
            #include "WaterVert.cginc"
            ENDCG
        }

        Pass {
            Name "META"
            Tags {"LightMode"="Meta"}
            Cull Off
            Stencil {
                Comp Always
            }
            CGPROGRAM
            #pragma vertex vertMeta
            #pragma fragment fragMeta
            #pragma shader_feature EDITOR_VISUALIZATION
            #pragma target 5.0
            #define WATER_META_PASS
            // Nothing here reads the normal maps, so their sampler can't be bound: an inline one stands in
            #define sampler_NormalMap0 sampler_linear_repeat
            #include "WaterDefines.cginc"
            #include "UnityMetaPass.cginc"
            #include "WaterVert.cginc"
            #include "WaterFrag.cginc"
            ENDCG
        }
    }
    CustomEditor "Mochie.WaterEditor"
}
