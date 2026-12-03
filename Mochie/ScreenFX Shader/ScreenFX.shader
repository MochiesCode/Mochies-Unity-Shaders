// BY MOCHIE

Shader "Mochie/Screen FX" {
    Properties {
        [HideInInspector]_MochieMaterialVersion("Material Version", Int) = 20000

        //Global Settings
        [Enum(Hide in Mirror,0, Mirror Only,1)]_MirrorRenderMode("", Int) = 0
        [Enum(Show in Camera,0, Hide in Camera,1, Camera Only,2)]_CameraRenderMode("", Int) = 0
        [Enum(Opaque,0, Alpha,1, Premultiplied,2, Additive,3, Soft Additive,4, Multiply,5, Multiply 2x,6)]_BlendMode("", Int) = 0
        [Enum(Unity,0, VRChat,1, AudioLink,2)]_TimeSource("", Int) = 0
        _SrcBlend("", Int) = 1
        _DstBlend("", Int) = 0
        _QueueOffset("", Int) = 0
        _Opacity("", Range(-1,1)) = 1
        [ToggleUI]_DisplayGlobalGizmo("", Int) = 1
        [Enum(Sphere,0, Box,1)]_FalloffMode("", Int) = 0
        _MinRange("", Float) = 8
        _MaxRange("", Float) = 15
        _BoxSize("", Vector) = (10, 10, 10, 0)
        _BoxOffset("", Vector) = (0, 0, 0, 0)
        _BlendDistance("", Float) = 2

        // Filtering
        [ToggleUI]_FilterModel("", Int) = 0
        [ToggleUI]_ColorUseGlobal("", Int) = 1
        _FilterStrength("", Range(0,1)) = 1
        [Enum(Sphere,0, Box,1)]_ColorFalloffMode("", Int) = 0
        _ColorMinRange("", Float) = 8
        _ColorMaxRange("", Float) = 15
        _ColorBoxSize("", Vector) = (10, 10, 10, 0)
        _ColorBoxOffset("", Vector) = (0, 0, 0, 0)
        _ColorBlendDistance("", Float) = 2
        [ToggleUI]_AutoShift("", Int) = 0
        [HDR]_Color("", Color) = (1,1,1,1)
        _RGB("", Vector) = (1,1,1,0)
        _AutoShiftSpeed("", Float) = 0.25
        _Hue("", Range(0,1)) = 0
        [Enum(HSV,0, Oklab,1)]_HueMode("", Int) = 0
        [ToggleUI]_MonoTint("", Int) = 0
        _Saturation("", Float) = 1
        _SaturationR("", Float) = 1
        _SaturationG("", Float) = 1
        _SaturationB("", Float) = 1
        _Value("", Float) = 0
        _Brightness("", Float) = 1
        _HDR("", Float) = 0
        _Contrast("", Float) = 1
        _Invert("", Range(0,1)) = 0
        _InvertR("", Range(0,1)) = 0
        _InvertG("", Range(0,1)) = 0
        _InvertB("", Range(0,1)) = 0
        _ClampMax("", Float) = 1
        [ToggleUI]_ClampToggle("", Int) = 0
        
        // Shake
        [ToggleUI]_ShakeToggle("", Int) = 0
        [Enum(Smooth,0, Coarse,1, Noise,2)]_ShakeModel("", Int) = 0
        [ToggleUI]_ShakeUseGlobal("", Int) = 1
        [Enum(Sphere,0, Box,1)]_ShakeFalloffMode("", Int) = 0
        _ShakeMinRange("", Float) = 8
        _ShakeMaxRange("", Float) = 15
        _ShakeBoxSize("", Vector) = (10, 10, 10, 0)
        _ShakeBoxOffset("", Vector) = (0, 0, 0, 0)
        _ShakeBlendDistance("", Float) = 2
        _Amplitude("",Range(0,1)) = 0
        _ShakeSpeedX("", Range(0,1)) = 0.5234375
        _ShakeSpeedY("", Range(0,1)) =  0.78125
        _ShakeNoiseTex("", 2D) = "black" {}
        _ShakeSpeedXY("", Range(0,10)) = 5

        // Distortion
        [ToggleUI]_DistortionToggle("", Int) = 0
        [Enum(Screenspace,0, Triplanar,1)]_DistortionModel("", Int) = 0
        [ToggleUI]_DistortionUseGlobal("", Int) = 1
        [Enum(Sphere,0, Box,1)]_DistortionFalloffMode("", Int) = 0
        _DistortionMinRange("", Float) = 8
        _DistortionMaxRange("", Float) = 15
        _DistortionBoxSize("", Vector) = (10, 10, 10, 0)
        _DistortionBoxOffset("", Vector) = (0, 0, 0, 0)
        _DistortionBlendDistance("", Float) = 2
        _NormalMap("", 2D) = "bump" {}
        _DistortionStr("", Float) = 0.5
        _DistortionSpeed("", Float) = 0
        _DistortionRadius("", Float) = 2
        _DistortionFade("", Float) = 1
        _DistortionP2O("", Range(0,1)) = 1
        
        // Blur
        [ToggleUI]_BlurToggle("", Int) = 0
        [Enum(Pixel,0, Dither,1, Radial,2)]_BlurModel("", Int) = 0
        [IntRange]_PixelBlurSamples("", Range(1,64)) = 43
        [ToggleUI]_BlurUseGlobal("", Int) = 1
        [Enum(Sphere,0, Box,1)]_BlurFalloffMode("", Int) = 0
        _BlurMinRange("", Float) = 8
        _BlurMaxRange("", Float) = 15
        _BlurBoxSize("", Vector) = (10, 10, 10, 0)
        _BlurBoxOffset("", Vector) = (0, 0, 0, 0)
        _BlurBlendDistance("", Float) = 2
        [ToggleUI]_BlurY("", Int) = 0
        [ToggleUI]_RGBSplit("", Int) = 0
        [ToggleUI]_DoF("", Int) = 0
        _DoFRadius("", Float) = 2
        _DoFFade("", Float) = 1
        _DoFP2O("", Range(0,1)) = 1
        [ToggleUI]_BlurDepthAware("", Int) = 0
        _BlurOpacity("", Range(0,1)) = 1
        _BlurStr("", Range(0,1)) = 0
        _BlurRadius("", Range(1,3)) = 1
        _PixelationStr("", Range(0,1)) = 0
        _RippleGridStr("", Range(0,2)) = 0
        [IntRange]_BlurSamples("", Range(2,40)) = 10
        [ToggleUI]_CrushBlur("", Int) = 0

        // Noise
        [ToggleUI]_NoiseMode("", Int) = 0
        [ToggleUI]_NoiseUseGlobal("", Int) = 0
        [Enum(Sphere,0, Box,1)]_NoiseFalloffMode("", Int) = 0
        _NoiseMinRange("", Float) = 8
        _NoiseMaxRange("", Float) = 15
        _NoiseBoxSize("", Vector) = (10, 10, 10, 0)
        _NoiseBoxOffset("", Vector) = (0, 0, 0, 0)
        _NoiseBlendDistance("", Float) = 2
        _NoiseStrength("", Range(0,1)) = 1
        _NoiseRGB("", Vector) = (0,0,0,0)
        _Noise("", Float) = 0
        _ScanLine("", Float) = 0
        _ScanLineThick("", Float) = 1
        _ScanLineSpeed("", Float) = 1

        // Audio Link
        [ToggleUI]_AudioLinkToggle("", Int) = 0
        _AudioLinkStrength("", Range(0,1)) = 1
        _AudioLinkMin("", Float) = 0
        _AudioLinkMax("", Float) = 1
        [Enum(Bass,0, Low Mids,1, Upper Mids,2, Treble,3)]_AudioLinkFilteringBand("", Int) = 0
        _AudioLinkFilteringStrength("", Range(0,1)) = 0
        _AudioLinkFilteringMin("", Float) = 0
        _AudioLinkFilteringMax("", Float) = 1
        [Enum(Bass,0, Low Mids,1, Upper Mids,2, Treble,3)]_AudioLinkShakeBand("", Int) = 0
        _AudioLinkShakeStrength("", Range(0,1)) = 0
        _AudioLinkShakeMin("", Float) = 0
        _AudioLinkShakeMax("", Float) = 1
        [Enum(Bass,0, Low Mids,1, Upper Mids,2, Treble,3)]_AudioLinkDistortionBand("", Int) = 0
        _AudioLinkDistortionStrength("", Range(0,1)) = 0
        _AudioLinkDistortionMin("", Float) = 0
        _AudioLinkDistortionMax("", Float) = 1
        [Enum(Bass,0, Low Mids,1, Upper Mids,2, Treble,3)]_AudioLinkBlurBand("", Int) = 0
        _AudioLinkBlurStrength("", Range(0,1)) = 0
        _AudioLinkBlurMin("", Float) = 0
        _AudioLinkBlurMax("", Float) = 1
        [Enum(Bass,0, Low Mids,1, Upper Mids,2, Treble,3)]_AudioLinkNoiseBand("", Int) = 0
        _AudioLinkNoiseStrength("", Range(0,1)) = 0
        _AudioLinkNoiseMin("", Float) = 0
        _AudioLinkNoiseMax("", Float) = 1

        // Extras
        [ToggleUI]_DeepFry("", Int ) = 0
        _Flavor("", Range(0,1)) = 0
        _Heat("", Range(0,1)) = 0
        _Sizzle("", Range(0,1)) = 0

        [HideInInspector]_MaterialResetCheck("Reset", Int) = 0
    }
    SubShader {
        Tags {
            "RenderType"="Overlay" 
            "Queue"="Overlay-2" 
            "ForceNoShadowCasting"="True" 
            "IgnoreProjector"="True"
            "PreviewType"="Plane"
            "DisableBatching"="True"
        }
        Cull Front
        ZWrite Off
        ZTest Always

        GrabPass{
            Tags {"LightMode"="ForwardBase"}
            "_MSFXGrab"
        }
        Pass {
            Tags {"LightMode"="ForwardBase"}
            Blend [_SrcBlend] [_DstBlend]
            CGPROGRAM
            #pragma target 5.0
            #pragma vertex vert
            #pragma fragment frag
            #pragma shader_feature_local _COLOR_ON
            #pragma shader_feature_local _SHAKE_ON
            #pragma shader_feature_local _ _DISTORTION_ON _DISTORTION_WORLD_ON
            #pragma shader_feature_local _ _BLUR_PIXEL_ON _BLUR_DITHER_ON _BLUR_RADIAL_ON
            #pragma shader_feature_local _BLUR_Y_ON
            #pragma shader_feature_local _CHROMATIC_ABBERATION_ON
            #pragma shader_feature_local _DOF_ON
            #pragma shader_feature_local _NOISE_ON
            #pragma shader_feature_local _AUDIOLINK_ON
            #pragma shader_feature_local _ _TIME_VRCHAT_ON _TIME_AUDIOLINK_ON
            #define MAIN
            #include "ScreenFXDefines.cginc"
            ENDCG
        }
    }
    CustomEditor "Mochie.ScreenFXEditor"
}