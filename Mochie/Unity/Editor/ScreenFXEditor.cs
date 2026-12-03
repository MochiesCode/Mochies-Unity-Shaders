using UnityEditor;
using UnityEngine;
using System;
using System.Reflection;
using System.Collections.Generic;
using Mochie;

namespace Mochie {

    public class ScreenFXEditor : ShaderGUI, IBuildTargetSyncCallback, IPostMaterialUpgradeCallback {

        public enum BlendingModes {Opaque, Alpha, Premultiplied, Additive, Soft_Additive, Multiply, Multiply_2x}

        
        public static Dictionary<Material, Toggles> foldouts = new Dictionary<Material, Toggles>();

        Toggles toggles = new Toggles(new string[] {
                "Shader Variant",
                "General",
                "Global Falloff",
                "Filtering",
                "Filtering ",
                "Shake",
                "Shake ",
                "Distortion",
                "Distortion ",
                "Blur",
                "Blur ",
                "Zoom",
                "Zoom ",
                "Image Overlay",
                "Fog",
                "Fog ",
                "Triplanar",
                "Triplanar ",
                "Outline",
                "Outline ",
                "Thickness",
                "Base Line Opacity",
                "Mix Line Opacity",
                "Misc",
                "Misc ",
                "Letterbox",
                "Deep Fry",
                "Pulse",
                "UV Manipulation",
                "Rounding",
                "Normal Map Filter",
                "Depth Buffer",
                "Safe Zone",
                "Noise",
                "Noise ",
                "Audio Link",
                "Image Overlay ",
                "Sobel Filter",
                "Render Settings",
        }, 1, "ScreenFX-Shader", new Dictionary<string, string> {
                { "Zoom", "zoom-" },
                { "Image Overlay", "image-overlay-" },
                { "Triplanar", "triplanar-" },
                { "Outline", "outline-" },
                { "Fog", "fog-" },
                { "Misc", "misc-" },
                { "Filtering ", "audio-link" },
                { "Shake ", "audio-link" },
                { "Distortion ", "audio-link" },
                { "Blur ", "audio-link" },
                { "Noise ", "audio-link" },
                { "Zoom ", "audio-link" },
                { "Image Overlay ", "audio-link" },
                { "Fog ", "audio-link" },
                { "Triplanar ", "audio-link" },
                { "Outline ", "audio-link" },
                { "Misc ", "audio-link" },
                { "Thickness", "audio-link" },
                { "Base Line Opacity", "audio-link" },
                { "Mix Line Opacity", "audio-link" },
        });

        string versionLabel = "v1.23";
        
        // Commonly used strings

        // General
        // MaterialProperty _MirrorRenderMode = null;
        MaterialProperty _CameraRenderMode = null;
        MaterialProperty _TimeSource = null;
        MaterialProperty _BlendMode = null;
        MaterialProperty _QueueOffset = null;
        MaterialProperty _FalloffMode = null;
        MaterialProperty _MinRange = null;
        MaterialProperty _MaxRange = null;
        MaterialProperty _BoxSize = null;
        MaterialProperty _BoxOffset = null;
        MaterialProperty _BlendDistance = null;
        MaterialProperty _Opacity = null;

        // Color Filtering
        MaterialProperty _FilterModel = null;
        MaterialProperty _FilterStrength = null;
        MaterialProperty _ColorUseGlobal = null;
        MaterialProperty _ColorMinRange = null;
        MaterialProperty _ColorMaxRange = null;
        MaterialProperty _ColorFalloffMode = null;
        MaterialProperty _ColorBoxSize = null;
        MaterialProperty _ColorBoxOffset = null;
        MaterialProperty _ColorBlendDistance = null;
        MaterialProperty _Color = null;
        MaterialProperty _RGB = null;
        MaterialProperty _Contrast = null;
        MaterialProperty _HDR = null;
        MaterialProperty _Invert = null;
        MaterialProperty _InvertR = null;
        MaterialProperty _InvertG = null;
        MaterialProperty _InvertB = null;
        MaterialProperty _AutoShift = null;
        MaterialProperty _AutoShiftSpeed = null;
        MaterialProperty _Hue = null;
        MaterialProperty _Saturation = null;
        MaterialProperty _Brightness = null;
        MaterialProperty _SaturationR = null;
        MaterialProperty _SaturationB = null;
        MaterialProperty _SaturationG = null;
        MaterialProperty _ClampToggle = null;
        MaterialProperty _ClampMax = null;
        MaterialProperty _HueMode = null;
        MaterialProperty _MonoTint = null;

        // Shake
        MaterialProperty _ShakeToggle = null;
        MaterialProperty _ShakeModel = null;
        MaterialProperty _ShakeUseGlobal = null;
        MaterialProperty _ShakeMinRange = null;
        MaterialProperty _ShakeMaxRange = null;
        MaterialProperty _ShakeFalloffMode = null;
        MaterialProperty _ShakeBoxSize = null;
        MaterialProperty _ShakeBoxOffset = null;
        MaterialProperty _ShakeBlendDistance = null;
        MaterialProperty _ShakeNoiseTex = null;
        MaterialProperty _Amplitude = null;
        MaterialProperty _ShakeSpeedX = null;
        MaterialProperty _ShakeSpeedY = null;
        MaterialProperty _ShakeSpeedXY = null;

        // Distortion
        MaterialProperty _DistortionToggle = null;
        MaterialProperty _DistortionModel = null;
        MaterialProperty _DistortionUseGlobal = null;
        MaterialProperty _DistortionMinRange = null;
        MaterialProperty _DistortionMaxRange = null;
        MaterialProperty _DistortionFalloffMode = null;
        MaterialProperty _DistortionBoxSize = null;
        MaterialProperty _DistortionBoxOffset = null;
        MaterialProperty _DistortionBlendDistance = null;
        MaterialProperty _NormalMap = null;
        MaterialProperty _DistortionStr = null;
        MaterialProperty _DistortionSpeed = null;
        MaterialProperty _DistortionRadius = null;
        MaterialProperty _DistortionFade = null;
        MaterialProperty _DistortionP2O = null;

        // Blur
        MaterialProperty _BlurToggle = null;
        MaterialProperty _BlurModel = null;
        MaterialProperty _BlurUseGlobal = null;
        MaterialProperty _BlurMinRange = null;
        MaterialProperty _BlurMaxRange = null;
        MaterialProperty _BlurFalloffMode = null;
        MaterialProperty _BlurBoxSize = null;
        MaterialProperty _BlurBoxOffset = null;
        MaterialProperty _BlurBlendDistance = null;
        MaterialProperty _RGBSplit = null;
        MaterialProperty _DoF = null;
        MaterialProperty _BlurOpacity = null;
        MaterialProperty _BlurStr = null;
        MaterialProperty _DoFP2O = null;
        MaterialProperty _BlurDepthAware = null;
        MaterialProperty _DoFFade = null;
        MaterialProperty _DoFRadius = null;
        MaterialProperty _PixelationStr = null;
        MaterialProperty _RippleGridStr = null;
        MaterialProperty _BlurRadius = null;
        MaterialProperty _BlurY = null;
    // 	MaterialProperty _BloomThreshold = null;
        MaterialProperty _BlurSamples = null;
        MaterialProperty _PixelBlurSamples = null;
        MaterialProperty _CrushBlur = null;

        // Noise
        MaterialProperty _ScanLine = null;
        MaterialProperty _ScanLineThick = null;
        MaterialProperty _ScanLineSpeed = null;
        MaterialProperty _NoiseMode = null;
        MaterialProperty _Noise = null;
        MaterialProperty _NoiseRGB = null;
        MaterialProperty _NoiseStrength = null;

        // Fog
        MaterialProperty _Fog = null;
        MaterialProperty _FogUseGlobal = null;
        MaterialProperty _FogMinRange = null;
        MaterialProperty _FogMaxRange = null;
        MaterialProperty _FogFalloffMode = null;
        MaterialProperty _FogBoxSize = null;
        MaterialProperty _FogBoxOffset = null;
        MaterialProperty _FogBlendDistance = null;
        MaterialProperty _FogColor = null;
        MaterialProperty _FogRadius = null;
        MaterialProperty _FogSafeZone = null;
        MaterialProperty _FogSafeRadius = null;
        MaterialProperty _FogSafeMaxRange = null;
        MaterialProperty _FogP2O = null;
        MaterialProperty _FogFade = null; 
        MaterialProperty _FogSafeOpacity = null;
        // MaterialProperty _FogHeightMin = null;
        // MaterialProperty _FogHeightMax = null;
        // MaterialProperty _HeightFalloff = null;

        // Zoom
        MaterialProperty _ZoomToggle = null;
        MaterialProperty _Zoom = null;
        MaterialProperty _ZoomUseGlobal = null;
        MaterialProperty _ZoomMinRange = null;
        MaterialProperty _ZoomMaxRange = null;
        MaterialProperty _ZoomFalloffMode = null;
        MaterialProperty _ZoomBoxSize = null;
        MaterialProperty _ZoomBoxOffset = null;
        MaterialProperty _ZoomBlendDistance = null;
        MaterialProperty _ZoomStr = null;
        MaterialProperty _ZoomStrR = null;
        MaterialProperty _ZoomStrG = null;
        MaterialProperty _ZoomStrB = null;

        // SST
        MaterialProperty _SSTToggle = null;
        MaterialProperty _SST = null;
        MaterialProperty _SSTUseGlobal = null;
        MaterialProperty _SSTMinRange = null;
        MaterialProperty _SSTMaxRange = null;
        MaterialProperty _SSTFalloffMode = null;
        MaterialProperty _SSTBoxSize = null;
        MaterialProperty _SSTBoxOffset = null;
        MaterialProperty _SSTBlendDistance = null;
        MaterialProperty _SSTBlend = null;
        MaterialProperty _ScreenTex = null;
        MaterialProperty _SSTColor = null;
        MaterialProperty _SSTWidth = null;
        MaterialProperty _SSTHeight = null;
        MaterialProperty _SSTScale = null;
        MaterialProperty _SSTLR = null;
        MaterialProperty _SSTUD = null;
        MaterialProperty _SSTColumnsX = null;
        MaterialProperty _SSTRowsY = null;
        MaterialProperty _SSTAnimationSpeed = null;
        MaterialProperty _SSTAnimatedDist = null;
        MaterialProperty _ScrubPos = null;
        MaterialProperty _ManualScrub = null;

        // Triplanar
        MaterialProperty _TriplanarToggle = null;
        MaterialProperty _Triplanar = null;
        MaterialProperty _TPUseGlobal = null;
        MaterialProperty _TPMinRange = null;
        MaterialProperty _TPMaxRange = null;
        MaterialProperty _TPFalloffMode = null;
        MaterialProperty _TPBoxSize = null;
        MaterialProperty _TPBoxOffset = null;
        MaterialProperty _TPBlendDistance = null;
        MaterialProperty _TPRadius = null;
        MaterialProperty _TPFade = null;
        MaterialProperty _TPP2O = null;
        MaterialProperty _TPColor = null;
        MaterialProperty _TPTexture = null;
        MaterialProperty _TPScroll = null;
        MaterialProperty _TPNoiseTex = null;
        MaterialProperty _TPNoiseScroll = null;
        MaterialProperty _TPThickness = null;
        MaterialProperty _TPNoise = null;
        MaterialProperty _TPScanFade = null;

        // Audio Link
        MaterialProperty _AudioLinkToggle = null;
        MaterialProperty _AudioLinkStrength = null;
        MaterialProperty _AudioLinkMin = null;
        MaterialProperty _AudioLinkMax = null;
        MaterialProperty _AudioLinkFilteringStrength = null;
        MaterialProperty _AudioLinkFilteringBand = null;
        MaterialProperty _AudioLinkFilteringMin = null;
        MaterialProperty _AudioLinkFilteringMax = null;
        MaterialProperty _AudioLinkShakeStrength = null;
        MaterialProperty _AudioLinkShakeBand = null;
        MaterialProperty _AudioLinkShakeMin = null;
        MaterialProperty _AudioLinkShakeMax = null;
        MaterialProperty _AudioLinkDistortionStrength = null;
        MaterialProperty _AudioLinkDistortionBand = null;
        MaterialProperty _AudioLinkDistortionMin = null;
        MaterialProperty _AudioLinkDistortionMax = null;
        MaterialProperty _AudioLinkBlurStrength = null;
        MaterialProperty _AudioLinkBlurBand = null;
        MaterialProperty _AudioLinkBlurMin = null;
        MaterialProperty _AudioLinkBlurMax = null;
        MaterialProperty _AudioLinkNoiseStrength = null;
        MaterialProperty _AudioLinkNoiseBand = null;
        MaterialProperty _AudioLinkNoiseMin = null;
        MaterialProperty _AudioLinkNoiseMax = null;
        MaterialProperty _AudioLinkZoomStrength = null;
        MaterialProperty _AudioLinkZoomBand = null;
        MaterialProperty _AudioLinkZoomMin = null;
        MaterialProperty _AudioLinkZoomMax = null;
        MaterialProperty _AudioLinkSSTStrength = null;
        MaterialProperty _AudioLinkSSTBand = null;
        MaterialProperty _AudioLinkSSTMin = null;
        MaterialProperty _AudioLinkSSTMax = null;
        MaterialProperty _AudioLinkFogOpacity = null;
        MaterialProperty _AudioLinkFogRadius = null;
        MaterialProperty _AudioLinkFogBand = null;
        MaterialProperty _AudioLinkFogMin = null;
        MaterialProperty _AudioLinkFogMax = null;
        MaterialProperty _AudioLinkTriplanarOpacity = null;
        MaterialProperty _AudioLinkTriplanarBand = null;
        MaterialProperty _AudioLinkTriplanarMin = null;
        MaterialProperty _AudioLinkTriplanarMax = null;
        MaterialProperty _AudioLinkTriplanarRadius = null;
        MaterialProperty _AudioLinkOutlineStrength = null;
        MaterialProperty _AudioLinkOutlineBand = null;
        MaterialProperty _AudioLinkOutlineMin = null;
        MaterialProperty _AudioLinkOutlineMax = null;
        MaterialProperty _AudioLinkOutlineColBand = null;
        MaterialProperty _AudioLinkOutlineColStrength = null;
        MaterialProperty _AudioLinkOutlineColMin = null;
        MaterialProperty _AudioLinkOutlineColMax = null;
        MaterialProperty _AudioLinkOutlineMixBand = null;
        MaterialProperty _AudioLinkOutlineMixStrength = null;
        MaterialProperty _AudioLinkOutlineMixMin = null;
        MaterialProperty _AudioLinkOutlineMixMax = null;
        MaterialProperty _AudioLinkMiscStrength = null;
        MaterialProperty _AudioLinkMiscBand = null;
        MaterialProperty _AudioLinkMiscMin = null;
        MaterialProperty _AudioLinkMiscMax = null;

        // Extras
        MaterialProperty _Pulse = null;
        MaterialProperty _PulseColor = null;
        MaterialProperty _PulseSpeed = null;
        MaterialProperty _WaveForm = null;
        MaterialProperty _Letterbox = null;
        MaterialProperty _LetterboxStr = null;
        MaterialProperty _UseZoomFalloff = null;
        MaterialProperty _Shift = null;
        MaterialProperty _InvertX = null;
        MaterialProperty _InvertY = null;
        MaterialProperty _ShiftX = null;
        MaterialProperty _ShiftY = null;
        MaterialProperty _OutlineCol = null;
        MaterialProperty _OutlineTex = null;
        MaterialProperty _OutlineTexAlt = null;
        MaterialProperty _OutlineTexCoord = null;
        MaterialProperty _OutlineTexCoordAlt = null;
        MaterialProperty _OutlineThresh = null;
        MaterialProperty _OutlineAltEnable = null;
        MaterialProperty _OutlineThreshAlt = null;
        MaterialProperty _OutlineColAlt = null;
        MaterialProperty _BackgroundCol = null;
        MaterialProperty _OutlineToggle = null;
        MaterialProperty _OutlineType = null;
        MaterialProperty _OutlineThiccS = null;
        MaterialProperty _OLUseGlobal = null;
        MaterialProperty _OLMinRange = null;
        MaterialProperty _OLMaxRange = null;
        MaterialProperty _OLFalloffMode = null;
        MaterialProperty _OLBoxSize = null;
        MaterialProperty _OLBoxOffset = null;
        MaterialProperty _OLBlendDistance = null;
        MaterialProperty _OutlineCube = null;
        MaterialProperty _OutlineCubeAlt = null;
        MaterialProperty _OutlineBackgroundCube = null;
        MaterialProperty _OutlineCubeToggle = null;
        MaterialProperty _OutlineHueShift = null;
        MaterialProperty _OutlineHueShiftAuto = null;
        MaterialProperty _OutlineHueShiftSpeed = null;
        MaterialProperty _CubeRotate = null;
        MaterialProperty _CubeRotateAlt = null;
        MaterialProperty _CubeRotateBG = null;
        MaterialProperty _AutoRotate = null;
        MaterialProperty _AutoRotateAlt = null;
        MaterialProperty _AutoRotateBG = null;
        MaterialProperty _SobelClearInner = null;
        MaterialProperty _RoundingToggle = null;
        MaterialProperty _Rounding = null;
        MaterialProperty _RoundingOpacity = null;
        MaterialProperty _NormalMapFilter = null;
        MaterialProperty _NMFOpacity = null;
        MaterialProperty _NMFToggle = null;
        MaterialProperty _DepthBufferToggle = null;
        MaterialProperty _DBOpacity = null;
        MaterialProperty _DBColor = null;
        MaterialProperty _AuraFade = null;
        MaterialProperty _AuraSampleCount = null;
        MaterialProperty _AuraStr = null;
        MaterialProperty _NoiseUseGlobal = null;
        MaterialProperty _NoiseMinRange = null;
        MaterialProperty _NoiseMaxRange = null;
        MaterialProperty _NoiseFalloffMode = null;
        MaterialProperty _NoiseBoxSize = null;
        MaterialProperty _NoiseBoxOffset = null;
        MaterialProperty _NoiseBlendDistance = null;
        MaterialProperty _DisplayGlobalGizmo = null;
        MaterialProperty _SobelFilterToggle = null;
        MaterialProperty _SobelFilterColor = null;
        MaterialProperty _SobelFilterBackgroundColor = null;
        MaterialProperty _SobelFilterOpacity = null;

        BindingFlags bindingFlags = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.Static;

        static void DrawFeatureGizmo(MeshRenderer meshRenderer, Material material, string modeProp, string minProp, string maxProp, string boxSizeProp, string boxOffsetProp, string blendDistProp, Color innerCol, Color outerCol){
            Vector3 position = meshRenderer.transform.position;
            if (material.GetInt(modeProp) == 1){
                Matrix4x4 oldMatrix = Gizmos.matrix;
                Transform t = meshRenderer.transform;
                Vector3 boxOffset = material.GetVector(boxOffsetProp);
                Vector3 boxSize = material.GetVector(boxSizeProp);
                float blendDist = material.GetFloat(blendDistProp);
                Vector3 center = position + t.rotation * boxOffset;
                Gizmos.matrix = Matrix4x4.TRS(center, t.rotation, Vector3.one);

                Gizmos.color = outerCol;
                Gizmos.DrawWireCube(Vector3.zero, boxSize);

                Vector3 innerBoxSize = Vector3.Max(Vector3.zero, boxSize - Vector3.one * (blendDist * 2f));
                Gizmos.color = innerCol;
                Gizmos.DrawWireCube(Vector3.zero, innerBoxSize);

                Gizmos.matrix = oldMatrix;
            }
            else {
                Gizmos.color = innerCol;
                Gizmos.DrawWireSphere(position, material.GetFloat(minProp));
                Gizmos.color = outerCol;
                Gizmos.DrawWireSphere(position, material.GetFloat(maxProp));
            }
        }

        [DrawGizmo(GizmoType.Selected | GizmoType.Active)]
        static void DrawGizmo(MeshRenderer meshRenderer, GizmoType gizmoType){
            if (meshRenderer.sharedMaterial != null){
                Material material = meshRenderer.sharedMaterial;
                if (!material.shader.name.Contains("Mochie/Screen FX")) return;
                if (!foldouts.ContainsKey(material)) return;
                if (material.GetFloat("_DisplayGlobalGizmo") == 0) return;
                Vector3 position = meshRenderer.transform.position;
                Toggles toggles = foldouts[material];
                bool drewGlobal = false;
                bool pro = MGUI.IsProVersion(material);

                if (toggles.GetState("General")){
                    DrawFeatureGizmo(meshRenderer, material, "_FalloffMode", "_MinRange", "_MaxRange", "_BoxSize", "_BoxOffset", "_BlendDistance", Color.yellow, new Color(0.9f, 0.9f, 0.3f, 1f));
                    drewGlobal = true;
                }
                if (toggles.GetState("Filtering")){
                    if (material.GetFloat("_ColorUseGlobal") == 0)
                        DrawFeatureGizmo(meshRenderer, material, "_ColorFalloffMode", "_ColorMinRange", "_ColorMaxRange", "_ColorBoxSize", "_ColorBoxOffset", "_ColorBlendDistance", Color.white, new Color(0.5f, 0.5f, 0.5f, 1f));
                    else if (!drewGlobal){
                        DrawFeatureGizmo(meshRenderer, material, "_FalloffMode", "_MinRange", "_MaxRange", "_BoxSize", "_BoxOffset", "_BlendDistance", Color.yellow, new Color(0.9f, 0.9f, 0.3f, 1f));
                        drewGlobal = true;
                    }
                }
                if (toggles.GetState("Shake")){
                    if (material.GetFloat("_ShakeUseGlobal") == 0)
                        DrawFeatureGizmo(meshRenderer, material, "_ShakeFalloffMode", "_ShakeMinRange", "_ShakeMaxRange", "_ShakeBoxSize", "_ShakeBoxOffset", "_ShakeBlendDistance", Color.white, new Color(0.5f, 0.5f, 0.5f, 1f));
                    else if (!drewGlobal){
                        DrawFeatureGizmo(meshRenderer, material, "_FalloffMode", "_MinRange", "_MaxRange", "_BoxSize", "_BoxOffset", "_BlendDistance", Color.yellow, new Color(0.9f, 0.9f, 0.3f, 1f));
                        drewGlobal = true;
                    }
                }
                if (toggles.GetState("Distortion")){
                    if (material.GetFloat("_DistortionUseGlobal") == 0)
                        DrawFeatureGizmo(meshRenderer, material, "_DistortionFalloffMode", "_DistortionMinRange", "_DistortionMaxRange", "_DistortionBoxSize", "_DistortionBoxOffset", "_DistortionBlendDistance", Color.white, new Color(0.5f, 0.5f, 0.5f, 1f));
                    else if (!drewGlobal){
                        DrawFeatureGizmo(meshRenderer, material, "_FalloffMode", "_MinRange", "_MaxRange", "_BoxSize", "_BoxOffset", "_BlendDistance", Color.yellow, new Color(0.9f, 0.9f, 0.3f, 1f));
                        drewGlobal = true;
                    }
                }
                if (toggles.GetState("Blur")){
                    if (material.GetFloat("_BlurUseGlobal") == 0)
                        DrawFeatureGizmo(meshRenderer, material, "_BlurFalloffMode", "_BlurMinRange", "_BlurMaxRange", "_BlurBoxSize", "_BlurBoxOffset", "_BlurBlendDistance", Color.white, new Color(0.5f, 0.5f, 0.5f, 1f));
                    else if (!drewGlobal){
                        DrawFeatureGizmo(meshRenderer, material, "_FalloffMode", "_MinRange", "_MaxRange", "_BoxSize", "_BoxOffset", "_BlendDistance", Color.yellow, new Color(0.9f, 0.9f, 0.3f, 1f));
                        drewGlobal = true;
                    }
                }
                if (toggles.GetState("Noise")){
                    if (material.GetFloat("_NoiseUseGlobal") == 0)
                        DrawFeatureGizmo(meshRenderer, material, "_NoiseFalloffMode", "_NoiseMinRange", "_NoiseMaxRange", "_NoiseBoxSize", "_NoiseBoxOffset", "_NoiseBlendDistance", Color.white, new Color(0.5f, 0.5f, 0.5f, 1f));
                    else if (!drewGlobal){
                        DrawFeatureGizmo(meshRenderer, material, "_FalloffMode", "_MinRange", "_MaxRange", "_BoxSize", "_BoxOffset", "_BlendDistance", Color.yellow, new Color(0.9f, 0.9f, 0.3f, 1f));
                        drewGlobal = true;
                    }
                }
                if (pro && toggles.GetState("Zoom")){
                    if (material.GetFloat("_ZoomUseGlobal") == 0)
                        DrawFeatureGizmo(meshRenderer, material, "_ZoomFalloffMode", "_ZoomMinRange", "_ZoomMaxRange", "_ZoomBoxSize", "_ZoomBoxOffset", "_ZoomBlendDistance", Color.white, new Color(0.5f, 0.5f, 0.5f, 1f));
                    else if (!drewGlobal){
                        DrawFeatureGizmo(meshRenderer, material, "_FalloffMode", "_MinRange", "_MaxRange", "_BoxSize", "_BoxOffset", "_BlendDistance", Color.yellow, new Color(0.9f, 0.9f, 0.3f, 1f));
                        drewGlobal = true;
                    }
                }
                if (pro && toggles.GetState("Image Overlay")){
                    if (material.GetFloat("_SSTUseGlobal") == 0)
                        DrawFeatureGizmo(meshRenderer, material, "_SSTFalloffMode", "_SSTMinRange", "_SSTMaxRange", "_SSTBoxSize", "_SSTBoxOffset", "_SSTBlendDistance", Color.white, new Color(0.5f, 0.5f, 0.5f, 1f));
                    else if (!drewGlobal){
                        DrawFeatureGizmo(meshRenderer, material, "_FalloffMode", "_MinRange", "_MaxRange", "_BoxSize", "_BoxOffset", "_BlendDistance", Color.yellow, new Color(0.9f, 0.9f, 0.3f, 1f));
                        drewGlobal = true;
                    }
                }
                if (pro && toggles.GetState("Fog")){
                    if (material.GetFloat("_FogUseGlobal") == 0)
                        DrawFeatureGizmo(meshRenderer, material, "_FogFalloffMode", "_FogMinRange", "_FogMaxRange", "_FogBoxSize", "_FogBoxOffset", "_FogBlendDistance", Color.white, new Color(0.5f, 0.5f, 0.5f, 1f));
                    else if (!drewGlobal){
                        DrawFeatureGizmo(meshRenderer, material, "_FalloffMode", "_MinRange", "_MaxRange", "_BoxSize", "_BoxOffset", "_BlendDistance", Color.yellow, new Color(0.9f, 0.9f, 0.3f, 1f));
                        drewGlobal = true;
                    }
                }
                if (pro && toggles.GetState("Triplanar")){
                    if (material.GetFloat("_TPUseGlobal") == 0)
                        DrawFeatureGizmo(meshRenderer, material, "_TPFalloffMode", "_TPMinRange", "_TPMaxRange", "_TPBoxSize", "_TPBoxOffset", "_TPBlendDistance", Color.white, new Color(0.5f, 0.5f, 0.5f, 1f));
                    else if (!drewGlobal){
                        DrawFeatureGizmo(meshRenderer, material, "_FalloffMode", "_MinRange", "_MaxRange", "_BoxSize", "_BoxOffset", "_BlendDistance", Color.yellow, new Color(0.9f, 0.9f, 0.3f, 1f));
                        drewGlobal = true;
                    }
                }
                if (pro && toggles.GetState("Outline")){
                    if (material.GetFloat("_OLUseGlobal") == 0)
                        DrawFeatureGizmo(meshRenderer, material, "_OLFalloffMode", "_OLMinRange", "_OLMaxRange", "_OLBoxSize", "_OLBoxOffset", "_OLBlendDistance", new Color(1f, 0.647f, 0f, 1f), new Color(1f, 0.847f, 0.2f, 1f));
                    else if (!drewGlobal){
                        DrawFeatureGizmo(meshRenderer, material, "_FalloffMode", "_MinRange", "_MaxRange", "_BoxSize", "_BoxOffset", "_BlendDistance", Color.yellow, new Color(0.9f, 0.9f, 0.3f, 1f));
                        drewGlobal = true;
                    }
                }
            }
        }

        void DoFalloffSettings(TabMaterialEditor me, MaterialProperty useGlobal, MaterialProperty falloffMode, MaterialProperty minRange, MaterialProperty maxRange, MaterialProperty boxSize, MaterialProperty boxOffset, MaterialProperty blendDistance){
            MGUI.PropertyGroup(()=>{
                me.ShaderProperty(useGlobal, Tips.useGlobalFalloffLabel);
                if (useGlobal.floatValue == 0){
                    me.ShaderProperty(falloffMode, Tips.shapeLabel);
                    if (falloffMode.floatValue == 0){
                        me.ShaderProperty(minRange, Tips.minRangeLabel);
                        me.ShaderProperty(maxRange, Tips.maxRangeLabel);
                    }
                    else {
                        MGUI.Vector3Field(boxSize, Tips.boxSizeLabel, false);
                        MGUI.Vector3Field(boxOffset, Tips.boxOffsetLabel, false);
                        me.ShaderProperty(blendDistance, Tips.blendDistanceLabel);
                    }
                }
            });
        }

        public override void OnMaterialPreviewGUI(MaterialEditor materialEditor, Rect r, GUIStyle background){
            MGUI.DoNoPreview(r);
        }

        public override void OnMaterialInteractivePreviewGUI(MaterialEditor materialEditor, Rect r, GUIStyle background){
            MGUI.DoNoPreview(r);
        }

        public override void OnMaterialPreviewSettingsGUI(MaterialEditor materialEditor){}

        public override void OnGUI(MaterialEditor materialEditor, MaterialProperty[] props) {
            TabMaterialEditor me = new TabMaterialEditor(materialEditor);
            Material mat = (Material)me.target;

            if (!me.isVisible)
                return;
            bool isScreenFXPro = MGUI.IsProVersion(mat);
            foreach (var property in GetType().GetFields(bindingFlags)){
                if (property.FieldType == typeof(MaterialProperty))
                    property.SetValue(this, FindProperty(property.Name, props, isScreenFXPro));
            }

            // Add mat to foldout dictionary if it isn't in there yet
            if (!foldouts.ContainsKey(mat))
                foldouts.Add(mat, toggles);

            ApplyMaterialSettings(mat);
            SetBlendMode(mat);
            foreach (Material m in me.targets)
                SetRenderQueue(m);

            string headerText = "SCREEN FX";
            if (isScreenFXPro) headerText += " PRO";
            Rect header = MGUI.DoHeader(headerText);

            if (MGUI.IsMobileBuildTarget()){
                MGUI.DisplayInfo("Screen FX doesn't render on mobile platforms. Its settings show while the build target is PC.");
                MGUI.DoFooter(versionLabel, "ScreenFX-Shader");
                return;
            }

            List<string> depthFeatures = new List<string>();
            if (_DistortionToggle.floatValue == 1 && _DistortionModel.floatValue == 1)
                depthFeatures.Add("Triplanar Distortion");
            if (_BlurToggle.floatValue == 1 && _DoF.floatValue == 1){
                depthFeatures.Add("Depth of Field");
                if (_BlurModel.floatValue == 0 && _BlurDepthAware.floatValue == 1)
                    depthFeatures.Add("Depth Aware Blur");
            }
            if (isScreenFXPro){
                if (_TriplanarToggle.floatValue == 1) depthFeatures.Add("Triplanar");
                if (_OutlineToggle.floatValue == 1) depthFeatures.Add("Outline");
                if (_Fog.floatValue == 1) depthFeatures.Add("Fog");
                if (_DepthBufferToggle.floatValue == 1) depthFeatures.Add("Depth Buffer");
            }
            MGUI.DepthLightButton(header, depthFeatures);

            EditorGUI.BeginChangeCheck(); {

                // Shader Variant
                Foldouts.DoFoldout(foldouts, mat, "Shader Variant", 1, Foldouts.Style.StandardButton);
                if (Foldouts.DoFoldoutButton(MGUI.collapseLabel, 11)) Toggles.CollapseFoldouts(mat, foldouts, 2);
                if (Foldouts.BeginFoldout(foldouts, mat, "Shader Variant")) {
                    MGUI.PropertyGroupParent(()=>{
                        MGUI.PropertyGroup(()=>{
                            // me.ShaderProperty(_MirrorRenderMode, "VRC Mirror");
                            me.ShaderProperty(_CameraRenderMode, Tips.vrcHandheldCameraLabel);
                            me.ShaderProperty(_TimeSource, Tips.timeSourceLabel);
                            EditorGUI.BeginChangeCheck();
                            me.ShaderProperty(_BlendMode, Tips.blendingModeLabel);
                            if (EditorGUI.EndChangeCheck())
                                SetBlendMode(mat);
                            if (_BlendMode.floatValue > 0)
                                me.ShaderProperty(_Opacity, Tips.opacityLabel);
                            if (_BlendMode.floatValue > 1)
                                MGUI.DisplayInfo("Blend modes other than opaque and alpha use the global falloff to fade out the entire material. This is because these blend modes change screen values by default and need to falloff based on something, even when no effects are enabled.");
                        });
                    });
                }
                Foldouts.EndFoldout();

                // Global
                if (Foldouts.DoFoldout(foldouts, mat, "General", Foldouts.Style.Standard)) {
                    MGUI.PropertyGroupParent(()=>{
                        MGUI.PropertyGroup(()=>{
                            me.ShaderProperty(_DisplayGlobalGizmo, Tips.displayRangeGizmosLabel);
                        });
                    });

                    if (Foldouts.DoFoldout(foldouts, mat, "Global Falloff", Foldouts.Style.Thin)) {
                        MGUI.PropertyGroupParent(()=>{
                            MGUI.PropertyGroup(()=>{
                                me.ShaderProperty(_FalloffMode, Tips.shapeLabel);
                                if (_FalloffMode.floatValue == 0){
                                    me.ShaderProperty(_MinRange, Tips.minRangeLabel);
                                    me.ShaderProperty(_MaxRange, Tips.maxRangeLabel);
                                }
                                else {
                                    MGUI.Vector3Field(_BoxSize, Tips.boxSizeLabel, false);
                                    MGUI.Vector3Field(_BoxOffset, Tips.boxOffsetLabel, false);
                                    me.ShaderProperty(_BlendDistance, Tips.blendDistanceLabel);
                                }
                            });
                        });
                    }
                    Foldouts.EndFoldout();
                    MGUI.Space6();
                }
                Foldouts.EndFoldout();

                // Filtering
                if (Foldouts.DoFoldout(foldouts, mat, me, _FilterModel, "Filtering", Foldouts.Style.StandardToggle)) {
                    MGUI.PropertyGroupParent(()=>{
                        MGUI.ToggleGroup(_FilterModel.floatValue == 0);
                        MGUI.PropertyGroup(()=>{
                            me.ShaderProperty(_FilterStrength, Tips.opacityLabel);
                        });
                        DoFalloffSettings(me, _ColorUseGlobal, _ColorFalloffMode, _ColorMinRange, _ColorMaxRange, _ColorBoxSize, _ColorBoxOffset, _ColorBlendDistance);
                        MGUI.PropertyGroup(()=>{
                            me.ShaderProperty(_Color, Tips.tintLabel);
                            if (_AutoShift.floatValue == 0)
                                me.ShaderProperty(_Hue, Tips.hueLabel);
                            else
                                me.ShaderProperty(_AutoShiftSpeed, Tips.shiftSpeedLabel);
                            me.ShaderProperty(_HueMode, Tips.hueModeLabel);
                            me.ShaderProperty(_MonoTint, Tips.monoTintLabel);
                            me.ShaderProperty(_AutoShift, Tips.autoHueShiftLabel);
                        });
                        MGUI.PropertyGroup(()=>{
                            MGUI.Vector3FieldRGB(_RGB, Tips.rgbMultiplierLabel);
                            me.ShaderProperty(_Brightness, Tips.brightnessLabel);
                            me.ShaderProperty(_Contrast, Tips.contrastLabel);
                            me.ShaderProperty(_HDR, Tips.hdrLabel);
                            MGUI.ToggleFloat(me, Tips.imageClampLabel, _ClampToggle, _ClampMax);
                        });
                        MGUI.PropertyGroup(()=>{
                            me.ShaderProperty(_Saturation, Tips.saturationLabel);
                            me.ShaderProperty(_SaturationR, Tips.redSaturationLabel);
                            me.ShaderProperty(_SaturationG, Tips.greenSaturationLabel);
                            me.ShaderProperty(_SaturationB, Tips.blueSaturationLabel);
                        });
                        MGUI.PropertyGroup(()=>{
                            me.ShaderProperty(_Invert, Tips.invertLabel);
                            me.ShaderProperty(_InvertR, Tips.redInversionLabel);
                            me.ShaderProperty(_InvertG, Tips.greenInversionLabel);
                            me.ShaderProperty(_InvertB, Tips.blueInversionLabel);
                        });
                        MGUI.ToggleGroupEnd();
                    });
                }
                Foldouts.EndFoldout();

                // Shake
                if (Foldouts.DoFoldout(foldouts, mat, me, _ShakeToggle, "Shake", Foldouts.Style.StandardToggle)) {
                    MGUI.PropertyGroupParent(()=>{
                        MGUI.ToggleGroup(_ShakeToggle.floatValue == 0);
                        MGUI.PropertyGroup(()=>{
                            me.ShaderProperty(_ShakeModel, Tips.modeLabel);
                        });
                        DoFalloffSettings(me, _ShakeUseGlobal, _ShakeFalloffMode, _ShakeMinRange, _ShakeMaxRange, _ShakeBoxSize, _ShakeBoxOffset, _ShakeBlendDistance);
                        MGUI.PropertyGroup(()=>{
                            if (_ShakeModel.floatValue < 2){
                                me.ShaderProperty(_Amplitude, Tips.amplitudeLabel);
                                me.ShaderProperty(_ShakeSpeedX, Tips.speedXLabel);
                                me.ShaderProperty(_ShakeSpeedY, Tips.speedYLabel);
                            }
                            if (_ShakeModel.floatValue == 2){
                                me.TexturePropertySingleLine(Tips.noiseTextureLabel, _ShakeNoiseTex);
                                me.ShaderProperty(_Amplitude, Tips.amplitudeLabel);
                                me.ShaderProperty(_ShakeSpeedXY, Tips.speedLabel);
                            }
                        });
                        MGUI.ToggleGroupEnd();
                    });
                }
                Foldouts.EndFoldout();

                // Distortion
                if (Foldouts.DoFoldout(foldouts, mat, me, _DistortionToggle, "Distortion", Foldouts.Style.StandardToggle)) {
                    MGUI.PropertyGroupParent(()=>{
                        MGUI.ToggleGroup(_DistortionToggle.floatValue == 0);
                        MGUI.PropertyGroup(()=>{
                            me.ShaderProperty(_DistortionModel, Tips.modeLabel);
                        });
                        DoFalloffSettings(me, _DistortionUseGlobal, _DistortionFalloffMode, _DistortionMinRange, _DistortionMaxRange, _DistortionBoxSize, _DistortionBoxOffset, _DistortionBlendDistance);
                        MGUI.PropertyGroup(()=>{
                            me.TexturePropertySingleLine(Tips.normalMapLabel, _NormalMap);
                            me.TextureScaleOffsetProperty(_NormalMap);
                            me.ShaderProperty(_DistortionStr, Tips.strengthLabel);
                            me.ShaderProperty(_DistortionSpeed, Tips.speedLabel);
                        });
                        if (_DistortionModel.floatValue == 1){
                            MGUI.PropertyGroup(()=>{
                                me.ShaderProperty(_DistortionRadius, Tips.radiusLabel);
                                me.ShaderProperty(_DistortionFade, Tips.fadeLabel);
                                me.ShaderProperty(_DistortionP2O, Tips.playerToObjectLabel);
                            });
                        }
                        MGUI.ToggleGroupEnd();
                    });
                }
                Foldouts.EndFoldout();

                // Blur
                if (Foldouts.DoFoldout(foldouts, mat, me, _BlurToggle, "Blur", Foldouts.Style.StandardToggle)) {
                    MGUI.PropertyGroupParent(()=>{
                        MGUI.ToggleGroup(_BlurToggle.floatValue == 0);
                        MGUI.PropertyGroup(()=>{
                            me.ShaderProperty(_BlurModel, Tips.modeLabel);
                            if (_BlurModel.floatValue == 0)
                                me.ShaderProperty(_PixelBlurSamples, Tips.samplesLabel);
                        });
                        DoFalloffSettings(me, _BlurUseGlobal, _BlurFalloffMode, _BlurMinRange, _BlurMaxRange, _BlurBoxSize, _BlurBoxOffset, _BlurBlendDistance);
                        MGUI.PropertyGroup(()=>{
                            me.ShaderProperty(_BlurOpacity, Tips.opacityLabel);
                            me.ShaderProperty(_BlurStr, Tips.strengthLabel);
                            if (_BlurModel.floatValue == 2){
                                me.ShaderProperty(_BlurSamples, Tips.radialSamplesLabel);
                                me.ShaderProperty(_BlurRadius, Tips.radiusLabel);
                            }
                            me.ShaderProperty(_PixelationStr, Tips.pixelationLabel);
                            me.ShaderProperty(_RippleGridStr, Tips.rippleGridLabel);
                            if (_BlurModel.floatValue == 2){
                                me.ShaderProperty(_DoF, Tips.depthOfFieldLabel);
                                if (_DoF.floatValue == 1){
                                    MGUI.PropertyGroup(()=>{
                                        me.ShaderProperty(_DoFRadius, Tips.radiusLabel);
                                        me.ShaderProperty(_DoFFade, Tips.fadeLabel);
                                        me.ShaderProperty(_DoFP2O, Tips.playerToObjectLabel);
                                    });
                                }
                            }
                        });
                        MGUI.PropertyGroup(_BlurModel.floatValue != 2, ()=>{
                            if (_BlurModel.floatValue != 2){
                                me.ShaderProperty(_DoF, Tips.depthOfFieldLabel);
                                if (_DoF.floatValue == 1){
                                    MGUI.PropertyGroup(()=>{
                                        me.ShaderProperty(_DoFRadius, Tips.radiusLabel);
                                        me.ShaderProperty(_DoFFade, Tips.fadeLabel);
                                        me.ShaderProperty(_DoFP2O, Tips.playerToObjectLabel);
                                        if (_BlurModel.floatValue == 0)
                                            me.ShaderProperty(_BlurDepthAware, Tips.depthAwareLabel);
                                    });
                                }
                                me.ShaderProperty(_BlurY, Tips.yAxisOnlyLabel);
                                me.ShaderProperty(_RGBSplit, Tips.chromaticAberrationLabel);
                            }
                            if (_BlurModel.floatValue == 0)
                                me.ShaderProperty(_CrushBlur, Tips.crushLabel);
                        });
                        MGUI.ToggleGroupEnd();
                    });
                }
                Foldouts.EndFoldout();

                // Noise
                if (Foldouts.DoFoldout(foldouts, mat, me, _NoiseMode, "Noise", Foldouts.Style.StandardToggle)) {
                    MGUI.PropertyGroupParent(()=>{
                        MGUI.ToggleGroup(_NoiseMode.floatValue == 0);
                        MGUI.PropertyGroup(()=>{
                            me.ShaderProperty(_NoiseStrength, Tips.opacityLabel);
                        });
                        DoFalloffSettings(me, _NoiseUseGlobal, _NoiseFalloffMode, _NoiseMinRange, _NoiseMaxRange, _NoiseBoxSize, _NoiseBoxOffset, _NoiseBlendDistance);
                        MGUI.PropertyGroup(()=>{
                            me.ShaderProperty(_Noise, Tips.noiseGrayscaleLabel);
                            MGUI.Vector3FieldRGB(_NoiseRGB, Tips.noiseRGBLabel);
                            me.ShaderProperty(_ScanLine, Tips.scanLinesLabel);
                            MGUI.PropertyGroup(()=>{
                                me.ShaderProperty(_ScanLineThick, Tips.barThicknessLabel);
                                me.ShaderProperty(_ScanLineSpeed, Tips.scrollSpeedLabel);
                            });
                        });
                        MGUI.ToggleGroupEnd();
                    });
                }
                Foldouts.EndFoldout();

                if (isScreenFXPro){
                    if (Foldouts.DoFoldout(foldouts, mat, me, _ZoomToggle, "Zoom", Foldouts.Style.StandardToggle)) {
                        MGUI.PropertyGroupParent(()=>{
                            MGUI.ToggleGroup(_ZoomToggle.floatValue == 0);
                            MGUI.PropertyGroup(()=>{
                                me.ShaderProperty(_Zoom, Tips.modeLabel);
                            });
                            DoFalloffSettings(me, _ZoomUseGlobal, _ZoomFalloffMode, _ZoomMinRange, _ZoomMaxRange, _ZoomBoxSize, _ZoomBoxOffset, _ZoomBlendDistance);
                            MGUI.PropertyGroup(()=>{
                                if (_Zoom.floatValue == 1){
                                    me.ShaderProperty(_ZoomStrR, Tips.redLabel);
                                    me.ShaderProperty(_ZoomStrG, Tips.greenLabel);
                                    me.ShaderProperty(_ZoomStrB, Tips.blueLabel);
                                }
                                else me.ShaderProperty(_ZoomStr, Tips.strengthLabel);
                            });
                            MGUI.ToggleGroupEnd();
                        });
                    }
                    Foldouts.EndFoldout();
                    
                    // Screenspace Texture Overlay
                    if (Foldouts.DoFoldout(foldouts, mat, me, _SSTToggle, "Image Overlay", Foldouts.Style.StandardToggle)) {
                        MGUI.PropertyGroupParent(()=>{
                            MGUI.ToggleGroup(_SSTToggle.floatValue == 0);
                            MGUI.PropertyGroup(()=>{
                                me.ShaderProperty(_SST, Tips.modeLabel);
                            });
                            DoFalloffSettings(me, _SSTUseGlobal, _SSTFalloffMode, _SSTMinRange, _SSTMaxRange, _SSTBoxSize, _SSTBoxOffset, _SSTBlendDistance);
                            MGUI.PropertyGroup(()=>{
                                if (_SST.floatValue != 2){
                                    me.TexturePropertySingleLine(Tips.textureLabel, _ScreenTex, _SSTColor, _SSTBlend);
                                }
                                else {
                                    me.TexturePropertySingleLine(Tips.normalMapLabel, _ScreenTex);
                                    me.ShaderProperty(_SSTAnimatedDist, Tips.strengthLabel);
                                }
                                if (_SST.floatValue > 0){
                                    me.ShaderProperty(_SSTColumnsX, Tips.columnsXLabel);
                                    me.ShaderProperty(_SSTRowsY, Tips.rowsYLabel);
                                    MGUI.CustomToggleSlider(Tips.frameLabel, _ManualScrub, _ScrubPos, 0f, (_SSTColumnsX.floatValue*_SSTRowsY.floatValue)-1);
                                    MGUI.ToggleGroup(_ManualScrub.floatValue == 1);
                                    me.ShaderProperty(_SSTAnimationSpeed, Tips.fpsLabel);
                                    MGUI.ToggleGroupEnd();
                                }
                            });
                            MGUI.PropertyGroup(()=>{
                                me.ShaderProperty(_SSTScale, Tips.scaleLabel);
                                me.ShaderProperty(_SSTWidth, Tips.widthLabel);
                                me.ShaderProperty(_SSTHeight, Tips.heightLabel);
                                me.ShaderProperty(_SSTLR, Tips.leftRightLabel);
                                me.ShaderProperty(_SSTUD, Tips.downUpLabel);
                            });
                            MGUI.ToggleGroupEnd();
                        });
                    }
                    Foldouts.EndFoldout();

                    // Triplanar Mapping
                    if (Foldouts.DoFoldout(foldouts, mat, me, _TriplanarToggle, "Triplanar", Foldouts.Style.StandardToggle)) {
                        MGUI.PropertyGroupParent(()=>{
                            MGUI.ToggleGroup(_TriplanarToggle.floatValue == 0);
                            MGUI.PropertyGroup(()=>{
                                me.ShaderProperty(_Triplanar, Tips.modeLabel);
                            });
                            DoFalloffSettings(me, _TPUseGlobal, _TPFalloffMode, _TPMinRange, _TPMaxRange, _TPBoxSize, _TPBoxOffset, _TPBlendDistance);
                            MGUI.PropertyGroup(()=>{
                                me.TexturePropertySingleLine(Tips.textureLabel, _TPTexture, _TPColor);
                                if (_TPTexture.textureValue){
                                    MGUI.TextureSO(me, _TPTexture);
                                    MGUI.SpaceN2();
                                    MGUI.Vector3Field(_TPScroll, Tips.scrollSpeedLabel, false);
                                    MGUI.Space4();
                                }
                                me.TexturePropertySingleLine(Tips.noiseTextureLabel, _TPNoiseTex);
                                if (_TPNoiseTex.textureValue){          
                                    MGUI.TextureSO(me, _TPNoiseTex);
                                    MGUI.SpaceN2();
                                    MGUI.Vector3Field(_TPNoiseScroll, Tips.scrollSpeedLabel, false);
                                }
                            });
                            MGUI.PropertyGroup(()=>{
                                me.ShaderProperty(_TPRadius, Tips.radiusLabel);
                                if (_Triplanar.floatValue == 1){
                                    me.ShaderProperty(_TPScanFade, Tips.fadeLabel);
                                    me.ShaderProperty(_TPThickness, Tips.thicknessLabel);
                                    me.ShaderProperty(_TPNoise, Tips.noiseLabel);
                                }
                                else me.ShaderProperty(_TPFade, Tips.fadeLabel);
                                me.ShaderProperty(_TPP2O, Tips.playerToObjectLabel);
                            });
                            MGUI.ToggleGroupEnd();
                        });
                    }
                    Foldouts.EndFoldout();

                    // Outline
                    if (Foldouts.DoFoldout(foldouts, mat, me, _OutlineToggle, "Outline", Foldouts.Style.StandardToggle)) {
                        MGUI.PropertyGroupParent(()=>{
                            MGUI.ToggleGroup(_OutlineToggle.floatValue == 0);
                            MGUI.PropertyGroup(()=>{
                                me.ShaderProperty(_OutlineType, Tips.modeLabel);
                                me.ShaderProperty(_OutlineCubeToggle, Tips.colorSourceLabel);
                            });
                                DoFalloffSettings(me, _OLUseGlobal, _OLFalloffMode, _OLMinRange, _OLMaxRange, _OLBoxSize, _OLBoxOffset, _OLBlendDistance);
                                if (_OutlineType.floatValue == 0){
                                    MGUI.PropertyGroup(()=>{
                                        me.ShaderProperty(_OutlineAltEnable, Tips.enableMixTintLabel);
                                        me.ShaderProperty(_SobelClearInner, Tips.removeInnerShadingLabel);
                                    });
                                }
                                MGUI.PropertyGroup(()=>{
                                if (_OutlineType.floatValue == 1)
                                    me.ShaderProperty(_AuraSampleCount, Tips.samplesLabel);
                                me.ShaderProperty(_OutlineHueShiftAuto, Tips.autoHueShiftLabel);
                                if (_OutlineHueShiftAuto.floatValue == 1){
                                    me.ShaderProperty(_OutlineHueShiftSpeed, Tips.shiftSpeedLabel);
                                }
                                else {
                                    me.ShaderProperty(_OutlineHueShift, Tips.hueLabel);
                                }
                                if (_OutlineCubeToggle.floatValue == 0){
                                    me.TexturePropertySingleLine(Tips.baseLineTintLabel, _OutlineTex, _OutlineCol);
                                    if (_OutlineTex.textureValue)
                                        MGUI.Vector2Field(_OutlineTexCoord, Tips.coordinatesLabel);
                                }
                                else {
                                    me.TexturePropertySingleLine(Tips.baseCubemapLabel, _OutlineCube, _OutlineCol);
                                    if (_OutlineCube.textureValue){
                                        MGUI.PropertyGroup(()=>{
                                            MGUI.SpaceN2();
                                            MGUI.Vector3Field(_CubeRotate, _AutoRotate.floatValue == 1 ? Tips.speedLabel : Tips.rotationLabel, false);
                                            me.ShaderProperty(_AutoRotate, Tips.autoRotateLabel);
                                            MGUI.SpaceN2();
                                        });
                                        MGUI.Space6();
                                    }
                                }
                                if (_OutlineType.floatValue == 0 && _OutlineAltEnable.floatValue == 1){
                                    if (_OutlineCubeToggle.floatValue == 0){
                                        me.TexturePropertySingleLine(Tips.mixLineTintLabel, _OutlineTexAlt, _OutlineColAlt);
                                        if (_OutlineTexAlt.textureValue)
                                            MGUI.Vector2Field(_OutlineTexCoordAlt, Tips.coordinatesLabel);
                                    }
                                    else {
                                        me.TexturePropertySingleLine(Tips.mixCubemapLabel, _OutlineCubeAlt, _OutlineColAlt);
                                        if (_OutlineCubeAlt.textureValue){
                                            MGUI.PropertyGroup(()=>{
                                                MGUI.SpaceN2();
                                                MGUI.Vector3Field(_CubeRotateAlt, _AutoRotateAlt.floatValue == 1 ? Tips.speedLabel : Tips.rotationLabel, false);
                                                me.ShaderProperty(_AutoRotateAlt, Tips.autoRotateLabel);
                                                MGUI.SpaceN2();
                                            });
                                            MGUI.Space6();
                                        }
                                    }
                                }
                                if (_OutlineCubeToggle.floatValue == 0){
                                    me.ShaderProperty(_BackgroundCol, Tips.backgroundTintLabel);
                                }
                                else {
                                    me.TexturePropertySingleLine(Tips.backgroundCubemapLabel, _OutlineBackgroundCube, _BackgroundCol);
                                    if (_OutlineBackgroundCube.textureValue){
                                        MGUI.PropertyGroup(()=>{
                                            MGUI.SpaceN2();
                                            MGUI.Vector3Field(_CubeRotateBG, _AutoRotateBG.floatValue == 1 ? Tips.speedLabel : Tips.rotationLabel, false);
                                            me.ShaderProperty(_AutoRotateBG, Tips.autoRotateLabel);
                                            MGUI.SpaceN2();
                                        });
                                        MGUI.Space6();
                                    }
                                }
                                if (_OutlineType.floatValue == 0){
                                    me.ShaderProperty(_OutlineThiccS, Tips.thicknessLabel);
                                    me.ShaderProperty(_OutlineThresh, Tips.baseStrengthLabel);
                                    if (_OutlineAltEnable.floatValue == 1){
                                        me.ShaderProperty(_OutlineThreshAlt, Tips.mixStrengthLabel);
                                    }
                                }
                                else if (_OutlineType.floatValue == 1){
                                    me.ShaderProperty(_AuraStr, Tips.thicknessLabel);
                                    me.ShaderProperty(_AuraFade, Tips.fadeLabel);
                                }
                            });
                            MGUI.ToggleGroupEnd();
                        });
                    }
                    Foldouts.EndFoldout();

                    // Fog
                    if (Foldouts.DoFoldout(foldouts, mat, me, _Fog, "Fog", Foldouts.Style.StandardToggle)) {
                        MGUI.PropertyGroupParent(()=>{
                            MGUI.ToggleGroup(_Fog.floatValue == 0);
                            DoFalloffSettings(me, _FogUseGlobal, _FogFalloffMode, _FogMinRange, _FogMaxRange, _FogBoxSize, _FogBoxOffset, _FogBlendDistance);
                            MGUI.PropertyGroup(()=>{
                                me.ShaderProperty(_FogColor, Tips.colorLabel);
                                me.ShaderProperty(_FogRadius, Tips.radiusLabel);
                                me.ShaderProperty(_FogFade, Tips.fadeLabel);
                                me.ShaderProperty(_FogP2O, Tips.playerToObjectLabel);
                                me.ShaderProperty(_FogSafeZone, Tips.safeZoneLabel);
                                if (_FogSafeZone.floatValue == 1){
                                    MGUI.PropertyGroup(()=>{	
                                        me.ShaderProperty(_FogSafeRadius, Tips.visionRadiusLabel);
                                        me.ShaderProperty(_FogSafeMaxRange, Tips.outerPerimeterLabel);
                                        me.ShaderProperty(_FogSafeOpacity, Tips.opacityLabel);
                                    });
                                }
                                // me.ShaderProperty(_HeightFalloff, "Height Falloff");
                                // if (_HeightFalloff.floatValue == 1){
                                // 	MGUI.PropertyGroup(()=>{
                                // 		me.ShaderProperty(_FogHeightMin, "Min Height");
                                // 		me.ShaderProperty(_FogHeightMax, "Max Height");
                                // 	});
                                // }
                            });
                            MGUI.ToggleGroupEnd();
                        });
                    }
                    Foldouts.EndFoldout();

                    // Misc
                    if (Foldouts.DoFoldout(foldouts, mat, "Misc", Foldouts.Style.Standard)) {
                        MGUI.Space6();
                        if (Foldouts.DoFoldout(foldouts, mat, me, _Letterbox, "Letterbox", Foldouts.Style.ThinToggle)){
                            MGUI.PropertyGroupParent(()=>{
                                MGUI.ToggleGroup(_Letterbox.floatValue == 0);
                                MGUI.PropertyGroup(()=>{
                                    me.ShaderProperty(_UseZoomFalloff, Tips.useZoomFalloffLabel);
                                    me.ShaderProperty(_LetterboxStr, Tips.barWidthLabel);
                                });
                                MGUI.ToggleGroupEnd();
                            });
                        }
                        Foldouts.EndFoldout();

                        if (Foldouts.DoFoldout(foldouts, mat, me, _Pulse, "Pulse", Foldouts.Style.ThinToggle)){
                            MGUI.PropertyGroupParent(()=>{
                                MGUI.ToggleGroup(_Pulse.floatValue == 0);
                                MGUI.PropertyGroup(()=>{
                                    me.ShaderProperty(_WaveForm, Tips.waveformLabel);
                                    MGUI.ToggleGroup(_WaveForm.floatValue == 0);
                                    me.ShaderProperty(_PulseColor, Tips.includeFilteringLabel);
                                    me.ShaderProperty(_PulseSpeed, Tips.speedLabel);
                                    MGUI.ToggleGroupEnd();
                                });
                                MGUI.ToggleGroupEnd();
                            });
                        }
                        Foldouts.EndFoldout();

                        if (Foldouts.DoFoldout(foldouts, mat, me, _Shift, "UV Manipulation", Foldouts.Style.ThinToggle)){
                            MGUI.PropertyGroupParent(()=>{
                                MGUI.ToggleGroup(_Shift.floatValue == 0);
                                MGUI.PropertyGroup(()=>{
                                    me.ShaderProperty(_InvertX, Tips.invertXLabel);
                                    me.ShaderProperty(_InvertY, Tips.invertYLabel);
                                    me.ShaderProperty(_ShiftX, Tips.shiftXLabel);
                                    me.ShaderProperty(_ShiftY, Tips.shiftYLabel);
                                });
                                MGUI.ToggleGroupEnd();
                            });
                        }
                        Foldouts.EndFoldout();

                        if (Foldouts.DoFoldout(foldouts, mat, me, _RoundingToggle, "Rounding", Foldouts.Style.ThinToggle)){
                            MGUI.PropertyGroupParent(()=>{
                                MGUI.ToggleGroup(_RoundingToggle.floatValue == 0);
                                MGUI.PropertyGroup(()=>{
                                    me.ShaderProperty(_RoundingOpacity, Tips.opacityLabel);
                                    me.ShaderProperty(_Rounding, Tips.precisionLabel);
                                });
                                MGUI.ToggleGroupEnd();
                            });
                        }
                        Foldouts.EndFoldout();

                        if (Foldouts.DoFoldout(foldouts, mat, me, _NMFToggle, "Normal Map Filter", Foldouts.Style.ThinToggle)){
                            MGUI.PropertyGroupParent(()=>{
                                MGUI.ToggleGroup(_NMFToggle.floatValue == 0);
                                MGUI.PropertyGroup(()=>{
                                    me.ShaderProperty(_NMFOpacity, Tips.opacityLabel);
                                    me.ShaderProperty(_NormalMapFilter, Tips.strengthLabel);
                                });
                                MGUI.ToggleGroupEnd();
                            });
                        }
                        Foldouts.EndFoldout();

                        if (Foldouts.DoFoldout(foldouts, mat, me, _DepthBufferToggle, "Depth Buffer", Foldouts.Style.ThinToggle)){
                            MGUI.PropertyGroupParent(()=>{
                                MGUI.ToggleGroup(_DepthBufferToggle.floatValue == 0);
                                MGUI.PropertyGroup(()=>{
                                    me.ShaderProperty(_DBOpacity, Tips.opacityLabel);
                                    me.ShaderProperty(_DBColor, Tips.tintLabel);
                                });
                                MGUI.ToggleGroupEnd();
                            });
                        }
                        Foldouts.EndFoldout();

                        if (Foldouts.DoFoldout(foldouts, mat, me, _SobelFilterToggle, "Sobel Filter", Foldouts.Style.ThinToggle)){
                            MGUI.PropertyGroupParent(()=>{
                                MGUI.ToggleGroup(_SobelFilterToggle.floatValue == 0);
                                MGUI.PropertyGroup(()=>{
                                    me.ShaderProperty(_SobelFilterColor, Tips.lineColorLabel);
                                    me.ShaderProperty(_SobelFilterBackgroundColor, Tips.backgroundColorLabel);
                                    me.ShaderProperty(_SobelFilterOpacity, Tips.opacityLabel);
                                });
                                MGUI.ToggleGroupEnd();
                            });
                        }
                        Foldouts.EndFoldout();
                        MGUI.Space6();
                    }
                    Foldouts.EndFoldout();
                }
    
                // Audio Link
                if (Foldouts.DoFoldout(foldouts, mat, me, _AudioLinkToggle, "Audio Link", Foldouts.Style.StandardToggle)) {
                    MGUI.ToggleGroup(_AudioLinkToggle.floatValue == 0);
                    MGUI.PropertyGroupParent(()=>{
                        MGUI.PropertyGroup(()=>{
                            me.ShaderProperty(_AudioLinkStrength, Tips.strengthLabel);
                            MGUI.SliderMinMax(_AudioLinkMin, _AudioLinkMax, 0f, 2f, Tips.remapLabel, 1);
                        });
                    });

                    if (Foldouts.DoFoldout(foldouts, mat, "Filtering ", Foldouts.Style.Thin)){
                        MGUI.PropertyGroupParent(()=>{
                            MGUI.PropertyGroup(()=>{
                                me.ShaderProperty(_AudioLinkFilteringBand, Tips.bandLabel);
                                me.ShaderProperty(_AudioLinkFilteringStrength, Tips.strengthLabel);
                                MGUI.SliderMinMax(_AudioLinkFilteringMin, _AudioLinkFilteringMax, 0f, 2f, Tips.remapLabel, 1);
                            });
                        });
                    }
                    Foldouts.EndFoldout();

                    if (Foldouts.DoFoldout(foldouts, mat, "Shake ", Foldouts.Style.Thin)){
                        MGUI.PropertyGroupParent(()=>{
                            MGUI.PropertyGroup(()=>{
                                me.ShaderProperty(_AudioLinkShakeBand, Tips.bandLabel);
                                me.ShaderProperty(_AudioLinkShakeStrength, Tips.strengthLabel);
                                MGUI.SliderMinMax(_AudioLinkShakeMin, _AudioLinkShakeMax, 0f, 2f, Tips.remapLabel, 1);
                            });
                        });
                    }
                    Foldouts.EndFoldout();

                    if (Foldouts.DoFoldout(foldouts, mat, "Distortion ", Foldouts.Style.Thin)){
                        MGUI.PropertyGroupParent(()=>{
                            MGUI.PropertyGroup(()=>{
                                me.ShaderProperty(_AudioLinkDistortionBand, Tips.bandLabel);
                                me.ShaderProperty(_AudioLinkDistortionStrength, Tips.strengthLabel);
                                MGUI.SliderMinMax(_AudioLinkDistortionMin, _AudioLinkDistortionMax, 0f, 2f, Tips.remapLabel, 1);
                            });
                        });
                    }
                    Foldouts.EndFoldout();

                    if (Foldouts.DoFoldout(foldouts, mat, "Blur ", Foldouts.Style.Thin)){
                        MGUI.PropertyGroupParent(()=>{
                            MGUI.PropertyGroup(()=>{
                                me.ShaderProperty(_AudioLinkBlurBand, Tips.bandLabel);
                                me.ShaderProperty(_AudioLinkBlurStrength, Tips.strengthLabel);
                                MGUI.SliderMinMax(_AudioLinkBlurMin, _AudioLinkBlurMax, 0f, 2f, Tips.remapLabel, 1);
                            });
                        });
                    }
                    Foldouts.EndFoldout();

                    if (Foldouts.DoFoldout(foldouts, mat, "Noise ", Foldouts.Style.Thin)){
                        MGUI.PropertyGroupParent(()=>{
                            MGUI.PropertyGroup(()=>{
                                me.ShaderProperty(_AudioLinkNoiseBand, Tips.bandLabel);
                                me.ShaderProperty(_AudioLinkNoiseStrength, Tips.strengthLabel);
                                MGUI.SliderMinMax(_AudioLinkNoiseMin, _AudioLinkNoiseMax, 0f, 2f, Tips.remapLabel, 1);
                            });
                        });
                    }
                    Foldouts.EndFoldout();

                    if (isScreenFXPro){
                        if (Foldouts.DoFoldout(foldouts, mat, "Zoom ", Foldouts.Style.Thin)){
                            MGUI.PropertyGroupParent(()=>{
                                MGUI.PropertyGroup(()=>{
                                    me.ShaderProperty(_AudioLinkZoomBand, Tips.bandLabel);
                                    me.ShaderProperty(_AudioLinkZoomStrength, Tips.strengthLabel);
                                    MGUI.SliderMinMax(_AudioLinkZoomMin, _AudioLinkZoomMax, 0f, 2f, Tips.remapLabel, 1);
                                });
                            });
                        }
                        Foldouts.EndFoldout();

                        if (Foldouts.DoFoldout(foldouts, mat, "Image Overlay ", Foldouts.Style.Thin)){
                            MGUI.PropertyGroupParent(()=>{
                                MGUI.PropertyGroup(()=>{
                                    me.ShaderProperty(_AudioLinkSSTBand, Tips.bandLabel);
                                    me.ShaderProperty(_AudioLinkSSTStrength, Tips.strengthLabel);
                                    MGUI.SliderMinMax(_AudioLinkSSTMin, _AudioLinkSSTMax, 0f, 2f, Tips.remapLabel, 1);
                                });
                            });
                        }
                        Foldouts.EndFoldout();

                        if (Foldouts.DoFoldout(foldouts, mat, "Fog ", Foldouts.Style.Thin)){
                            MGUI.PropertyGroupParent(()=>{
                                MGUI.PropertyGroup(()=>{
                                    me.ShaderProperty(_AudioLinkFogBand, Tips.bandLabel);
                                    me.ShaderProperty(_AudioLinkFogOpacity, Tips.opacityLabel);
                                    me.ShaderProperty(_AudioLinkFogRadius, Tips.radiusLabel);
                                    MGUI.SliderMinMax(_AudioLinkFogMin, _AudioLinkFogMax, 0f, 2f, Tips.remapLabel, 1);
                                });
                            });
                        }
                        Foldouts.EndFoldout();

                        if (Foldouts.DoFoldout(foldouts, mat, "Triplanar ", Foldouts.Style.Thin)){
                            MGUI.PropertyGroupParent(()=>{
                                MGUI.PropertyGroup(()=>{
                                    me.ShaderProperty(_AudioLinkTriplanarBand, Tips.bandLabel);
                                    me.ShaderProperty(_AudioLinkTriplanarOpacity, Tips.opacityLabel);
                                    me.ShaderProperty(_AudioLinkTriplanarRadius, Tips.radiusLabel);
                                    MGUI.SliderMinMax(_AudioLinkTriplanarMin, _AudioLinkTriplanarMax, 0f, 2f, Tips.remapLabel, 1);
                                });
                            });
                        }
                        Foldouts.EndFoldout();

                        if (Foldouts.DoFoldout(foldouts, mat, "Outline ", Foldouts.Style.Thin)){
                            MGUI.Space2();
                            if (Foldouts.DoFoldout(foldouts, mat, "Thickness", Foldouts.Style.ThinShort)) {
                                MGUI.PropertyGroupParent(()=>{
                                    MGUI.PropertyGroup(()=>{
                                        me.ShaderProperty(_AudioLinkOutlineBand, Tips.bandLabel);
                                        me.ShaderProperty(_AudioLinkOutlineStrength, Tips.strengthLabel);
                                        MGUI.SliderMinMax(_AudioLinkOutlineMin, _AudioLinkOutlineMax, 0f, 2f, Tips.remapLabel, 1);
                                    });
                                });
                            }
                            Foldouts.EndFoldout();

                            if (Foldouts.DoFoldout(foldouts, mat, "Base Line Opacity", Foldouts.Style.ThinShort)) {
                                MGUI.PropertyGroupParent(()=>{
                                    MGUI.PropertyGroup(()=>{
                                        me.ShaderProperty(_AudioLinkOutlineColBand, Tips.bandLabel);
                                        me.ShaderProperty(_AudioLinkOutlineColStrength, Tips.strengthLabel);
                                        MGUI.SliderMinMax(_AudioLinkOutlineColMin, _AudioLinkOutlineColMax, 0f, 2f, Tips.remapLabel, 1);
                                    });
                                });
                            }
                            Foldouts.EndFoldout();

                            if (Foldouts.DoFoldout(foldouts, mat, "Mix Line Opacity", Foldouts.Style.ThinShort)) {
                                MGUI.PropertyGroupParent(()=>{
                                    MGUI.PropertyGroup(()=>{
                                        me.ShaderProperty(_AudioLinkOutlineMixBand, Tips.bandLabel);
                                        me.ShaderProperty(_AudioLinkOutlineMixStrength, Tips.strengthLabel);
                                        MGUI.SliderMinMax(_AudioLinkOutlineMixMin, _AudioLinkOutlineMixMax, 0f, 2f, Tips.remapLabel, 1);
                                    });
                                });
                            }
                            Foldouts.EndFoldout();
                            MGUI.Space2();
                        }
                        Foldouts.EndFoldout();

                        if (Foldouts.DoFoldout(foldouts, mat, "Misc ", Foldouts.Style.Thin)){
                            MGUI.PropertyGroupParent(()=>{
                                MGUI.PropertyGroup(()=>{
                                    me.ShaderProperty(_AudioLinkMiscBand, Tips.bandLabel);
                                    me.ShaderProperty(_AudioLinkMiscStrength, Tips.strengthLabel);
                                    MGUI.SliderMinMax(_AudioLinkMiscMin, _AudioLinkMiscMax, 0f, 2f, Tips.remapLabel, 1);
                                });
                            });
                        }
                        Foldouts.EndFoldout();
                    }
                    MGUI.ToggleGroupEnd();
                    MGUI.Space6();
                }
                Foldouts.EndFoldout();

                // Render Settings
                if (Foldouts.DoFoldout(foldouts, mat, "Render Settings", Foldouts.Style.Standard)) {
                    MGUI.PropertyGroupParent(()=>{
                        MGUI.PropertyGroup(()=>{
                            _QueueOffset.floatValue = (int)_QueueOffset.floatValue;
                            me.ShaderProperty(_QueueOffset, Tips.queueOffsetLabel);
                            MGUI.SpaceN1();
                            MGUI.DummyProperty(Tips.renderQueueLabel, mat.renderQueue.ToString());
                        });
                    });
                }
                Foldouts.EndFoldout();
            }
            MGUI.DoFooter(versionLabel, "ScreenFX-Shader");
        }

        public void SyncToBuildTarget(Material mat, bool mobile){
            SetPasses(mat, mobile);
        }

        public void OnAfterMaterialUpgraded(Material mat){
            ApplyMaterialSettings(mat);
            SetBlendMode(mat);
            SetRenderQueue(mat);
        }

        static void SetPasses(Material mat, bool mobile){
            bool isProVersion = MGUI.IsProVersion(mat);
            bool zoom = isProVersion && mat.GetInt("_ZoomToggle") == 1;
            bool overlay = isProVersion && (mat.GetInt("_SSTToggle") == 1 || mat.GetInt("_Letterbox") > 0);
            bool overlayInMainPass = overlay && !zoom && mat.GetInt("_BlendMode") == 0;
            mat.SetShaderPassEnabled("ForwardBase", !mobile);
            mat.SetShaderPassEnabled("Always", (zoom || (overlay && !overlayInMainPass)) && !mobile);
            if (isProVersion)
                mat.SetInt("_OverlayInMainPass", overlayInMainPass ? 1 : 0);
        }

        static void ApplyMaterialSettings(Material mat){
            bool isProVersion = MGUI.IsProVersion(mat);
            bool zoomToggle = isProVersion && mat.GetInt("_ZoomToggle") == 1;
            int zoomMode = isProVersion ? mat.GetInt("_Zoom") : 0;
            bool sstToggle = isProVersion && mat.GetInt("_SSTToggle") == 1;
            int sstMode = isProVersion ? mat.GetInt("_SST") : 0;

            if (isProVersion){
                Texture screenTex = mat.GetTexture("_ScreenTex");
                mat.SetInt("_SSTRepeat", screenTex != null && screenTex.wrapModeU != TextureWrapMode.Clamp ? 1 : 0);
            }

            MGUI.SetKeyword(mat, "_COLOR_ON", mat.GetInt("_FilterModel") > 0);
            MGUI.SetKeyword(mat, "_SHAKE_ON", mat.GetInt("_ShakeToggle") == 1);
            MGUI.SetKeyword(mat, "_DISTORTION_ON", mat.GetInt("_DistortionToggle") == 1 && mat.GetInt("_DistortionModel") == 0);
            MGUI.SetKeyword(mat, "_DISTORTION_WORLD_ON", mat.GetInt("_DistortionToggle") == 1 && mat.GetInt("_DistortionModel") == 1);
            MGUI.SetKeyword(mat, "_BLUR_PIXEL_ON", mat.GetInt("_BlurToggle") == 1 && mat.GetInt("_BlurModel") == 0);
            MGUI.SetKeyword(mat, "_BLUR_DITHER_ON", mat.GetInt("_BlurToggle") == 1 && mat.GetInt("_BlurModel") == 1);
            MGUI.SetKeyword(mat, "_BLUR_RADIAL_ON", mat.GetInt("_BlurToggle") == 1 && mat.GetInt("_BlurModel") == 2);
            MGUI.SetKeyword(mat, "_BLUR_Y_ON", mat.GetInt("_BlurY") == 1);
            MGUI.SetKeyword(mat, "_CHROMATIC_ABBERATION_ON", mat.GetInt("_RGBSplit") == 1);
            MGUI.SetKeyword(mat, "_DOF_ON", mat.GetInt("_DoF") == 1);
            MGUI.SetKeyword(mat, "_ZOOM_ON", zoomToggle && zoomMode == 0 && isProVersion);
            MGUI.SetKeyword(mat, "_ZOOM_RGB_ON", zoomToggle && zoomMode == 1 && isProVersion);
            MGUI.SetKeyword(mat, "_IMAGE_OVERLAY_ON", sstToggle && sstMode < 2 && isProVersion);
            MGUI.SetKeyword(mat, "_IMAGE_OVERLAY_DISTORTION_ON", sstToggle && sstMode == 2 && isProVersion);
            MGUI.SetKeyword(mat, "_FOG_ON", isProVersion && mat.GetInt("_Fog") == 1);
            MGUI.SetKeyword(mat, "_TRIPLANAR_ON", isProVersion && mat.GetInt("_TriplanarToggle") == 1);
            MGUI.SetKeyword(mat, "_OUTLINE_ON", isProVersion && mat.GetInt("_OutlineToggle") == 1);
            MGUI.SetKeyword(mat, "_NOISE_ON", mat.GetInt("_NoiseMode") == 1);
            MGUI.SetKeyword(mat, "_AUDIOLINK_ON", mat.GetInt("_AudioLinkToggle") == 1);
            MGUI.SetKeyword(mat, "_SOBEL_FILTER_ON", isProVersion && mat.GetInt("_SobelFilterToggle") == 1);
            MGUI.SetTimeSourceKeywords(mat);

            SetPasses(mat, MGUI.IsMobileBuildTarget());
        }

        public static void SetBlendMode(Material mat) {
            int mode = mat.GetInt("_BlendMode");
            switch (mode) {
                case 0: // Opaque:
                    mat.SetInt("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.One);
                    mat.SetInt("_DstBlend", (int)UnityEngine.Rendering.BlendMode.Zero);
                    break;
                case 1: // Alpha:
                    mat.SetInt("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.SrcAlpha);
                    mat.SetInt("_DstBlend", (int)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
                    break;
                case 2: // Premultiplied:
                    mat.SetInt("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.One);
                    mat.SetInt("_DstBlend", (int)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
                    break;
                case 3: // Additive:
                    mat.SetInt("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.One);
                    mat.SetInt("_DstBlend", (int)UnityEngine.Rendering.BlendMode.One);
                    break;
                case 4: // Soft_Additive:
                    mat.SetInt("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.OneMinusDstColor);
                    mat.SetInt("_DstBlend", (int)UnityEngine.Rendering.BlendMode.One);
                    break;
                case 5: // Multiply:
                    mat.SetInt("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.DstColor);
                    mat.SetInt("_DstBlend", (int)UnityEngine.Rendering.BlendMode.Zero);
                    break;
                case 6: // Multiply_2x:
                    mat.SetInt("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.DstColor);
                    mat.SetInt("_DstBlend", (int)UnityEngine.Rendering.BlendMode.SrcColor);
                    break;
            }
        }

        static void SetRenderQueue(Material mat){
            int queue = mat.shader.renderQueue + mat.GetInt("_QueueOffset");
            if (mat.renderQueue != queue)
                mat.renderQueue = queue;
        }
    }
}