// By Mochie
// https://github.com/MochiesCode/Mochies-Unity-Shaders

Shader "Mochie/Standard" {
    Properties {
        [HideInInspector]_MochieMaterialVersion("Material Version", Int) = 20100
          
        // Variant
        [Enum(Opaque,0, Cutout,1, Dithered,4, Fade,2, Transparent,3)]_BlendMode("Blending Mode", Int) = 0
        [Enum(Unity,0, VRChat,1, AudioLink,2)]_TimeSource("Time Source", Int) = 0
        [Enum(Base Color Alpha,0, Alpha Mask,1, Vertex Color Alpha,2)]_AlphaSource("Alpha Source", Int) = 0
        [Enum(Off,0, On,1)]_MipMapRescaling("Mip Map Rescaling", Int) = 1
        _Cutoff("Alpha Cutoff", Range(0,1)) = 0.5
        [ToggleUI]_SoftenEdgeToggle("Soften Edge", Int) = 0
        _SoftenEdge("Soften Edge", Range(0,1)) = 0.1
        _SoftenEdgeBias("Soften Edge Bias", Range(0,1)) = 0
        _MipMapScale("Mip Map Scale", Float) = 0.25
        [Enum(Off,0, On,1)]_SmoothnessToggle("Use Smoothness", Int) = 0
        [Enum(Local,0, World,1)]_TriplanarCoordSpace("Triplanar Coordinate Space", Int) = 0

        // Primary Textures
        [Enum(Metallic,0, Packed Metallic,1, Specular,2)]_PrimaryWorkflow("Primary Workflow", Int) = 0
        [Enum(Default,0, Stochastic,1, Supersampling,2, Triplanar,3)]_PrimarySampleMode("Primary Sampling Mode", Int) = 0
        _StochasticSharpness("Stochastic Sharpness", Range(0,1)) = 0
        _MainTex("Base Color", 2D) = "white" {}
        _Color("Color", Color) = (1,1,1,1)
        _NormalMap("Normal Map", 2D) = "bump" {}
        _NormalStrength("Normal Strength", Range(0,1)) = 1
        _SampleNormal("Sample Normal Map", Int) = 1
        _SampleSpecular("Sample Specular Map", Int) = 0
        _SpecGlossMap("Specular Map", 2D) = "white" {}
        _SpecCol("Specular Color", Color) = (0.2,0.2,0.2,1)
        _SpecTint("Specular Tint", Color) = (1,1,1,1)
        _SampleMetallic("Sample Metallic Map", Int) = 0
        _MetallicMap("Metallic Map", 2D) = "white" {}
        _MetallicStrength("Metallic Strength", Range(0,1)) = 0
        _SampleRoughness("Sample Roughness Map", Int) = 0
        _RoughnessMap("Roughness Map", 2D) = "white" {}
        _RoughnessStrength("Roughness Strength", Range(0,1)) = 1
        _SampleOcclusion("Sample Occlusion Map", Int) = 0
        _OcclusionMap("Occlusion Map", 2D) = "white" {}
        _OcclusionStrength("Occlusion Strength", Range(0,1)) = 1
        _HeightMap("Height Map", 2D) = "black" {}
        _HeightStrength("Height Strength", Range(0,0.2)) = 0.02
        _HeightOffset("Height Offset", Range(-1, 1)) = 0
        [IntRange]_HeightSteps("Height Steps", Range(1,16)) = 8
        [IntRange]_HeightRefineSteps("Height Refinement Steps", Range(0,8)) = 4
        [IntRange]_MaxHeightSteps("Max Height Steps", Range(16,64)) = 16
        [IntRange]_MinHeightSteps("Min Height Steps", Range(8, 16)) = 8
        [ToggleUI]_HeightFalloff("Height Falloff", Int) = 0
        _HeightMinRange("Min Range", Float) = 25
        _HeightMaxRange("Max Range", Float) = 50
        [ToggleUI]_WriteDepth("Write Depth", Int) = 0

        _PackedMap("Packed Map", 2D) = "white" {}
        [Enum(Off,0, On,1)]_PackedHeight("Packed Height", Int) = 0
        [Enum(Roughness Map,0, Specular Alpha,1)]_SmoothnessSource("Smoothness Source", Int) = 0
        _PackedRoughnessStrength("Packed Roughness Strength", Range(0,1)) = 1
        _PackedMetallicStrength("Packed Metallic Strength", Range(0,1)) = 1
        _PackedOcclusionStrength("Packed Occlusion Strength", Range(0,1)) = 1
        [Enum(Red,0, Green,1, Blue,2, Alpha,3)]_RoughnessChannel("Roughness Channel", Int) = 1
        [Enum(Red,0, Green,1, Blue,2, Alpha,3)]_MetallicChannel("Metallic Channel", Int) = 2
        [Enum(Red,0, Green,1, Blue,2, Alpha,3)]_OcclusionChannel("Occlusion Channel", Int) = 0
        [Enum(Red,0, Green,1, Blue,2, Alpha,3)]_HeightChannel("Height Channel", Int) = 3

        [Enum(UV0,0, UV1,1, UV2,2, UV3,3, UV4,4, World,5, Local,6)]_UVMainSet("UV Set for primary textures", Int) = 0
        [Enum(XY,0, XZ,1, YZ,2)]_UVMainSwizzle("Swizzle", Int) = 0
        _UVMainScroll("Scroll Speed", Vector) = (0,0,0,0)
        _UVMainRotation("Rotation", Float) = 0

        // Emission/Audiolink
        _EmissionMap("Emission Map", 2D) = "white" {}
        _EmissionStrength("Emission Strength", Float) = 1
        [HDR]_EmissionColor("Emission Color", Color) = (0,0,0)
        [Enum(UV0,0, UV1,1, UV2,2, UV3,3, UV4,4, World,5, Local,6)]_UVEmissionSet("UV Set for emission map", Int) = 0
        [Enum(XY,0, XZ,1, YZ,2)]_UVEmissionSwizzle("Swizzle", Int) = 0
        _UVEmissionScroll("Scroll Speed", Vector) = (0,0,0,0)
        _UVEmissionRotation("Rotation", Float) = 0
        [Enum(Off,0, Sin,1, Square,2, Triangle,3, Saw,4, Reverse Saw,5)]_EmissionPulseWave("Pulse", Int) = 0
        _EmissionPulseSpeed("Pulse Speed", Float) = 1
        _EmissionPulseStrength("Pulse Strength", Float) = 1
        [Enum(Off,0, Bass,1, Low Mids,2, Upper Mids,3, Highs,4)]_AudioLinkEmission("Emission Band", Int) = 0
        _AudioLinkEmissionStrength("Emission Strength", Float) = 1
        [ToggleUI]_AudioLinkEmissionMeta("Audio Link Meta Emission", Int) = 0
        _AudioLinkMin("Audio Link Min", Float) = 0
        _AudioLinkMax("Audio Link Max", Float) = 1

        // Detail Textures
        [Enum(Metallic,0, Packed Metallic,1)]_DetailWorkflow("Detail Workflow", Int) = 0
        [Enum(Default,0, Stochastic,1, Supersampling,2, Triplanar,3)]_DetailSampleMode("Detail Sampling Mode", Int) = 0
        _DetailStochasticSharpness("Detail Stochastic Sharpness", Range(0,1)) = 0
        [Enum(Blend,0, Replace,1)]_DetailMaskMode("Detail Mask Mode", Int) = 0
        _DetailMainTex("Base Color", 2D) = "white" {}
        _DetailColor("Color", Color) = (1,1,1,1)
        _DetailMainTexStrength("Detail Base Color Strength", Range(0,1)) = 1
        [Enum(Add,0, Alpha,1, Mul,2, Mulx2,3, Overlay,4, Screen,5, Lerp,6)]_DetailMainTexBlend("Detail Base Color Blend", Int) = 2
        _DetailNormalMap("Normal Map", 2D) = "bump" {}
        _DetailNormalStrength("Normal Strength", Range(0,1)) = 1
        _DetailMetallicMap("Metallic Map", 2D) = "white" {}
        _DetailMetallicStrength("Metallic Strength", Range(0,1)) = 0
        [Enum(Add,0, Alpha,1, Mul,2, Mulx2,3, Overlay,4, Screen,5, Lerp,6)]_DetailMetallicBlend("Detail Metallic Blend", Int) = 2
        _DetailRoughnessMap("Roughness Map", 2D) = "white" {}
        _DetailRoughnessStrength("Roughness Strength", Range(0,1)) = 1
        [Enum(Add,0, Alpha,1, Mul,2, Mulx2,3, Overlay,4, Screen,5, Lerp,6)]_DetailRoughnessBlend("Detail Roughness Blend", Int) = 2
        _DetailOcclusionMap("Occlusion Map", 2D) = "white" {}
        _DetailOcclusionStrength("Occlusion Strength", Range(0,1)) = 1
        [Enum(Add,0, Alpha,1, Mul,2, Mulx2,3, Overlay,4, Screen,5, Lerp,6)]_DetailOcclusionBlend("Detail Occlusion Blend", Int) = 2

        _DetailPackedMap("Packed Map", 2D) = "white" {}
        [Enum(Red,0, Green,1, Blue,2, Alpha,3)]_DetailRoughnessChannel("Roughness Channel", Int) = 1
        [Enum(Red,0, Green,1, Blue,2, Alpha,3)]_DetailMetallicChannel("Metallic Channel", Int) = 2
        [Enum(Red,0, Green,1, Blue,2, Alpha,3)]_DetailOcclusionChannel("Occlusion Channel", Int) = 0

        [Enum(UV0,0, UV1,1, UV2,2, UV3,3, UV4,4, World,5, Local,6)]_UVDetailSet("UV Set for detail textures", Int) = 0
        [Enum(XY,0, XZ,1, YZ,2)]_UVDetailSwizzle("Swizzle", Int) = 0
        _UVDetailScroll("Scroll Speed", Vector) = (0,0,0,0)
        _UVDetailRotation("Rotation", Float) = 0
        
        // Independant Textures
        _DetailMask("Detail Mask", 2D) = "white" {}
        [Enum(Red,0, Green,1, Blue,2, Alpha,3)]_DetailMaskChannel("Detail Mask Channel", Int) = 0
        [Enum(UV0,0, UV1,1, UV2,2, UV3,3, UV4,4, World,5, Local,6)]_UVDetailMaskSet("UV Set for detail mask", Int) = 0
        [Enum(XY,0, XZ,1, YZ,2)]_UVDetailMaskSwizzle("Swizzle", Int) = 0
        _UVDetailMaskScroll("Scroll Speed", Vector) = (0,0,0,0)
        _UVDetailMaskRotation("Rotation", Float) = 0

        _HeightMask("Height Mask", 2D) = "white" {}
        [Enum(Red,0, Green,1, Blue,2, Alpha,3)]_HeightMaskChannel("Height Mask Channel", Int) = 0
        [Enum(UV0,0, UV1,1, UV2,2, UV3,3, UV4,4, World,5, Local,6)]_UVHeightMaskSet("UV Set for Height mask", Int) = 0
        [Enum(XY,0, XZ,1, YZ,2)]_UVHeightMaskSwizzle("Swizzle", Int) = 0
        _UVHeightMaskScroll("Scroll Speed", Vector) = (0,0,0,0)
        _UVHeightMaskRotation("Rotation", Float) = 0

        _RainMask("Rain Mask", 2D) = "white" {}
        [Enum(Red,0, Green,1, Blue,2, Alpha,3)]_RainMaskChannel("Rain Mask Channel", Int) = 0
        [Enum(UV0,0, UV1,1, UV2,2, UV3,3, UV4,4, World,5, Local,6)]_UVRainMaskSet("UV Set for Rain mask", Int) = 0
        [Enum(XY,0, XZ,1, YZ,2)]_UVRainMaskSwizzle("Swizzle", Int) = 0
        _UVRainMaskScroll("Scroll Speed", Vector) = (0,0,0,0)
        _UVRainMaskRotation("Rotation", Float) = 0

        _EmissionMask("Mask", 2D) = "white" {}
        [Enum(Red,0, Green,1, Blue,2, Alpha,3)]_EmissionMaskChannel("Emission Mask Channel", Int) = 0
        [Enum(UV0,0, UV1,1, UV2,2, UV3,3, UV4,4, World,5, Local,6)]_UVEmissionMaskSet("UV Set for Emission mask", Int) = 0
        [Enum(XY,0, XZ,1, YZ,2)]_UVEmissionMaskSwizzle("Swizzle", Int) = 0
        _UVEmissionMaskScroll("Scroll Speed", Vector) = (0,0,0,0)
        _UVEmissionMaskRotation("Rotation", Float) = 0

        _AlphaMask("Alpha Mask", 2D) = "white" {}
        [Enum(Red,0, Green,1, Blue,2, Alpha,3)]_AlphaMaskChannel("Alpha Mask Channel", Int) = 0
        [Enum(UV0,0, UV1,1, UV2,2, UV3,3, UV4,4, World,5, Local,6)]_UVAlphaMaskSet("UV Set for Alpha mask", Int) = 0
        [Enum(XY,0, XZ,1, YZ,2)]_UVAlphaMaskSwizzle("Swizzle", Int) = 0
        _UVAlphaMaskScroll("Scroll Speed", Vector) = (0,0,0,0)
        _UVAlphaMaskRotation("Rotation", Float) = 0
        _AlphaMaskOpacity("Alpha Mask Opacity", Range(0,1)) = 1
        
        _VertexMask("Vertex Mask", 2D) = "white" {}
        [Enum(Red,0, Green,1, Blue,2, Alpha,3)]_VertexMaskChannel("Vertex Mask Channel", Int) = 0
        [Enum(UV0,0, UV1,1, UV2,2, UV3,3, UV4,4)]_UVVertexMaskSet("UV Set for vertex mask", Int) = 0
        _UVVertexMaskScroll("Scroll Speed", Vector) = (0,0,0,0)
        _UVVertexMaskRotation("Rotation", Float) = 0

        // Specularity
        [Enum(Unity Standard,0, Google Filament,1)]_ShadingModel("Specular Model", Int) = 0
        [ToggleUI]_ReflectionsToggle("Reflections", Int) = 1
        [ToggleUI]_SpecularHighlightsToggle("Specular Highlights", Int) = 1
        _ReflectionStrength("Reflection Strength", Float) = 1
        _SpecularHighlightStrength("Specular Strength", Float) = 1
        [ToggleUI]_FresnelToggle("Fresnel", Int) = 1
        _FresnelStrength("Fresnel Strength", Float) = 1
        [ToggleUI]_SpecularOcclusionToggle("Specular Occlusion", Int) = 0
        _SpecularOcclusionStrength("Specular Occlusion Strength", Range(0,1)) = 1
        [ToggleUI]_SSRToggle("Screenspace Reflections", Int) = 0
        [ToggleUI]_VRSSR("Enable in VR", Int) = 1
        _SSRStrength("SSR Strength", Float) = 1
        _SSREdgeFade("Edge Fade", Range(0,1)) = 0.1
        [IntRange]_SSRSteps("SSR Steps", Range(4,64)) = 20
        _ContactHardening("Contact Hardening", Range(0,1)) = 0
        [ToggleUI]_GSAAToggle("GSAA", Int) = 0
        _GSAAStrength("GSAA Strength", Float) = 1
        [ToggleUI]_MirrorReflectionsToggle("Mirror Reflections", Int) = 0
        _MirrorReflectionStrength("Mirror Reflection Strength", Float) = 1

        
        // Vertex Manipulation
        [ToggleUI]_VertexManipulationToggle("Vertex Manipulation Toggle", Int) = 0
        _VertexRotationStatic("Static Rotation", Vector) = (0,0,0,0)
        _VertexRotationAnimated("Animated Rotation", Vector) = (0,0,0,0)
        _VertexOffset("Vertex Offset", Vector) = (0,0,0,0)
        [ToggleUI]_WindToggle("Wind Toggle", Int) = 0
        [Enum(Texture,0, Vertex Color,1)]_WindMaskingMode("Wind Masking Mode", Int) = 0
        [Enum(X,0, Y,1, Z,2, Off,3)]_WindSymmetry("Wind Symmetry", Int) = 3
        [IntRange]_WindLayers("Wind Layers", Range(1,3)) = 1
        _WindStrength("Wind Strength", Float) = 2
        _WindNoiseTex("Wind Noise Texture", 2D) = "black" {}
        _WindDirection("Wind Direction", Vector) = (1,1,1,0)
        _WindScale0("Wind Scale", Vector) = (0.2,0.2,0,0)
        _WindScale1("Wind Scale", Vector) = (0.6, 0.6, 0, 0)
        _WindScale2("Wind Scale", Vector) = (1, 1, 0, 0)
        _WindSpeed0("Wind Speed", Vector) = (0,0.35,0,0)
        _WindSpeed1("Wind Speed", Vector) = (0, 0.7, 0, 0)
        _WindSpeed2("Wind Speed", Vector) = (0, 1, 0, 0)
        _WindContribution0("Wind Contribution", Float) = 1
        _WindContribution1("Wind Contribution", Float) = 1
        _WindContribution2("Wind Contribution", Float) = 1
        _WindSmoothness0("Wind Smoothness", Range(0,8)) = 1
        _WindSmoothness1("Wind Smoothness", Range(0,8)) = 3
        _WindSmoothness2("Wind Smoothness", Range(0,8)) = 5

        // Subsurface Scattering
        [ToggleUI]_Subsurface("Subsurface Scattering", Int) = 0
        [ToggleUI]_ScatterBaseColorTint("Scatter Base Color Tint", Int) = 0
        _ThicknessMap("Thickness Map", 2D) = "black" {}
        _ThicknessMapPower("Thickness Map Power", Float) = 1
        _ScatterCol("Subsurface Color", Color) = (1,1,1,1)
        _WrappingFactor("Wrapping", Range(0, 1)) = 0.25
        _ScatterIntensity("Direct Strength", Range(0,10)) = 1
        _ScatterAmbient("Indirect Strength", Range(0,1)) = 0.5
        _ScatterShadow("Shadow Strength", Range(0,1)) = 1
        _ScatterDirectionality("Directionality", Range(0,1)) = 0.5
        _ScatterPow("Power", Range(0.01,10)) = 1
        _ScatterDist("Distortion", Range(0,10)) = 1

        // Rain
        [ToggleUI]_RainToggle("Rain Toggle", Int) = 0
        [Enum(Droplets,0, Ripples,1, Automatic,2)]_RainMode("Mode", Int) = 0
        [Enum(UV0,0, UV1,1, UV2,2, UV3,3, UV4,4, World,5, Local,6)]_UVRainSet("Rain UVs", Float) = 0
        [Enum(XY,0, XZ,1, YZ,2)]_UVRainSwizzle("Swizzle", Int) = 0
        _UVRainRotation("Rotation", Float) = 0
        [Enum(UV0,0, UV1,1, UV2,2, UV3,3, UV4,4, World,5, Local,6)]_UVRippleSet("Ripple UVs", Float) = 0
        [Enum(XY,0, XZ,1, YZ,2)]_UVRippleSwizzle("Swizzle", Int) = 0
        _UVRippleRotation("Rotation", Float) = 0
        [HideInInspector]_RainSheet("Rain Texture Sheet", 2D) = "black" {}
        [HideInInspector]_RainRows("Rows", Float) = 8
        [HideInInspector]_RainColumns("Columns", Float) = 8
        _RainSpeed("Speed", Float) = 60
        _RainScale("Rain Scale", Vector) = (1,1,0,0)
        _RainStrength("Normal Strength", Float) = 0.3
        _DropletMask("Rain Droplet Mask", 2D) = "white" {}
        _DynamicDroplets("Droplet Strength", Range(0,1)) = 0.5
        _RainThreshold("Threshold", Range(0,1)) = 0.01
        _RainThresholdSize("Threshold Size", Range(0,1)) = 0.01
        _RippleScale("Ripple Scale", Vector) = (40,40,0,0)
        _RippleSpeed("Ripple Speed", Float) = 18
        _RippleStrength("Ripple Strength", Float) = 1
        _RippleDensity("Ripple Density", Float) = 0.3
        _RippleSize("Ripple Size", Float) = 2
        _RippleHorizonAdjustment("Horizon Adjustment", Range(0,1)) = 0
        _RippleHorizonAdjustmentDistance("Horizon Adjustment Distance", Range(0.1, 1)) = 0.7
        _PuddleRippleStrength("Puddle Ripple Strength", Float) = 1
        _PuddleRippleSpeed("Puddle Ripple Speed", Float) = 18
        _PuddleRippleSize("Puddle Ripple Size", Float) = 5
        _PuddleRippleDensity("Puddle Ripple Density", Float) = 1

        // Puddles
        [ToggleUI]_PuddleToggle("Puddle Toggle", Int) = 0
        [ToggleUI]_PuddleUseHeightMap("Puddle Height Map", Int) = 0
        [ToggleUI]_PuddleHeightBasedTint("Puddle Height Tint", Int) = 0
        _PuddleTexture("Puddle Texture", 2D) = "black" {}
        _UVPuddleScroll("Puddle UV Scrolling", Vector) = (0,0,0,0)
        _UVPuddleRotation("Puddle UV Rotation", Float) = 0
        [Enum(UV0,0, UV1,1, UV2,2, UV3,3, UV4,4, World,5, Local,6)]_UVPuddleSet("Puddle UVs", Float) = 0
        [Enum(XY,0, XZ,1, YZ,2)]_UVPuddleSwizzle("Swizzle", Int) = 0
        _PuddleStrength("Puddle Strength", Range(0,1)) = 1
        _PuddleMetallic("Puddle Metallic", Range(0,1)) = 0
        _PuddleOcclusionStrength("Puddle Occlusion", Range(0,1)) = 0
        _PuddleTint("Puddle Tint", Color) = (0,0,0,0.1)
        _PuddleHeightStrength("Puddle Height Strength", Range(0,1)) = 1
        _PuddleThresholdMin("Puddle Threshold Min", Float) = 0
        _PuddleThresholdMax("Puddle Threshold Max", Float) = 1

        [ToggleUI]_WetnessToggle("Enable", Int) = 0
        _WetnessSheen("Strength", Range(0,1)) = 1
        _WetnessDarkening("Darkening", Range(0,1)) = 0.5
        [ToggleUI]_WetnessRoughnessToggle("Roughness Toggle", Int) = 1
        _WetnessRoughness("Roughness", Range(0,1)) = 1
        [ToggleUI]_WetnessOcclusionToggle("Occlusion Toggle", Int) = 1
        _WetnessOcclusion("Occlusion", Range(0,1)) = 1
        [ToggleUI]_WetnessNormalsToggle("Normals Toggle", Int) = 0
        _WetnessNormals("Normals", Range(0,1)) = 1
        [HideInInspector][NoScaleOffset]_WetnessMap("Wetness Map", 2D) = "black" {}
        [HideInInspector]_WetnessMapUV("Wetness Map UV", Vector) = (0, 0, 0, 0)
        [HideInInspector]_WetnessMapOrigin("Wetness Map Origin", Float) = 0

        // Filtering
        [ToggleUI]_Filtering("Filtering", Int) = 0
        [Enum(HSV,0, Oklab,1)]_HueMode("Hue Mode", Int) = 0
        [ToggleUI]_MonoTint("Mono Tint", Int) = 0
        _Hue("Hue", Range(0,1)) = 0
        _Contrast("Contrast", Float) = 1
        _Saturation("Saturation", Float) = 1
        _Brightness("Brightness", Float) = 1

        _HueDet("Hue", Range(0,1)) = 0
        _ContrastDet("Contrast", Float) = 1
        _BrightnessDet("Brightness", Float) = 1
        _SaturationDet("Saturation", Float) = 1

        _HueEmiss("Hue", Range(0,1)) = 0
        _ContrastEmiss("Contrast", Float) = 1
        _SaturationEmiss("Saturation", Float) = 1
        _BrightnessEmiss("Brightness", Float) = 1

        _HuePost("Hue", Range(0,1)) = 0
        _ContrastPost("Contrast", Float) = 1
        _SaturationPost("Saturation", Float) = 1
        _BrightnessPost("Brightness", Float) = 1
        [Enum(None,0, ACES,1, AgX,2, Neutral,3, GT7,4)]_Tonemapping("Tonemapping", Int) = 0
        _ColorGradingLUT("Color Grading LUT", 2D) = "white" {}
        _ColorGradingLUTStrength("LUT Strength", Range(0,2)) = 1 

        // Lightmapping
        [ToggleUI] _BAKERY_LMSPEC ("Lightmap Specular", Float) = 0
        _BakeryLMSpecStrength("Lightmap Specular Strength", Float) = 1
        _BakeryLMSpecRoughness("Lightmap Specular Roughness", Range(-1,1)) = 0
        [ToggleUI] _BAKERY_SHNONLINEAR ("Non-Linear SH", Float) = 0
        [ToggleUI]_BicubicSampling("Bicubic Sampling", Int) = 1
        [ToggleUI]_ApplyHeightOffset("Apply Height Offset", Int) = 0
        [Enum(None, 0, SH, 1, RNM, 2, MONOSH, 3)] _BakeryMode ("Bakery Mode", Int) = 0
        [ToggleUI]_IgnoreRealtimeGI("Ignore Realtime GI", Int) = 0
        _RNM0("RNM0", 2D) = "black" {}
        _RNM1("RNM1", 2D) = "black" {}
        _RNM2("RNM2", 2D) = "black" {}

        // Light Volumes
        [ToggleUI]_LightVolumesToggle("Light Volume Toggle", Int) = 0
        _LightVolumeStrength("Light Volume Strength", Range(0,1)) = 1
        [ToggleUI]_AdditiveLightVolumesToggle("Additive Light Volumes", Int) = 1
        _AdditiveLightVolumeStrength("Additive Light Volume Strength", Float) = 1
        [Enum(Off,0, Combined,1, Per Light,2)]_LightVolumeSpecularity("Light Volume Specularity", Int) = 0
        _LightVolumeSpecularityStrength("Light Volume Specularity Strength", Float) = 1
        _LightVolumeBias("Light Volume Bias", Float) = 0

        // AreaLit
        [ToggleUI]_AreaLitToggle("Enable", Int) = 0
        _AreaLitStrength("Strength", Float) = 1
        _AreaLitRoughnessMultiplier("Roughness Multiplier", Float) = 1
        [ToggleUI]_AreaLitSpecularOcclusion("Apply Specular Occlusion", Float) = 0
        [NoScaleOffset]_LightMesh("Light Mesh", 2D) = "black" {}
        [NoScaleOffset]_LightTex0("Light Texture 0", 2D) = "white" {}
        [NoScaleOffset]_LightTex1("Light Texture 1", 2D) = "black" {}
        [NoScaleOffset]_LightTex2("Light Texture 2", 2D) = "black" {}
        [NoScaleOffset]_LightTex3("Light Texture 3", 2DArray) = "black" {}
        [ToggleOff]_OpaqueLights("Opaque Lights", Float) = 1.0
        _AreaLitOcclusion("Occlusion", 2D) = "white" {}
        [Enum(UV0,0,UV1,1, UV2,2, UV3,3, UV4,4, Lightmap UV,5)]_AreaLitOcclusionUVSet("UV Set for occlusion map", Float) = 0
        
        // LTCGI
        [ToggleUI]_LTCGI("LTCGI", Int) = 0
        _LTCGI_mat("LTC Mat", 2D) = "black" {}
        _LTCGI_amp("LTC Amp", 2D) = "black" {}
        _LTCGIStrength("LTCGI Strength", Float) = 1
        _LTCGIRoughness("LTCGI Roughness", Float) = 1
        [ToggleUI]_LTCGISpecularOcclusion("Apply Specular Occlusion", Int) = 0
        _LTCGI_DiffuseColor ("LTCGI Diffuse Color", Color) = (1,1,1,1)
        _LTCGI_SpecularColor ("LTCGI Specular Color", Color) = (1,1,1,1)
        
        // Render Settings
        [Enum(UnityEngine.Rendering.CullMode)]_Culling("Cull", Int) = 2
        _OffsetFactor("Depth Offset Factor", Float) = 0
        _OffsetUnits("Depth Offset Units", Float) = 0
        _QueueOffset("Queue Offset", Int) = 0
        [ToggleUI]_UnityFogToggle("Unity Fog", Int) = 1
        [ToggleUI]_VertexBaseColor("Vertex Base Color", Int) = 0
        [ToggleUI]_FlipBackfaceNormals("Flip Backface Normals", Int) = 0
        _DefaultSampler("Primary Wrap/Filter Settings", 2D) = "white" {}
        _DefaultDetailSampler("Detail Wrap/Filter Settings", 2D) = "white" {}
        
        // Debug Views
        [HideInInspector] _DebugFlags("Debug Flags", Integer) = 0

        // NO TOUCHY
        [HideInInspector]_SrcBlend("__src", Float) = 1.0
        [HideInInspector]_DstBlend("__dst", Float) = 0.0
        [HideInInspector]_ZWrite("__zw", Float) = 1.0
        [HideInInspector]_ZTest("__zt", Float) = 4.0
        [HideInInspector]_MaterialResetCheck("Reset Check", Int) = 0
        [HideInInspector]_NoiseTexSSR("SSR Noise Tex", 2D) = "black" {}
        [HideInInspector]_DFG("LUT for Filament SM", 2D) = "white" {}
        [HideInInspector]_AlphaToMask("Alpha Coverage", Int) = 0
        [HideInInspector]_SampleCustomLUT("Sample Custom LUT?", Int) = 0
        [HideInInspector]_ThisValueIsZero("But the compiler doesn't know that :3", Float) = 0
        [HideInInspector]_MirrorWrap("Mirror Wrap", Vector) = (0,0,0,0)
        [ToggleUI]_MaterialDebugMode("Debug Mode", Int) = 0

        // VRChat fallback
        [HideInInspector]_Glossiness("Fallback Smoothness", Range(0,1)) = 0.5
        [HideInInspector]_Metallic("Fallback Metallic", Range(0,1)) = 0
        [HideInInspector]_BumpMap("Fallback Normal Map", 2D) = "bump" {}
        [HideInInspector]_BumpScale("Fallback Normal Scale", Float) = 1
        [HideInInspector]_Mode("Fallback Blending Mode", Float) = 0

    }
    SubShader {
        Tags {
            "RenderType"="Opaque"
            "RenderQueue"="Geometry"
            "PerformanceChecks"="False"
            "LTCGI"="_LTCGI"
            "VRCFallback"="Standard"
        }
        GrabPass {
            Tags {"LightMode"="GrabPass"}
            "_StandardGrab"
        }
        Cull [_Culling]
        ZTest [_ZTest]
        AlphaToMask [_AlphaToMask]
        
        Pass {
            Name "FORWARD"
            Tags {"LightMode" = "ForwardBase"}
            Blend [_SrcBlend] [_DstBlend]
            ZWrite [_ZWrite]
            Offset [_OffsetFactor], [_OffsetUnits]

            CGPROGRAM
            #pragma target 5.0
            #pragma vertex vert
            #pragma fragment frag
            #pragma shader_feature_local _ _ALPHATEST_ON _ALPHADITHER_ON _ALPHABLEND_ON _ALPHAPREMULTIPLY_ON
            #pragma shader_feature_local _ _STOCHASTIC_ON _TRIPLANAR_ON _SUPERSAMPLING_ON
            #pragma shader_feature_local _ _STOCHASTIC_DETAIL_ON _TRIPLANAR_DETAIL_ON _SUPERSAMPLING_DETAIL_ON
            #pragma shader_feature_local _ _RAIN_DROPLETS_ON _RAIN_RIPPLES_ON _RAIN_AUTO_ON
            #pragma shader_feature_local _WETNESS_ON
            #pragma shader_feature_local _ _WORKFLOW_PACKED_ON _WORKFLOW_SPECULAR_ON
            #pragma shader_feature_local _WORKFLOW_DETAIL_PACKED_ON
            #pragma shader_feature_local _EMISSION_ON
            #pragma shader_feature_local _PARALLAX_ON
            #if !defined(SHADER_API_MOBILE)
                #pragma shader_feature_local _PARALLAX_DEPTH_ON
            #endif
            #pragma shader_feature_local _DETAIL_MAINTEX_ON
            #pragma shader_feature_local _DETAIL_NORMAL_ON
            #pragma shader_feature_local _DETAIL_METALLIC_ON
            #pragma shader_feature_local _DETAIL_ROUGHNESS_ON
            #pragma shader_feature_local _DETAIL_OCCLUSION_ON
            #pragma shader_feature_local _AREALIT_ON
            #pragma shader_feature_local _OPAQUELIGHTS_OFF
            #pragma shader_feature_local _SSR_ON
            #pragma shader_feature_local _SUBSURFACE_ON
            #pragma shader_feature_local _BICUBIC_SAMPLING_ON
            #pragma shader_feature_local _LIGHTVOLUMES_ON
            #pragma shader_feature_local _LIGHTVOLUMES_PERLIGHT_ON
            #pragma shader_feature_local LTCGI
            #pragma shader_feature_local BAKERY_LMSPEC
            #pragma shader_feature_local BAKERY_SHNONLINEAR
            #pragma shader_feature_local _ BAKERY_SH BAKERY_RNM BAKERY_MONOSH
            // #pragma multi_compile _ LOD_FADE_CROSSFADE
            #pragma multi_compile_fog
            #pragma multi_compile_fwdbase
            #pragma shader_feature _ MOCHIE_EDITOR_LV_OFF MOCHIE_EDITOR_LV_VOLUMES_ONLY
            #pragma multi_compile_instancing
            #pragma shader_feature_local _MATERIAL_DEBUG_ON
            #pragma shader_feature_local _ _TIME_VRCHAT_ON _TIME_AUDIOLINK_ON
            #if defined(SHADER_API_MOBILE)
                #pragma shader_feature_local _VERTEX_MANIPULATION_ON
                #pragma skip_variants VERTEXLIGHT_ON DYNAMICLIGHTMAP_ON
            #endif
            #define BASE_PASS
            #include "StandardDefines.cginc"

            ENDCG
        }

        Pass {
            Name "FORWARD_DELTA"
            Tags {"LightMode" = "ForwardAdd"}
            Blend [_SrcBlend] One
            Fog {Color (0,0,0,0)}
            ZWrite Off
            Offset [_OffsetFactor], [_OffsetUnits]

            CGPROGRAM
            #pragma target 5.0
            #pragma vertex vert
            #pragma fragment frag
            #pragma shader_feature_local _ _ALPHATEST_ON _ALPHADITHER_ON _ALPHABLEND_ON _ALPHAPREMULTIPLY_ON
            #pragma shader_feature_local _ _STOCHASTIC_ON _TRIPLANAR_ON _SUPERSAMPLING_ON
            #pragma shader_feature_local _ _STOCHASTIC_DETAIL_ON _TRIPLANAR_DETAIL_ON _SUPERSAMPLING_DETAIL_ON
            #pragma shader_feature_local _ _RAIN_DROPLETS_ON _RAIN_RIPPLES_ON _RAIN_AUTO_ON
            #pragma shader_feature_local _WETNESS_ON
            #pragma shader_feature_local _ _WORKFLOW_PACKED_ON _WORKFLOW_SPECULAR_ON
            #pragma shader_feature_local _WORKFLOW_DETAIL_PACKED_ON
            #pragma shader_feature_local _PARALLAX_ON
            #if !defined(SHADER_API_MOBILE)
                #pragma shader_feature_local _PARALLAX_DEPTH_ON
            #endif
            #pragma shader_feature_local _SUBSURFACE_ON
            #pragma shader_feature_local _DETAIL_MAINTEX_ON
            #pragma shader_feature_local _DETAIL_NORMAL_ON
            #pragma shader_feature_local _DETAIL_METALLIC_ON
            #pragma shader_feature_local _DETAIL_ROUGHNESS_ON
            #pragma shader_feature_local _DETAIL_OCCLUSION_ON
            // #pragma multi_compile _ LOD_FADE_CROSSFADE
            #pragma multi_compile_fog
            #pragma multi_compile_fwdadd_fullshadows
            #pragma multi_compile_instancing
            #pragma shader_feature_local _MATERIAL_DEBUG_ON
            #pragma shader_feature_local _ _TIME_VRCHAT_ON _TIME_AUDIOLINK_ON
            #if defined(SHADER_API_MOBILE)
                #pragma shader_feature_local _VERTEX_MANIPULATION_ON
            #endif
            #define ADD_PASS
            #include "StandardDefines.cginc"

            ENDCG
        }
        
        Pass {
            Tags {"LightMode" = "ShadowCaster"}
            CGPROGRAM
            #pragma target 5.0
            #pragma vertex vert
            #pragma fragment frag
            #pragma shader_feature_local _ _ALPHATEST_ON _ALPHADITHER_ON _ALPHABLEND_ON _ALPHAPREMULTIPLY_ON
            #pragma shader_feature_local _ _STOCHASTIC_ON _TRIPLANAR_ON _SUPERSAMPLING_ON
            #pragma shader_feature_local _ _STOCHASTIC_DETAIL_ON _TRIPLANAR_DETAIL_ON _SUPERSAMPLING_DETAIL_ON
            #pragma shader_feature_local _ _WORKFLOW_PACKED_ON _WORKFLOW_SPECULAR_ON
            #pragma shader_feature_local _WORKFLOW_DETAIL_PACKED_ON
            #pragma shader_feature_local _DETAIL_METALLIC_ON
            #if !defined(SHADER_API_MOBILE)
                #pragma shader_feature_local _PARALLAX_DEPTH_ON
                #pragma shader_feature_local _WETNESS_ON
            #endif
            // #pragma multi_compile _ LOD_FADE_CROSSFADE
            #pragma multi_compile_instancing
            #pragma multi_compile_shadowcaster
            #pragma shader_feature_local _MATERIAL_DEBUG_ON
            #pragma shader_feature_local _ _TIME_VRCHAT_ON _TIME_AUDIOLINK_ON
            #if defined(SHADER_API_MOBILE)
                #pragma shader_feature_local _VERTEX_MANIPULATION_ON
            #endif
            #define SHADOWCASTER_PASS
            #include "StandardDefines.cginc"

            ENDCG
        }

        Pass {
            Name "META"
            Tags {"LightMode"="Meta"}
            Cull Off

            CGPROGRAM
            #pragma target 5.0
            #pragma vertex vert
            #pragma fragment frag
            #pragma shader_feature_local _ _ALPHATEST_ON _ALPHADITHER_ON _ALPHABLEND_ON _ALPHAPREMULTIPLY_ON
            #pragma shader_feature_local _ _STOCHASTIC_ON _TRIPLANAR_ON _SUPERSAMPLING_ON
            #pragma shader_feature_local _ _STOCHASTIC_DETAIL_ON _TRIPLANAR_DETAIL_ON _SUPERSAMPLING_DETAIL_ON
            #pragma shader_feature_local _ _WORKFLOW_PACKED_ON _WORKFLOW_SPECULAR_ON
            #pragma shader_feature_local _WORKFLOW_DETAIL_PACKED_ON
            #pragma shader_feature_local _EMISSION_ON
            #pragma shader_feature_local _DETAIL_MAINTEX_ON
            #pragma shader_feature_local _DETAIL_NORMAL_ON
            #pragma shader_feature_local _DETAIL_METALLIC_ON
            #pragma shader_feature_local _DETAIL_ROUGHNESS_ON
            #pragma shader_feature_local _DETAIL_OCCLUSION_ON
            #pragma shader_feature_local _ _TIME_VRCHAT_ON _TIME_AUDIOLINK_ON
            #pragma shader_feature EDITOR_VISUALIZATION
            #define META_PASS
            #include "StandardDefines.cginc"
            ENDCG
        }

        // Pass {
        //     Name "ScenePickingPass"
        //     Tags {"LightMode"="Picking"}
        //     BlendOp Add
        //     Blend One Zero
        //     ZWrite On
        //     Cull Back

        //     CGPROGRAM
        //     #pragma target 5.0
        //     #pragma vertex vert
        //     #pragma fragment picking
        //     #pragma shader_feature_local _ _ALPHATEST_ON _ALPHABLEND_ON _ALPHAPREMULTIPLY_ON
        //     #pragma shader_feature_local _ _STOCHASTIC_ON _TRIPLANAR_ON _SUPERSAMPLING_ON
        //     #pragma shader_feature_local _VERTEX_MANIPULATION_ON
        //     #include "StandardPicking.cginc"
        //     ENDCG
        // }

        // Pass {
        //     Name "SceneSelectionPass"
        //     Tags {"LightMode"="SceneSelectionPass"}

        //     BlendOp Add
        //     Blend One Zero
        //     ZWrite On
        //     Cull Back

        //     CGPROGRAM
        //     #pragma target 5.0
        //     #pragma shader_feature_local _VERTEX_MANIPULATION_ON
        //     #pragma vertex vert
        //     #pragma fragment selection

        //     #include ".cginc"
        //     ENDCG
        // }
    }
    CustomEditor "Mochie.StandardEditor"
}
