Shader "Hidden/Mochie/Glass (Two Pass)" {
    Properties {
        [HideInInspector]_MochieMaterialVersion("Material Version", Int) = 20100
        [Enum(Unity Standard,0, Google Filament,1)]_ShadingModel("Shading Model", Int) = 0

        _GrabpassTint("Grabpass Tint", Color) = (1,1,1,1)
        _SpecularityTint("Specularity Tint", Color) = (1,1,1,1)
        _BaseColorTint("Base Color Tint", Color) = (0,0,0,1)

        [Enum(Metallic,0, Packed Metallic,1)]_Workflow("Workflow", Int) = 0
        _MainTex("Base Color", 2D) = "white" {}
        _RoughnessMap("Roughness Map", 2D) = "white" {}
        _MetallicMap("Metallic Map", 2D) = "white" {}
        _OcclusionMap("Occlusion Map", 2D) = "white" {}
        _NormalMap("Normal Map", 2D) = "bump" {}
        _Roughness("Roughness", Range(0,1)) = 0
        _Metallic("Metallic", Range(0,1)) = 0
        _Occlusion("Occlusion", Range(0,1)) = 1
        _NormalStrength("Normal Strength", Float) = 1
        _PackedMap("Packed Map", 2D) = "red" {}
        _PackedRoughnessStrength("Packed Roughness Strength", Range(0,1)) = 1
        _PackedMetallicStrength("Packed Metallic Strength", Range(0,1)) = 1
        _PackedOcclusionStrength("Packed Occlusion Strength", Range(0,1)) = 1
        [Enum(Red,0, Green,1, Blue,2, Alpha,3)]_RoughnessChannel("Roughness Channel", Int) = 1
        [Enum(Red,0, Green,1, Blue,2, Alpha,3)]_MetallicChannel("Metallic Channel", Int) = 2
        [Enum(Red,0, Green,1, Blue,2, Alpha,3)]_OcclusionChannel("Occlusion Channel", Int) = 0
        [IntRange]_BlurSamples("Blur Samples", Range(1,64)) = 22
        [ToggleUI]_BlurDepthAware("Depth Aware Blur", Int) = 0
        _Blur("Blur Strength", Float) = 1
        _Refraction("Refraction Strength", Float) = 5
        [ToggleUI]_RefractVertexNormal("Refract Mesh Normals", Int) = 0
        _RefractionIOR("IOR", Float) = 1.2

        [ToggleUI]_EmissionToggle("Enable", Int) = 0
        _EmissionMap("Emission Map", 2D) = "white" {}
        [HDR]_EmissionColor("Emission Color", Color) = (1,1,1,1)
        _EmissionStrength("Emission Strength", Float) = 1
        _EmissionParallaxDepth("Emission Parallax Depth", Float) = 0
        
        [ToggleUI]_RainToggle("Enable", Int) = 0
        [Enum(Droplets,0, Ripples,1, Automatic,2)]_RainMode("Mode", Int) = 0
        [HideInInspector]_RainSheet("Texture Sheet", 2D) = "black" {}
        [HideInInspector]_Rows("Rows", Float) = 8
        [HideInInspector]_Columns("Columns", Float) = 8
        _Speed("Speed", Float) = 60
        _XScale("X Scale", Float) = 1.5
        _YScale("Y Scale", Float) = 1.5
        _Strength("Normal Strength", Float) = 0.3
        _RippleScale("Ripple Scale", Float) = 6
        _RippleSpeed("Ripple Speed", Float) = 10
        _RippleStrength("Ripple Strength", Float) = 1.4
        _RippleSize("Ripple Size", Range(2,10)) = 3.18
        _RippleDensity("Ripple Density", Float) = 4.71238898038
        _RainThreshold("Threshold", Range(0,1)) = 0.01
        _RainThresholdSize("Threshold Size", Range(0,1)) = 0.01
        _RainMask("Mask", 2D) = "white" {}
        [Enum(Red,0, Green,1, Blue,2, Alpha,3)]_RainMaskChannel("Channel", Int) = 0
        _DropletMask("Rain Droplet Mask", 2D) = "white" {}
        _DynamicDroplets("Droplet Strength", Range(0,1)) = 0.5

        [ToggleUI]_ReflectionsToggle("Reflections", Int) = 1
        _ReflectionStrength("Reflection Strength", Float) = 1
        [ToggleUI]_SSRToggle("Screen Space Reflections", Int) = 0
        _SSRStrength("SSR Strength", Float) = 1
        _SSREdgeFade("Edge Fade", Range(0,1)) = 0.1
        [IntRange]_SSRSteps("SSR Steps", Range(4,64)) = 20
        [ToggleUI]_VRSSR("Enable in VR", Int) = 1
        [HideInInspector]_NoiseTexSSR("SSR Noise Tex", 2D) = "black" {}
        [ToggleUI]_SpecularToggle("Specular Highlights", Int) = 1
        _SpecularStrength("Specular Strength", Float) = 1
        [ToggleUI]_GSAAToggle("Specular Antialiasing", Int) = 0
        _GSAAStrength("Specular Antialiasing Strength", Float) = 1
        [Toggle(_LIT_BASECOLOR_ON)]_LitBaseColor("Lit Base Color", Int) = 1
        [Enum(Default,0, Stochastic,1)]_SamplingMode("Sampling Mode", Int) = 0
        _StochasticSharpness("Stochastic Sharpness", Range(0,1)) = 0
        [Enum(UnityEngine.Rendering.CullMode)]_Culling("Culling", Int) = 2
        [Enum(Grabpass,0, Premultiplied,1, Opaque,2)]_BlendMode("Blending Mode", Int) = 0
        [ToggleUI]_TwoPass("Two Pass", Int) = 1
        [Enum(Unity,0, VRChat,1, AudioLink,2)]_TimeSource("Time Source", Int) = 0
        [Enum(UV,0, World,1)]_TexCoordSpace("Texture Coordinate Space", Int) = 0
        [Enum(XY,0, XZ,1, YZ,2)]_TexCoordSpaceSwizzle("Swizzle", Int) = 0
        _GlobalTexCoordScale("Global Scale", Float) = 1
        [HideInInspector]_SrcBlend("Src Blend", Int) = 1
        [HideInInspector]_DstBlend("Dst Blend", Int) = 0
        [HideInInspector]_ZWrite("Z Write", Int) = 0
        [HideInInspector]_MaterialResetCheck("Reset", Int) = 0
        [HideInInspector]_DFG("LUT for Filament SM", 2D) = "white" {}
        _QueueOffset("Queue Offset", Int) = 0
        
        [Enum(Final Color,0, Specularity,1)]_LightmappedSpecularity("Apply to", Int) = 0
        [ToggleUI] _BAKERY_LMSPEC ("Lightmap Specular", Float) = 0
        _BakeryLMSpecStrength("Lightmap Specular Strength", Float) = 1
        _BakeryLMSpecRoughness("Lightmap Specular Roughness", Range(-1,1)) = 0
        _IndirectStrength("Indirect Strength", Float) = 1
        _IndirectSaturation("Indirect Saturation", Float) = 1
        [ToggleUI]_BicubicSampling("Bicubic Sampling", Int) = 1
        _LightmapDistortion("Distortion", Float) = 0.1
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

        [ToggleUI]_AreaLitToggle("Enable", Int) = 0
        _AreaLitMask("Mask", 2D) = "white" {}
        _AreaLitStrength("Strength", Float) = 1
        _AreaLitRoughnessMult("Roughness Multiplier", Float) = 1
        [NoScaleOffset]_LightMesh("Light Mesh", 2D) = "black" {}
        [NoScaleOffset]_LightTex0("Light Texture 0", 2D) = "white" {}
        [NoScaleOffset]_LightTex1("Light Texture 1", 2D) = "black" {}
        [NoScaleOffset]_LightTex2("Light Texture 2", 2D) = "black" {}
        [NoScaleOffset]_LightTex3("Light Texture 3", 2DArray) = "black" {}
        [ToggleOff]_OpaqueLights("Opaque Lights", Float) = 1.0

        [ToggleUI]_LTCGI("LTCGI", Int) = 0
        _LTCGI_mat("LTC Mat", 2D) = "black" {}
        _LTCGI_amp("LTC Amp", 2D) = "black" {}
        _LTCGIStrength("LTCGI Strength", Float) = 1
        _LTCGIRoughness("LTCGI Roughness", Float) = 1
        _LTCGI_DiffuseColor ("LTCGI Diffuse Color", Color) = (1,1,1,1)
        _LTCGI_SpecularColor ("LTCGI Specular Color", Color) = (1,1,1,1)
    }

    CGINCLUDE
        #define TWO_PASS_TRANSPARENCY
    ENDCG

    SubShader {
        Tags { 
            "RenderType"="Transparent"
            "Queue"="Transparent"
            // "ForceNoShadowCaster"="True"
            "IgnoreProjector"="True"
            "LTCGI"="_LTCGI"
        }
        Blend [_SrcBlend] [_DstBlend]
        ZWrite [_ZWrite]

        // Front Face Passes
        GrabPass {
            Tags {"LightMode"="GrabPass"}
            "_GlassGrabOne"
        }
        Pass {
            Name "ForwardBase"
            Tags {"LightMode"="ForwardBase"}
            Cull Front
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_fog
            #pragma multi_compile_fwdbase
            #pragma shader_feature _ MOCHIE_EDITOR_LV_OFF MOCHIE_EDITOR_LV_VOLUMES_ONLY
            #pragma multi_compile_instancing
            #pragma shader_feature_local _RAIN_ON
            #pragma shader_feature_local _REFLECTIONS_ON
            #pragma shader_feature_local _SPECULAR_HIGHLIGHTS_ON
            #pragma shader_feature_local _GRABPASS_ON
            #pragma shader_feature_local _PREMULTIPLIED_ON
            #pragma shader_feature_local _LIT_BASECOLOR_ON
            #pragma shader_feature_local _STOCHASTIC_SAMPLING_ON
            #pragma shader_feature_local _NORMALMAP_ON
            #pragma shader_feature_local _WORKFLOW_PACKED_ON
            #pragma shader_feature_local _FILAMENT_ON
            #pragma shader_feature_local _ _RAINMODE_RIPPLE _RAINMODE_AUTO 
            #pragma shader_feature_local _LIGHTVOLUMES_ON
            #pragma shader_feature_local _LIGHTVOLUMES_PERLIGHT_ON
            #pragma shader_feature_local _AREALIT_ON
            #pragma shader_feature_local _OPAQUELIGHTS_OFF
            #pragma shader_feature_local _BICUBIC_SAMPLING_ON
            #pragma shader_feature_local _EMISSION_ON
            #pragma shader_feature_local BAKERY_LMSPEC
            #pragma shader_feature_local _ BAKERY_SH BAKERY_RNM BAKERY_MONOSH
            #pragma shader_feature_local LTCGI
            #pragma shader_feature_local _ _TIME_VRCHAT_ON _TIME_AUDIOLINK_ON
            #pragma target 5.0
            #define _GlassGrab _GlassGrabOne
            #include "GlassDefines.cginc"
            #include "GlassPass.cginc"

            ENDCG
        }

        Pass {
            Name "ForwardAdd"
            Tags {"LightMode"="ForwardAdd"}
            Blend One One
            Cull Front
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_fog
            #pragma multi_compile_fwdadd_fullshadows
            #pragma multi_compile_instancing
            #pragma shader_feature_local _RAIN_ON
            #pragma shader_feature_local _SPECULAR_HIGHLIGHTS_ON
            #pragma shader_feature_local _LIT_BASECOLOR_ON
            #pragma shader_feature_local _STOCHASTIC_SAMPLING_ON
            #pragma shader_feature_local _NORMALMAP_ON
            #pragma shader_feature_local _WORKFLOW_PACKED_ON
            #pragma shader_feature_local _FILAMENT_ON
            #pragma shader_feature_local _ _RAINMODE_RIPPLE _RAINMODE_AUTO 
            #pragma shader_feature_local _ _TIME_VRCHAT_ON _TIME_AUDIOLINK_ON
            #pragma target 5.0

            #include "GlassDefines.cginc"
            #include "GlassPass.cginc"

            ENDCG
        }

        // Back face passes
        GrabPass {
            Tags {"LightMode"="GrabPass"}
        }
        Pass {
            Name "ForwardBase"
            Tags {"LightMode"="ForwardBase"}
            Cull Back
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_fog
            #pragma multi_compile_fwdbase
            #pragma shader_feature _ MOCHIE_EDITOR_LV_OFF MOCHIE_EDITOR_LV_VOLUMES_ONLY
            #pragma multi_compile_instancing
            #pragma shader_feature_local _RAIN_ON
            #pragma shader_feature_local _REFLECTIONS_ON
            #pragma shader_feature_local _SPECULAR_HIGHLIGHTS_ON
            #pragma shader_feature_local _GRABPASS_ON
            #pragma shader_feature_local _PREMULTIPLIED_ON
            #pragma shader_feature_local _LIT_BASECOLOR_ON
            #pragma shader_feature_local _STOCHASTIC_SAMPLING_ON
            #pragma shader_feature_local _NORMALMAP_ON
            #pragma shader_feature_local _WORKFLOW_PACKED_ON
            #pragma shader_feature_local _FILAMENT_ON
            #pragma shader_feature_local _ _RAINMODE_RIPPLE _RAINMODE_AUTO 
            #pragma shader_feature_local _LIGHTVOLUMES_ON
            #pragma shader_feature_local _LIGHTVOLUMES_PERLIGHT_ON
            #pragma shader_feature_local _AREALIT_ON
            #pragma shader_feature_local _OPAQUELIGHTS_OFF
            #pragma shader_feature_local _BICUBIC_SAMPLING_ON
            #pragma shader_feature_local _EMISSION_ON
            #pragma shader_feature_local BAKERY_LMSPEC
            #pragma shader_feature_local _ BAKERY_SH BAKERY_RNM BAKERY_MONOSH
            #pragma shader_feature_local LTCGI
            #pragma shader_feature_local _ _TIME_VRCHAT_ON _TIME_AUDIOLINK_ON
            #pragma target 5.0
            
            #define _GlassGrab _GrabTexture
            #include "GlassDefines.cginc"
            #include "GlassPass.cginc"

            ENDCG
        }

        Pass {
            Name "ForwardAdd"
            Tags {"LightMode"="ForwardAdd"}
            Blend One One
            Cull Back
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_fog
            #pragma multi_compile_fwdadd_fullshadows
            #pragma multi_compile_instancing
            #pragma shader_feature_local _RAIN_ON
            #pragma shader_feature_local _SPECULAR_HIGHLIGHTS_ON
            #pragma shader_feature_local _LIT_BASECOLOR_ON
            #pragma shader_feature_local _STOCHASTIC_SAMPLING_ON
            #pragma shader_feature_local _NORMALMAP_ON
            #pragma shader_feature_local _WORKFLOW_PACKED_ON
            #pragma shader_feature_local _FILAMENT_ON
            #pragma shader_feature_local _ _RAINMODE_RIPPLE _RAINMODE_AUTO 
            #pragma shader_feature_local _ _TIME_VRCHAT_ON _TIME_AUDIOLINK_ON
            #pragma target 5.0
            
            #define _GlassGrab _GrabTexture
            #include "GlassDefines.cginc"
            #include "GlassPass.cginc"

            ENDCG
        }
        
        Pass {
            Tags {"LightMode" = "ShadowCaster"}
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma shader_feature_local _GRABPASS_ON
            #pragma shader_feature_local _PREMULTIPLIED_ON
            #pragma shader_feature_local _ _TIME_VRCHAT_ON _TIME_AUDIOLINK_ON
            #pragma multi_compile_instancing
            #pragma multi_compile_shadowcaster
            #pragma target 5.0

            #include "UnityCG.cginc"
            #include "GlassDefines.cginc"
            #include "GlassShadow.cginc"

            ENDCG
        }

        Pass {
            Name "META"
            Tags {"LightMode"="Meta"}
            Cull Off

            CGPROGRAM
            #pragma vertex vert_meta
            #pragma fragment frag_meta
            #pragma shader_feature_local _EMISSION_ON
            #pragma shader_feature_local _WORKFLOW_PACKED_ON
            #pragma shader_feature_local _ _TIME_VRCHAT_ON _TIME_AUDIOLINK_ON
            #pragma shader_feature EDITOR_VISUALIZATION
            #define META_PASS
            #pragma target 5.0

            #include "GlassDefines.cginc"
            #include "GlassMeta.cginc"

            ENDCG
        }
    }
    CustomEditor "Mochie.GlassEditor"
}