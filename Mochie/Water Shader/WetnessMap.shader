// By Mochie

Shader "Hidden/Mochie/Wetness Map" {
    Properties {
        _WetnessMapArea("Area", Vector) = (0, 0, 1, 1)
        _WetnessMapOrigin("Origin", Float) = 0
        _WetnessDryingTime("Drying Time", Float) = 7
        _TimeSource("Time Source", Int) = 0
        [HideInInspector]_TexCoordSpace("Texture Coordinate Space", Int) = 1
        [HideInInspector]_WaterWorldToObject0("Water World To Object 0", Vector) = (1, 0, 0, 0)
        [HideInInspector]_WaterWorldToObject2("Water World To Object 2", Vector) = (0, 0, 1, 0)
        [HideInInspector]_WaterHeightScale("Water Height Scale", Float) = 1
        [HideInInspector]_WaterHeightOffset("Water Height Offset", Float) = 0

        [HideInInspector]_VertOffsetToggle("Waves", Int) = 1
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
        [HideInInspector]_EdgeCalm("Edge Calm", Float) = 0
        [HideInInspector]_VertexOffsetMask("Wave Mask", 2D) = "white" {}
        [HideInInspector]_VertexOffsetMaskChannel("Wave Mask Channel", Int) = 0
        [HideInInspector]_VertexOffsetMaskStrength("Wave Mask Strength", Float) = 1
        [HideInInspector][NoScaleOffset]_WaterMap("Water Map", 2DArray) = "" {}
        [HideInInspector]_WaterMapUV("Water Map UV", Vector) = (0,0,0,0)
        [HideInInspector][NoScaleOffset]_VertOffsetFlipbook("Wave Flipbook", 2DArray) = "" {}
        [HideInInspector]_VertOffsetFlipbookStrength("Wave Flipbook Strength", Float) = 0.2
        [HideInInspector]_VertOffsetFlipbookSpeed("Wave Flipbook Speed", Float) = 8
        [HideInInspector]_NormalMapFlipbookScale("Flipbook Scale", Vector) = (3,3,0,0)
        [HideInInspector]_RestToUV0("Rest To UV 0", Vector) = (1,0,0,0)
        [HideInInspector]_RestToUV1("Rest To UV 1", Vector) = (0,1,0,0)
        [HideInInspector]_GlobalTexCoordScaleUV("Global Scale (UV)", Float) = 1
        [HideInInspector]_GlobalTexCoordScaleWorld("Global Scale (World)", Float) = 0.1
        [HideInInspector]_TANoiseTex("TA Noise Tex", 2D) = "gray" {}
    }

    SubShader {
        Lighting Off
        Blend One Zero
        Pass {
            Name "Wetness"
            CGPROGRAM
            #pragma vertex CustomRenderTextureVertexShader
            #pragma fragment fragWetness
            #pragma shader_feature_local _ _TIME_VRCHAT_ON _TIME_AUDIOLINK_ON
            #pragma shader_feature_local _VERT_FLIPBOOK_ON
            #pragma target 5.0
            #include "WaterAreaField.cginc"
            ENDCG
        }
    }
}
