Shader "Hidden/Mochie/Underwater" {
    Properties {
        [HideInInspector]_MochieMaterialVersion("Material Version", Int) = 20002
        
        // Base
        _DepthTint("Depth Tint", Color) = (0.11,0.26,0.26,1)
        [IntRange]_StencilRef("Stencil Reference", Range(1,255)) = 65
        _QueueOffset("Render Queue Offset", Int) = 0
        [ToggleUI]_Falloff("Enable Falloff", Int) = 1
        _BoxSize("Box Size", Vector) = (10, 10, 10, 0)
        _BoxOffset("Box Offset", Vector) = (0, 0, 0, 0)
        _FalloffDepth("Depth", Float) = 10

        // Blur
        [Toggle(DOF_ENABLED)]_DoFToggle("Enable", Int) = 0
        [IntRange]_BlurSamples("Samples", Range(1,64)) = 16
        _BlurStr("Strength", Float) = 1.3
        _Radius("Vision Radius", Float) = 1
        _Fade("Fade", Float) = 1.25
        [ToggleUI]_BlurDepthAware("Depth Aware", Int) = 0

        // Caustics
        [Toggle(CAUSTICS_ENABLED)]_CausticsToggle("Enable", Int) = 1
        [Enum(Voronoi,0, Texture,1, Flipbook,2, Normal Maps,3)]_CausticsMode("Caustics Style", Int) = 3
        [HideInInspector]_CausticsSrcBlend("Caustics Source Blend", Int) = 1
        [HideInInspector]_CausticsDstBlend("Caustics Destination Blend", Int) = 1
        _CausticsTex("Caustics Texture", 2D) = "black" {}
        _CausticsTexArray("Texture Array", 2DArray) = "black" {}
        _CausticsDisp("Dispersion", Float) = 0.5
        _CausticsFlipbookDisp("Dispersion", Range(0,1)) = 0.5
        _CausticsDistortion("Distortion", Float) = 0.1
        _CausticsDistortionTex("Distortion Texture", 2D) = "bump" {}
        _CausticsDistortionScale("Distortion Scale", Float) = 1
        _CausticsDistortionSpeed("Distortion Speed", Vector) = (-0.1, -0.1,0,0)
        _CausticsColor("Color", Color) = (1,1,1,1)
        _CausticsOpacity("Strength", Float) = 1
        _CausticsPower("Power", Float) = 1
        _CausticsScale("Scale", Float) = 10
        _CausticsSpeed("Speed", Float) = 3
        _CausticsRotation("Rotation", Vector) = (-20,0,20,0)
        [ToggleUI]_CausticsRotateWithLight("Rotate With Light", Int) = 1
        _CausticsRange("Range", Float) = 50
        _CausticsFade("Fade", Float) = 50
        _CausticsFlipbookSpeed("Flipbook Speed", Float) = 16

        // Fog
        [Toggle(FOG_ENABLED)]_FogToggle("Enable", Int) = 1
        _FogDistance("Distance", Float) = 1
        _FogGradient("Gradient", Range(0,1)) = 1
        _FogSunGlow("Sun Glow", Float) = 0.5
        [ToggleUI]_FogSunGlowOcclusion("Sun Glow Occlusion", Int) = 1
        _FogShade("Shade", Range(0,1)) = 0.75

        [ToggleUI]_AbsorptionToggle("Enable", Int) = 1
        _AbsorptionColor("Color", Color) = (0.35, 0.8, 0.85, 1)
        _AbsorptionDistance("Distance", Float) = 5
        _AbsorptionDepth("Depth", Range(0,1)) = 0.5

        _LightDir("Light Direction", Vector) = (0, 0.75, 1, 0)

        [Enum(Texture,0, Flipbook,1)]_NormalMapMode("Normal Map Mode", Int) = 0
        [NoScaleOffset]_NormalMap0("Normal Map 0", 2D) = "bump" {}
        _NormalStr0("Strength", Float) = 0.3
        _NormalMapScale0("Scale", Vector) = (3, 3, 0, 0)
        _NormalMapScroll0("Scrolling", Vector) = (0.1, 0.1, 0, 0)
        [ToggleUI]_Normal1Toggle("Enable", Int) = 1
        [NoScaleOffset]_NormalMap1("Normal Map 1", 2D) = "bump" {}
        _NormalStr1("Strength", Float) = 0.3
        _NormalMapScale1("Scale", Vector) = (4, 4, 0, 0)
        _NormalMapScroll1("Scrolling", Vector) = (-0.1, 0.1, 0, 0)
        _NormalMapFlipbook("Flipbook", 2DArray) = "black" {}
        _NormalMapFlipbookScale("Scale", Vector) = (3, 3, 0, 0)
        _NormalMapFlipbookStrength("Strength", Float) = 0.2
        _NormalMapFlipbookSpeed("Speed", Float) = 8

        [HideInInspector]_HasWaterSurface("Has Water Surface", Int) = 0
        [HideInInspector]_TimeSource("Time Source", Int) = 0
        [HideInInspector]_WaterSurfaceHeight("Water Surface Height", Float) = 0
        [HideInInspector]_WaterArea("Water Area", Vector) = (-1000000, -1000000, 1000000, 1000000)
        [HideInInspector]_WaterUVMapU("Water UV Map U", Vector) = (-0.1, 0, 0, 0)
        [HideInInspector]_WaterUVMapV("Water UV Map V", Vector) = (0, -0.1, 0, 0)
        [HideInInspector][NoScaleOffset]_WaterLightmap("Water Lightmap", 2D) = "white" {}
        [HideInInspector][NoScaleOffset]_WaterShadowMask("Water Shadowmask", 2D) = "white" {}
        [HideInInspector]_WaterShadowMaskSelector("Water Shadowmask Selector", Vector) = (0, 0, 0, 0)
        [HideInInspector]_WaterLightmapMapU("Water Lightmap Map U", Vector) = (0, 0, 0, 0)
        [HideInInspector]_WaterLightmapMapV("Water Lightmap Map V", Vector) = (0, 0, 0, 0)
        [HideInInspector]_WaterLightmapST("Water Lightmap Scale Offset", Vector) = (1, 1, 0, 0)
        [HideInInspector]_WaterLightmapRect("Water Lightmap Rect", Vector) = (0, 0, 1, 1)
        [HideInInspector]_GodRaysLightmapThresholdMin("Sunlight Threshold Min", Float) = 0
        [HideInInspector]_GodRaysLightmapThresholdMax("Sunlight Threshold Max", Float) = 0.3
        [HideInInspector]_NormalMapCaustics0("Caustics 0", 2DArray) = "gray" {}
        [HideInInspector]_NormalMapCaustics1("Caustics 1", 2DArray) = "gray" {}
        [HideInInspector]_NormalMapFlipbookCaustics("Flipbook Caustics", 2DArray) = "gray" {}
        [HideInInspector]_NormalMapCausticsData0("Caustics Data 0", Vector) = (0.294162869, 8, 0, 0)
        [HideInInspector]_NormalMapCausticsData1("Caustics Data 1", Vector) = (0.399718, 8, 0, 0)
        [HideInInspector]_NormalMapFlipbookCausticsData("Flipbook Caustics Data", Vector) = (157.045059, 0.378390819, 39.2612648, 0.4150609)
        [HideInInspector]_NormalMapFlipbookCausticsCorrelation("Flipbook Caustics Correlation", Vector) = (0.0535678938, 0.430261523, 0.8384232, 0.9269843)
        [HideInInspector][NoScaleOffset]_SunShadowMap("Sun Shadow Map", 2D) = "white" {}
        [HideInInspector]_SunShadowMapU("Sun Shadow Map U", Vector) = (0, 0, 0, 0)
        [HideInInspector]_SunShadowMapV("Sun Shadow Map V", Vector) = (0, 0, 0, 0)
        [HideInInspector]_SunShadowMapZ("Sun Shadow Map Z", Vector) = (0, 0, 0, 0)
        [HideInInspector]_SunShadowMapDir("Sun Shadow Map Direction", Vector) = (0, 0, 0, 0)
        [HideInInspector][NoScaleOffset]_SkyViewMap("Sky View Map", 2D) = "white" {}
        [HideInInspector]_SkyViewMapUV("Sky View Map UV", Vector) = (0, 0, 0, 0)
        [HideInInspector]_BentRefraction("Bent Refraction", Int) = 1

        [HideInInspector]_VertOffsetMode("Waves Mode", Int) = 0
        [HideInInspector][NoScaleOffset]_NoiseTex("Noise Texture", 2D) = "black" {}
        [HideInInspector]_NoiseTexScale("Noise Scale", Vector) = (3,3,0,0)
        [HideInInspector]_NoiseTexScroll("Noise Scrolling", Vector) = (0,0.1,0,0)
        [HideInInspector]_NoiseTexBlur("Noise Blur", Float) = 0.8
        [HideInInspector]_WaveHeight("Noise Strength", Float) = 1
        [HideInInspector]_Offset("Noise Offset", Vector) = (0,1,0,0)
        [HideInInspector]_VertRemapMin("Remap Min", Float) = -1
        [HideInInspector]_VertRemapMax("Remap Max", Float) = 1
        [HideInInspector]_VoronoiScale("Voronoi Scale", Vector) = (2,2,0,0)
        [HideInInspector]_VoronoiScroll("Voronoi Scrolling", Vector) = (0,-0.25,0,0)
        [HideInInspector]_VoronoiWaveHeight("Voronoi Strength", Float) = 1
        [HideInInspector]_VoronoiOffset("Voronoi Offset", Vector) = (0,1,0,0)
        [HideInInspector]_VoronoiSpeed("Voronoi Speed", Float) = 1.5
        [HideInInspector]_WaveToggle0("Wave 1 Enable", Int) = 1
        [HideInInspector]_WaveToggle1("Wave 2 Enable", Int) = 1
        [HideInInspector]_WaveToggle2("Wave 3 Enable", Int) = 1
        [HideInInspector]_WaveToggle3("Wave 4 Enable", Int) = 1
        [HideInInspector]_WaveSpeedGlobal("Wave Global Speed", Float) = 3
        [HideInInspector]_WaveScaleGlobal("Wave Global Scale", Float) = 1.5
        [HideInInspector]_WaveStrengthGlobal("Wave Global Strength", Float) = 1
        [HideInInspector]_WaveDirectionGlobal("Wave Global Direction", Float) = 0
        [HideInInspector]_WaveSpeed0("Wave 1 Speed", Float) = 1
        [HideInInspector]_WaveSpeed1("Wave 2 Speed", Float) = 1.1
        [HideInInspector]_WaveSpeed2("Wave 3 Speed", Float) = 1.2
        [HideInInspector]_WaveSpeed3("Wave 4 Speed", Float) = 0.5
        [HideInInspector]_WaveScale0("Wave 1 Scale", Float) = 4
        [HideInInspector]_WaveScale1("Wave 2 Scale", Float) = 2
        [HideInInspector]_WaveScale2("Wave 3 Scale", Float) = 1.5
        [HideInInspector]_WaveScale3("Wave 4 Scale", Float) = 2
        [HideInInspector]_WaveStrength0("Wave 1 Strength", Float) = 0.1
        [HideInInspector]_WaveStrength1("Wave 2 Strength", Float) = 0.1
        [HideInInspector]_WaveStrength2("Wave 3 Strength", Float) = 0.1
        [HideInInspector]_WaveStrength3("Wave 4 Strength", Float) = 0.1
        [HideInInspector]_WaveDirection0("Wave 1 Direction", Float) = 0
        [HideInInspector]_WaveDirection1("Wave 2 Direction", Float) = 335
        [HideInInspector]_WaveDirection2("Wave 3 Direction", Float) = 13
        [HideInInspector]_WaveDirection3("Wave 4 Direction", Float) = 350
        [HideInInspector]_WaveWarpStrength("Warp Strength", Float) = 1.5
        [HideInInspector]_WaveWarpScale("Warp Scale", Float) = 0.1
        [HideInInspector]_WaveWarpSpeed("Warp Speed", Float) = 0.1
        [HideInInspector]_TANoiseTex("TA Noise Tex", 2D) = "gray" {}
        [HideInInspector]_VertOffsetFlipbook("Wave Flipbook", 2DArray) = "black" {}
        [HideInInspector]_VertOffsetFlipbookStrength("Flipbook Strength", Float) = 0.2
        [HideInInspector]_VertOffsetFlipbookSpeed("Flipbook Speed", Float) = 8
        [HideInInspector]_VertexOffsetMask("Wave Mask", 2D) = "white" {}
        [HideInInspector]_VertexOffsetMaskChannel("Wave Mask Channel", Int) = 0
        [HideInInspector]_VertexOffsetMaskStrength("Wave Mask Strength", Float) = 1
        [HideInInspector]_FlowToggle("Flow Mapping", Int) = 0
        [HideInInspector][NoScaleOffset]_FlowMap("Flow Map", 2D) = "linearGrey" {}
        [HideInInspector]_FlowMapUV("Flow Map UV Set", Int) = 0
        [HideInInspector]_FlowSpeed("Flow Speed", Float) = 0.25
        [HideInInspector]_FlowStrength("Flow Strength", Float) = 0.3
        [HideInInspector]_FlowMapScale("Flow Map Scale", Vector) = (2,2,0,0)
        [HideInInspector]_BlendNoise("Blend Noise", 2D) = "white" {}
        [HideInInspector]_BlendNoiseScale("Blend Noise Scale", Vector) = (2,2,0,0)
        [HideInInspector]_BlendNoiseSource("Blend Noise Source", Int) = 0
        [HideInInspector]_TexCoordSpace("Texture Coordinate Space", Int) = 1
        [HideInInspector]_TexCoordSpaceSwizzle("Swizzle", Int) = 1
        [HideInInspector]_GlobalTexCoordScaleUV("UV Global Scale", Float) = 1
        [HideInInspector]_GlobalTexCoordScaleWorld("World Global Scale", Float) = 0.1
        [HideInInspector]_TessellationOffsetMask("Tessellation Wave Mask", Int) = 0
        [HideInInspector]_TessDistMin("Min Tessellation Distance", Float) = 50
        [HideInInspector]_TessDistMax("Max Tessellation Distance", Float) = 100
        [HideInInspector]_WaterMeshUVMapU("Water Mesh UV Map U", Vector) = (1, 0, 0, 0)
        [HideInInspector]_WaterMeshUVMapV("Water Mesh UV Map V", Vector) = (0, 1, 0, 0)
        [HideInInspector]_WaterFlowUVMapU("Water Flow UV Map U", Vector) = (1, 0, 0, 0)
        [HideInInspector]_WaterFlowUVMapV("Water Flow UV Map V", Vector) = (0, 1, 0, 0)
        [HideInInspector]_WaterObjectToWorld0("Water Object To World 0", Vector) = (1, 0, 0, 0)
        [HideInInspector]_WaterObjectToWorld1("Water Object To World 1", Vector) = (0, 1, 0, 0)
        [HideInInspector]_WaterObjectToWorld2("Water Object To World 2", Vector) = (0, 0, 1, 0)
        [HideInInspector]_WaterWorldToObject0("Water World To Object 0", Vector) = (1, 0, 0, 0)
        [HideInInspector]_WaterWorldToObject1("Water World To Object 1", Vector) = (0, 1, 0, 0)
        [HideInInspector]_WaterWorldToObject2("Water World To Object 2", Vector) = (0, 0, 1, 0)
        [HideInInspector]_WaterMeshNormal("Water Mesh Normal", Vector) = (0, 1, 0, 0)
        [HideInInspector]_WaterMeshTangent("Water Mesh Tangent", Vector) = (1, 0, 0, -1)
        [HideInInspector]_WaterWaveBand("Water Wave Band", Vector) = (0, 0, 0, 0)

        [HideInInspector]_NaNLmao("", float) = 0
        [HideInInspector]_MaterialResetCheck("Reset", Int) = 0
        
    }
    SubShader {
        Tags {"Queue"="Transparent" "RenderType"="Transparent" "IgnoreProjector"="True"}
        Pass {
            ColorMask 0
            ZWrite Off
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            float _NaNLmao;
            float4 vert (float4 vertex : POSITION) : SV_POSITION {
                return 0.0/_NaNLmao;
            }
            float4 frag () : SV_Target {
                return 0;
            }
            ENDCG
        }
    }
}
