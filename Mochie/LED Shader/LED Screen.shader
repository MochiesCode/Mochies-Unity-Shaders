// Original by Xiexe - https://github.com/Xiexe/RGBSubPixelDisplay-Shader

Shader "Mochie/LED Screen" {
    Properties {
        [HideInInspector]_MochieMaterialVersion("Material Version", Int) = 20000
        [Enum(Unity Standard,0, Google Filament,1)]_ShadingModel("Shading Model", Int) = 0
        [Enum(Opaque,0, Transparent,1)]_BlendMode("Blending Mode", Int) = 0
        [Enum(Unity,0, VRChat,1, AudioLink,2)]_TimeSource("Time Source", Int) = 0

        [ToggleUI]_FlipbookMode("Flipbook Mode", Int) = 0
        _FPS("FPS", Float) = 24
        _MainTex("Emission", 2D) = "black" {}
        _Color("Color", Color) = (1,1,1,1)
        _Flipbook("Flipbook", 2DArray) = "black" {}
        _UVScroll("UV Scrolling", Vector) = (0,0,0,0)
        _EmissionIntensity("Screen Intensity", Float) = 1
        _LightmapEmissionScale("Lightmap Emission Scale", Float) = 1
        _BoostAmount("Boost Multiplier", Float) = 1
        _BoostThreshold("Boost Threshold", Range(0,1)) = 0
        [ToggleUI]_IsAVProInput("Fix for AVPro", Int) = 0

        _RGBSubPixelTex("RGB Matrix Texture", 2D) = "white" {}
        [ToggleUI]_Backlight("Backlit Panel", Int) = 0

        _SpecGlossMap("Roughness Map", 2D) = "white" {}
        _Glossiness("Roughness", Range(0,1)) = 1
        _MetallicGlossMap("Metallic Map", 2D) = "white" {}
        _Metallic("Metallic", Range(0,1)) = 0
        [ToggleUI]_SpecularHighlightsToggle("Specular Highlights", Int) = 1
        _SpecularHighlightStrength("Specular Strength", Float) = 1
        [ToggleUI]_ReflectionsToggle("Reflections", Int) = 1
        _ReflectionStrength("Reflection Strength", Float) = 1

        [Enum(UnityEngine.Rendering.CullMode)]_Culling("Culling", Int) = 2
        [Enum(Off,0, On,1)]_ZWrite("ZWrite", Int) = 1
        _QueueOffset("Render Queue Offset", Int) = 0
        [HideInInspector]_SrcBlend("Src Blend", Int) = 1
        [HideInInspector]_DstBlend("Dst Blend", Int) = 0
        [HideInInspector]_ColorMask("Color Mask", Int) = 15
        [HideInInspector]_texcoord2("", 2D) = "white" {}
        [HideInInspector]_DFG("LUT for Filament SM", 2D) = "white" {}
    }
    SubShader {
        Tags {
            "RenderType"="Opaque"
            "Queue"="Geometry"
        }

        Pass {
            Name "ForwardBase"
            Tags {"LightMode"="ForwardBase"}
            Blend [_SrcBlend] [_DstBlend]
            ZWrite [_ZWrite]
            ColorMask [_ColorMask]
            Cull [_Culling]
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 5.0
            #pragma shader_feature_local _ALPHAPREMULTIPLY_ON
            #pragma shader_feature_local _FLIPBOOK_MODE
            #pragma shader_feature_local _SPECGLOSSMAP
            #pragma shader_feature_local _METALLICGLOSSMAP
            #pragma shader_feature_local _ _TIME_VRCHAT_ON _TIME_AUDIOLINK_ON
            #pragma shader_feature _EMISSION
            #pragma multi_compile_instancing
            #pragma instancing_options lodfade
            #pragma multi_compile_fog
            #pragma multi_compile_fwdbase
            #pragma skip_variants VERTEXLIGHT_ON

            #include "LEDDefines.cginc"
            #include "LEDPass.cginc"
            ENDCG
        }

        Pass {
            Name "ForwardAdd"
            Tags {"LightMode"="ForwardAdd"}
            Blend One One
            ZWrite Off
            ColorMask [_ColorMask]
            Cull [_Culling]
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 5.0
            #pragma shader_feature_local _ALPHAPREMULTIPLY_ON
            #pragma shader_feature_local _FLIPBOOK_MODE
            #pragma shader_feature_local _SPECGLOSSMAP
            #pragma shader_feature_local _METALLICGLOSSMAP
            #pragma shader_feature_local _ _TIME_VRCHAT_ON _TIME_AUDIOLINK_ON
            #pragma multi_compile_instancing
            #pragma skip_variants INSTANCING_ON
            #pragma multi_compile_fog
            #pragma multi_compile_fwdadd_fullshadows

            #include "LEDDefines.cginc"
            #include "LEDPass.cginc"
            ENDCG
        }

        Pass {
            Name "ShadowCaster"
            Tags {"LightMode"="ShadowCaster"}
            ZWrite On
            ZTest LEqual
            Cull [_Culling]
            CGPROGRAM
            #pragma vertex vert_shadow
            #pragma fragment frag_shadow
            #pragma shader_feature_local _ _TIME_VRCHAT_ON _TIME_AUDIOLINK_ON
            #pragma target 5.0
            #pragma multi_compile_shadowcaster
            #pragma multi_compile_instancing

            #include "LEDShadow.cginc"
            ENDCG
        }

        Pass {
            Name "META"
            Tags {"LightMode"="Meta"}
            ZWrite [_ZWrite]
            ColorMask [_ColorMask]
            Cull Off
            CGPROGRAM
            #pragma vertex vert_meta
            #pragma fragment frag_meta
            #pragma target 5.0
            #pragma shader_feature_local _FLIPBOOK_MODE
            #pragma shader_feature_local _ _TIME_VRCHAT_ON _TIME_AUDIOLINK_ON
            #pragma shader_feature _EMISSION
            #pragma shader_feature EDITOR_VISUALIZATION
            #pragma multi_compile_instancing

            #include "LEDDefines.cginc"
            #include "LEDMeta.cginc"
            ENDCG
        }
    }
    CustomEditor "Mochie.LEDEditor"
}
