using UnityEditor;
using UnityEngine;
using System;
using System.Linq;
using System.Reflection;
using System.Collections.Generic;
using Mochie;

namespace Mochie {
        
    public class GlassEditor : ShaderGUI, IPostMaterialUpgradeCallback, IBuildTargetSyncCallback {

        public static FoldoutStates foldouts = new FoldoutStates();
        Toggles toggles = new Toggles(new string[] {
            "Shader Variant",
            "Surface",
            "Specularity",
            "Emission",
            "Rain",
            "Droplets",
            "Ripples",
            "Both",
            "Lightmap Settings",
            "Light Volumes",
            "LTCGI",
            "AreaLit",
            "Render Settings"
        }, 2, "Glass-Shader");

        string versionLabel = "v1.18";
        const string TwoPassSuffix = " (Two Pass)";

        // Shader Variant
        MaterialProperty _ShadingModel = null;
        MaterialProperty _TimeSource = null;
        MaterialProperty _TwoPass = null;

        // Surface
        MaterialProperty _Workflow = null;
        MaterialProperty _GrabpassTint = null;
        MaterialProperty _SpecularityTint = null;
        MaterialProperty _BaseColorTint = null;
        MaterialProperty _MainTex = null;
        MaterialProperty _RoughnessMap = null;
        MaterialProperty _MetallicMap = null;
        MaterialProperty _OcclusionMap = null;
        MaterialProperty _NormalMap = null;
        MaterialProperty _Roughness = null;
        MaterialProperty _Metallic = null;
        MaterialProperty _Occlusion = null;
        MaterialProperty _NormalStrength = null;
        MaterialProperty _PackedMap = null;
        MaterialProperty _PackedRoughnessStrength = null;
        MaterialProperty _PackedMetallicStrength = null;
        MaterialProperty _PackedOcclusionStrength = null;
        MaterialProperty _RoughnessChannel = null;
        MaterialProperty _MetallicChannel = null;
        MaterialProperty _OcclusionChannel = null;
        MaterialProperty _Refraction = null;
        MaterialProperty _Blur = null;
        MaterialProperty _BlurSamples = null;
        MaterialProperty _BlurDepthAware = null;
        MaterialProperty _RefractionIOR = null;
        MaterialProperty _RefractVertexNormal = null;

        // Emission
        MaterialProperty _EmissionMap = null;
        MaterialProperty _EmissionColor= null;
        MaterialProperty _EmissionStrength = null;
        MaterialProperty _EmissionParallaxDepth = null;

        // Rain
        MaterialProperty _RainToggle = null;
        MaterialProperty _Speed = null;
        MaterialProperty _XScale = null;
        MaterialProperty _YScale = null;
        MaterialProperty _Strength = null;
        MaterialProperty _RainMode = null;
        MaterialProperty _RainMask = null;
        MaterialProperty _RainMaskChannel = null;
        MaterialProperty _RippleScale = null;
        MaterialProperty _RippleSpeed = null;
        MaterialProperty _RippleStrength = null;
        MaterialProperty _RippleSize = null;
        MaterialProperty _RippleDensity = null;
        MaterialProperty _DynamicDroplets = null;
        MaterialProperty _RainThreshold = null;
        MaterialProperty _RainThresholdSize = null;
        
        // Lightmap Settings
        MaterialProperty _LightmappedSpecularity = null;
        MaterialProperty _LightmapDistortion = null;
        MaterialProperty _IndirectStrength = null;
        MaterialProperty _IndirectSaturation = null;
        MaterialProperty _BAKERY_LMSPEC = null;
        MaterialProperty _BakeryLMSpecStrength = null;
        MaterialProperty _BakeryLMSpecRoughness = null;
        MaterialProperty _BakeryMode = null;
        MaterialProperty _BicubicSampling = null;
        MaterialProperty _IgnoreRealtimeGI = null;

        // Light Volumes
        MaterialProperty _LightVolumesToggle = null;
        MaterialProperty _LightVolumeStrength = null;
        MaterialProperty _AdditiveLightVolumesToggle = null;
        MaterialProperty _AdditiveLightVolumeStrength = null;
        MaterialProperty _LightVolumeSpecularity = null;
        MaterialProperty _LightVolumeSpecularityStrength = null;
        MaterialProperty _LightVolumeBias = null;

        // Area Lit
        MaterialProperty _AreaLitToggle = null;
        MaterialProperty _AreaLitMask = null;
        MaterialProperty _AreaLitStrength = null;
        MaterialProperty _AreaLitRoughnessMult = null;
        MaterialProperty _LightMesh = null;
        MaterialProperty _LightTex0 = null;
        MaterialProperty _LightTex1 = null;
        MaterialProperty _LightTex2 = null;
        MaterialProperty _LightTex3 = null;
        MaterialProperty _OpaqueLights = null;

        // LTCGI
        MaterialProperty _LTCGI = null;
        MaterialProperty _LTCGIStrength = null;
        MaterialProperty _LTCGIRoughness = null;
        MaterialProperty _LTCGI_SpecularColor = null;

        // Render Settings
        MaterialProperty _ReflectionsToggle = null;
        MaterialProperty _ReflectionStrength = null;
        MaterialProperty _SpecularToggle = null;
        MaterialProperty _SpecularStrength = null;
        MaterialProperty _SSRToggle = null;
        MaterialProperty _SSRStrength = null;
        MaterialProperty _SSREdgeFade = null;
        MaterialProperty _SSRSteps = null;
        MaterialProperty _VRSSR = null;
        MaterialProperty _GSAAToggle = null;
        MaterialProperty _GSAAStrength = null;
        MaterialProperty _Culling = null;
        MaterialProperty _SamplingMode = null;
        MaterialProperty _StochasticSharpness = null;
        MaterialProperty _BlendMode = null;
        MaterialProperty _LitBaseColor = null;
        MaterialProperty _QueueOffset = null;
        MaterialProperty _TexCoordSpace = null;
        MaterialProperty _TexCoordSpaceSwizzle = null;
        MaterialProperty _GlobalTexCoordScale = null;

        BindingFlags bindingFlags = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.Static;

        public override void OnMaterialPreviewGUI(MaterialEditor materialEditor, Rect r, GUIStyle background){
            MGUI.DoAsyncPreview(materialEditor, r, background);
        }

        public override void OnMaterialInteractivePreviewGUI(MaterialEditor materialEditor, Rect r, GUIStyle background){
            MGUI.DoAsyncPreview(materialEditor, r, background);
        }

        public override void OnGUI(MaterialEditor materialEditor, MaterialProperty[] props) {
            TabMaterialEditor me = new TabMaterialEditor(materialEditor);
            if (!me.isVisible)
                return;

            foreach (var property in GetType().GetFields(bindingFlags)){
                if (property.FieldType == typeof(MaterialProperty))
                    property.SetValue(this, FindProperty(property.Name, props));
            }
            Material mat = (Material)me.target;
            bool isTwoPass = _TwoPass.floatValue == 1;
            bool isMobile = MGUI.IsMobileVersion(mat);

            if (!foldouts.ContainsKey(mat))
                foldouts.Add(mat, toggles);

            foreach (Material target in me.targets){
                if (target.GetInt("_MaterialResetCheck") == 0){
                    target.SetInt("_MaterialResetCheck", 1);
                    SetKeywords(target);
                    SetBlendMode(target);
                }
            }

            Rect header = MGUI.DoHeader("GLASS" + (isMobile ? " MOBILE" : ""));

            bool mobile = isMobile || MGUI.IsMobileBuildTarget();
            int blendMode = mobile && _BlendMode.floatValue == 0 ? 1 : (int)_BlendMode.floatValue;

            List<string> depthFeatures = new List<string>();
            if (blendMode == 0 && !isTwoPass && _SSRToggle.floatValue == 1)
                depthFeatures.Add("Screen Space Reflections");
            if (blendMode == 0 && _Blur.floatValue > 0 && _BlurDepthAware.floatValue == 1)
                depthFeatures.Add("Depth Aware Blur");
            MGUI.DepthLightButton(header, depthFeatures);

            EditorGUI.BeginChangeCheck(); {

                // Shader Variant
                Foldouts.DoFoldout(foldouts, mat, "Shader Variant", 1, Foldouts.Style.StandardButton);
                if (Foldouts.DoFoldoutButton(MGUI.collapseLabel, 11)) Toggles.CollapseFoldouts(mat, foldouts, 2);
                if (Foldouts.BeginFoldout(foldouts, mat, "Shader Variant")) {
                    MGUI.PropertyGroupParent(()=>{
                        MGUI.PropertyGroup(()=>{
                            me.ShaderProperty(_ShadingModel, Tips.specularShadingModelLabel);
                            if (!isMobile)
                                me.ShaderProperty(_TimeSource, Tips.timeSourceLabel);
                            if (mobile)
                                MGUI.EnumPopup(_BlendMode, Tips.blendingModeLabel, new[] {"Premultiplied", "Opaque"}, new[] {1, 2}, 0);
                            else
                                me.ShaderProperty(_BlendMode, Tips.blendingModeLabel);
                            if (!isMobile){
                                me.ShaderProperty(_SamplingMode, Tips.glassSamplingModeLabel);
                                if (_SamplingMode.floatValue == 1)
                                    me.ShaderProperty(_StochasticSharpness, Tips.stochasticSharpnessLabel);
                            }
                            MGUI.ToggleGroup(mat.parent != null);
                            me.ShaderProperty(_TwoPass, Tips.twoPassLabel);
                            MGUI.ToggleGroupEnd();
                        });
                        MGUI.PropertyGroup(()=>{
                            me.ShaderProperty(_TexCoordSpace, Tips.texCoordSpaceLabel);
                            if (_TexCoordSpace.floatValue == 1f){
                                me.ShaderProperty(_TexCoordSpaceSwizzle, Tips.swizzleLabel);
                            }
                            me.ShaderProperty(_GlobalTexCoordScale, Tips.textureCoordinateScaleLabel);
                        });
                    });
                }
                Foldouts.EndFoldout();

                // Surface
                bool canPack = _Workflow.floatValue == 0;
                Foldouts.DoFoldout(foldouts, mat, "Surface", canPack ? 1 : 0, Foldouts.Style.StandardButton);
                if (Foldouts.DoFoldoutButton(MGUI.packLabel, 11, canPack)) DoPackTextures(me);
                if (Foldouts.BeginFoldout(foldouts, mat, "Surface")) {
                    MGUI.PropertyGroupParent(()=>{
                        MGUI.PropertyGroup(()=>{
                            me.ShaderProperty(_Workflow, Tips.workflowLabel);
                            if (blendMode == 0)
                                me.ShaderProperty(_GrabpassTint, Tips.grabpassTintLabel);
                            else if (isMobile && blendMode == 1)
                                me.ShaderProperty(_GrabpassTint, Tips.glassTintLabel);
                            me.ShaderProperty(_SpecularityTint, Tips.specularityTintLabel);
                            me.ShaderProperty(_BaseColorTint, Tips.baseColorTintLabel);
                        });
                        MGUI.PropertyGroup(()=>{
                            me.TexturePropertySingleLine(Tips.baseColorLabel, _MainTex, _LitBaseColor);
                            MGUI.TexPropLabel(Tips.litBaseColorLabel, 100, false);
                            MGUI.TextureSO(me, _MainTex, _MainTex.textureValue);
                            me.TexturePropertySingleLine(Tips.normalMapLabel, _NormalMap, _NormalMap.textureValue ? _NormalStrength : null);
                            MGUI.TextureSO(me, _NormalMap, _NormalMap.textureValue);
                            if (_Workflow.floatValue == 0){
                                me.TexturePropertySingleLine(Tips.metallicLabel, _MetallicMap, _Metallic);
                                MGUI.sRGBWarning(_MetallicMap);
                                MGUI.TextureSO(me, _MetallicMap, _MetallicMap.textureValue);
                                me.TexturePropertySingleLine(Tips.roughnessLabel, _RoughnessMap, _Roughness);
                                MGUI.sRGBWarning(_RoughnessMap);
                                MGUI.TextureSO(me, _RoughnessMap, _RoughnessMap.textureValue);
                                me.TexturePropertySingleLine(Tips.occlusionLabel, _OcclusionMap, _OcclusionMap.textureValue ? _Occlusion : null);
                                MGUI.sRGBWarning(_OcclusionMap);
                                MGUI.TextureSO(me, _OcclusionMap, _OcclusionMap.textureValue);
                            }
                            else {
                                me.TexturePropertySingleLine(Tips.packedMapLabel, _PackedMap);
                                MGUI.sRGBWarning(_PackedMap);
                                MGUI.TextureSO(me, _PackedMap, _PackedMap.textureValue);
                            }
                        });
                        if (_Workflow.floatValue == 1){
                            MGUI.PropertyGroup(()=>{
                                me.ShaderProperty(_MetallicChannel, Tips.metallicChannelLabel);
                                me.ShaderProperty(_RoughnessChannel, Tips.roughnessChannelLabel);
                                me.ShaderProperty(_OcclusionChannel, Tips.occlusionChannelLabel);
                            });
                            MGUI.PropertyGroup(()=>{
                                me.ShaderProperty(_PackedMetallicStrength, Tips.metallicPackedLabel);
                                me.ShaderProperty(_PackedRoughnessStrength, Tips.roughnessPackedLabel);
                                me.ShaderProperty(_PackedOcclusionStrength, Tips.occlusionPackedLabel);
                            });
                        }
                        if (blendMode == 0){
                            MGUI.PropertyGroup(()=>{
                                me.ShaderProperty(_BlurSamples, Tips.blurSamplesLabel);
                                me.ShaderProperty(_Blur, Tips.blurStrengthLabel);
                                me.ShaderProperty(_BlurDepthAware, Tips.depthAwareBlurLabel);
                            });
                            MGUI.PropertyGroup(() =>{
                                me.ShaderProperty(_Refraction, Tips.normalRefractionLabel);
                                if (!isTwoPass)
                                    MGUI.ToggleFloat(me, Tips.meshRefractionLabel, _RefractVertexNormal, _RefractionIOR);
                            });
                        }
                    });
                }
                Foldouts.EndFoldout();

                // Specularity
                if (Foldouts.DoFoldout(foldouts, mat, "Specularity", Foldouts.Style.Standard)) {
                    MGUI.PropertyGroupParent(()=>{
                        MGUI.PropertyGroup(()=>{
                            MGUI.ToggleFloat(me, Tips.cubemapReflectionsLabel, _ReflectionsToggle, _ReflectionStrength);
                            if (!isTwoPass && !mobile){
                                MGUI.ToggleFloat(me, Tips.ssrLabel, _SSRToggle, _SSRStrength);
                                if (_SSRToggle.floatValue == 1){
                                    me.ShaderProperty(_SSREdgeFade, Tips.ssrEdgeFadeLabel);
                                    me.ShaderProperty(_SSRSteps, Tips.ssrStepsLabel);
                                    me.ShaderProperty(_VRSSR, Tips.enableInVRLabel);
                                }
                            }
                            MGUI.ToggleFloat(me, Tips.specularHighlightsLabel, _SpecularToggle, _SpecularStrength);
                            MGUI.ToggleFloat(me, Tips.gsaaLabel, _GSAAToggle, _GSAAStrength);
                        });
                    });
                }
                Foldouts.EndFoldout();
                
                // Emission
                if (Foldouts.DoFoldout(foldouts, mat, "Emission", Foldouts.Style.Standard)) {
                    MGUI.PropertyGroupParent(()=>{
                        bool emissionOn = true;
                        MGUI.PropertyGroup(()=>{
                            emissionOn = me.EmissionEnabledProperty();
                            MGUI.ToggleGroup(!emissionOn);
                            me.LightmapEmissionFlagsProperty(0, true);
                            me.TexturePropertySingleLine(Tips.emissionLabel, _EmissionMap, _EmissionColor);
                            MGUI.TextureSO(me, _EmissionMap, _EmissionMap.textureValue);
                            me.ShaderProperty(_EmissionStrength, Tips.strengthLabel);
                            if (!isTwoPass)
                                me.ShaderProperty(_EmissionParallaxDepth, Tips.parallaxOffsetLabel);
                            MGUI.ToggleGroupEnd();
                        });
                        if (!isMobile && (blendMode == 1 || blendMode == 2) && _EmissionParallaxDepth.floatValue > 0){
                            MGUI.ToggleGroup(!emissionOn);
                            MGUI.PropertyGroup(()=>{
                                me.ShaderProperty(_BlurSamples, Tips.blurSamplesLabel);
                                me.ShaderProperty(_Blur, Tips.blurStrengthLabel);
                            });
                            MGUI.ToggleGroupEnd();
                        }
                    });
                }
                Foldouts.EndFoldout();

                // Rain
                if (!isMobile){
                    if (Foldouts.DoFoldout(foldouts, mat, me, _RainToggle, "Rain", Foldouts.Style.StandardToggle)) {
                        MGUI.ToggleGroup(_RainToggle.floatValue == 0);
                        MGUI.PropertyGroupParent(()=>{
                            MGUI.PropertyGroup(()=>{
                                me.ShaderProperty(_RainMode, Tips.modeLabel);
                            });
                            if (_RainMode.floatValue == 0)
                                RainDroplets(me);
                            else if (_RainMode.floatValue == 1)
                                RainRipples(me);
                        });
                        if (_RainMode.floatValue == 2){
                            if (Foldouts.DoFoldout(foldouts, mat, "Droplets", Foldouts.Style.Thin)) {
                                MGUI.PropertyGroupParent(()=>RainDroplets(me));
                            }
                            Foldouts.EndFoldout();

                            if (Foldouts.DoFoldout(foldouts, mat, "Ripples", Foldouts.Style.Thin)) {
                                MGUI.PropertyGroupParent(()=>RainRipples(me));
                            }
                            Foldouts.EndFoldout();

                            if (Foldouts.DoFoldout(foldouts, mat, "Both", Foldouts.Style.Thin)) {
                                MGUI.PropertyGroupParent(()=>RainBoth(me));
                            }
                            Foldouts.EndFoldout();
                            MGUI.Space6();
                        }
                        MGUI.ToggleGroupEnd();
                    }
                    Foldouts.EndFoldout();
                }

                // AreaLit
                if (MGUI.AreaLitInstalled){
                    if (Foldouts.DoFoldout(foldouts, mat, me, _AreaLitToggle, "AreaLit", Foldouts.Style.StandardToggle)) {
                        MGUI.PropertyGroupParent(()=>{
                            MGUI.ToggleGroup(_AreaLitToggle.floatValue == 0);
                            MGUI.PropertyGroup(()=>{
                                me.TexturePropertySingleLine(Tips.maskLabel, _AreaLitMask);
                                MGUI.TextureSO(me, _AreaLitMask, _AreaLitMask.textureValue);
                                me.ShaderProperty(_AreaLitStrength, Tips.strengthLabel);
                                me.ShaderProperty(_AreaLitRoughnessMult, Tips.roughnessMultiplierLabel);
                                me.ShaderProperty(_OpaqueLights, Tips.opaqueLightsLabel);
                            });
                            MGUI.PropertyGroup(()=>{
                                var lightMeshText = !_LightMesh.textureValue ? Tips.lightMeshLabel : new GUIContent(
                                    Tips.lightMeshLabel.text + $" (max: {_LightMesh.textureValue.height})", Tips.lightMeshLabel.tooltip
                                );
                                me.TexturePropertySingleLine(lightMeshText, _LightMesh);
                                me.TexturePropertySingleLine(Tips.lightTex0Label, _LightTex0);
                                MGUI.CheckTrilinear(_LightTex0.textureValue, me);
                                me.TexturePropertySingleLine(Tips.lightTex1Label, _LightTex1);
                                MGUI.CheckTrilinear(_LightTex1.textureValue, me);
                                me.TexturePropertySingleLine(Tips.lightTex2Label, _LightTex2);
                                MGUI.CheckTrilinear(_LightTex2.textureValue, me);
                                me.TexturePropertySingleLine(Tips.lightTex3Label, _LightTex3);
                                MGUI.CheckTrilinear(_LightTex3.textureValue, me);
                            });
                            MGUI.DisplayInfo("Note that the AreaLit package files MUST be inside a folder named AreaLit (case sensitive) directly in the Assets folder (Assets/AreaLit)");
                            MGUI.ToggleGroupEnd();
                        });
                    }
                    Foldouts.EndFoldout();
                }

                // LTCGI
                if (MGUI.LTCGIInstalled){
                    if (Foldouts.DoFoldout(foldouts, mat, me, _LTCGI, "LTCGI", Foldouts.Style.StandardToggle)) {
                        MGUI.PropertyGroupParent(()=>{
                            MGUI.ToggleGroup(_LTCGI.floatValue == 0);
                            MGUI.PropertyGroup(()=>{
                                me.ShaderProperty(_LTCGIStrength, Tips.strengthLabel);
                                me.ShaderProperty(_LTCGIRoughness, Tips.roughnessMultiplierLabel);
                                me.ShaderProperty(_LTCGI_SpecularColor, Tips.tintLabel);
                            });
                            MGUI.ToggleGroupEnd();
                        });
                    }
                    Foldouts.EndFoldout();
                }

                // Light Volumes
                if (Foldouts.DoFoldout(foldouts, mat, me, _LightVolumesToggle, "Light Volumes", Foldouts.Style.StandardToggle)) {
                    MGUI.ToggleGroup(_LightVolumesToggle.floatValue == 0);
                    MGUI.PropertyGroupParent(() => {
                        MGUI.PropertyGroup(() => {
                            me.ShaderProperty(_LightVolumeStrength, Tips.strengthLabel);
                            MGUI.ToggleFloat(me, Tips.additiveLightVolumeLabel, _AdditiveLightVolumesToggle, _AdditiveLightVolumeStrength);
                            MGUI.PopupFloat(me, Tips.lightVolumeSpecModeLabel, _LightVolumeSpecularity, _LightVolumeSpecularityStrength, Tips.lightVolumeSpecModes);
                            me.ShaderProperty(_LightVolumeBias, Tips.lightVolumeBiasLabel);
                        });
                    });
                    MGUI.ToggleGroupEnd();
                }
                Foldouts.EndFoldout();

                // Lightmap Settings
                if (Foldouts.DoFoldout(foldouts, mat, "Lightmap Settings", Foldouts.Style.Standard)) {
                    MGUI.PropertyGroupParent(()=>{
                        MGUI.PropertyGroup(()=>{
                            me.ShaderProperty(_BakeryMode, Tips.bakeryModeLabel);
                            MGUI.ToggleFloat(me, Tips.bakerySpecularHighlightsLabel, _BAKERY_LMSPEC, _BakeryLMSpecStrength);
                            if (_BAKERY_LMSPEC.floatValue == 1)
                                me.ShaderProperty(_BakeryLMSpecRoughness, Tips.roughnessModifierLabel);
                        });
                        MGUI.PropertyGroup(()=>{
                            me.ShaderProperty(_LightmappedSpecularity, Tips.lightmappedSpecularityLabel);
                            me.ShaderProperty(_LightmapDistortion, Tips.lightmapUVDistortionLabel);
                            me.ShaderProperty(_IndirectStrength, Tips.lightmapStrengthLabel);
                            me.ShaderProperty(_IndirectSaturation, Tips.lightmapSaturationLabel);
                        });
                        MGUI.PropertyGroup(()=>{
                            me.ShaderProperty(_BicubicSampling, Tips.bicubicLightmapLabel);
                            if (!isMobile)
                                me.ShaderProperty(_IgnoreRealtimeGI, Tips.ignoreRealtimeGILabel);
                        });
                    });
                }
                Foldouts.EndFoldout();

                // Render Settings
                if (Foldouts.DoFoldout(foldouts, mat, "Render Settings", Foldouts.Style.Standard)) {
                    MGUI.PropertyGroupParent(()=>{
                        MGUI.PropertyGroup(()=>{
                            if (!_QueueOffset.hasMixedValue)
                                _QueueOffset.floatValue = (int)_QueueOffset.floatValue;
                            me.ShaderProperty(_QueueOffset, Tips.queueOffsetLabel);
                            MGUI.SpaceN1();
                            MGUI.DummyProperty(Tips.renderQueueLabel, mat.renderQueue.ToString());
                            if (!isTwoPass)
                                me.ShaderProperty(_Culling, Tips.cullingLabel);
                            me.EnableInstancingField();
                        });
                    });
                }
                Foldouts.EndFoldout();
            }
            if (EditorGUI.EndChangeCheck()){
                foreach (Material target in me.targets)
                    SetKeywords(target);
            }
            foreach (Material target in me.targets)
                SetBlendMode(target);
            MGUI.Space10();
            MGUI.DoFooter(versionLabel, "Glass-Shader");

            if (Event.current.type != EventType.Layout){
                foreach (Material target in me.targets){
                    if (SwapTwoPassShader(target, true)){
                        SetBlendMode(target);
                        SetKeywords(target);
                    }
                }
            }
        }

        void RainDroplets(TabMaterialEditor me){
            MGUI.PropertyGroup(()=>{
                if (_RainMode.floatValue != 2){
                    me.TexturePropertySingleLine(Tips.maskLabel, _RainMask, _RainMaskChannel);
                    MGUI.TextureSO(me, _RainMask, _RainMask.textureValue);
                }
                me.ShaderProperty(_Strength, Tips.strengthLabel);
                me.ShaderProperty(_Speed, Tips.speedLabel);
                me.ShaderProperty(_XScale, Tips.xScaleLabel);
                me.ShaderProperty(_YScale, Tips.yScaleLabel);
                me.ShaderProperty(_DynamicDroplets, Tips.dynamicDropletsLabel);
            });
        }

        void RainRipples(TabMaterialEditor me){
            MGUI.PropertyGroup(()=>{
                if (_RainMode.floatValue != 2){
                    me.TexturePropertySingleLine(Tips.maskLabel, _RainMask, _RainMaskChannel);
                    MGUI.TextureSO(me, _RainMask, _RainMask.textureValue);
                }
                me.ShaderProperty(_RippleStrength, Tips.strengthLabel);
                me.ShaderProperty(_RippleSpeed, Tips.speedLabel);
                me.ShaderProperty(_RippleScale, Tips.scaleLabel);
                me.ShaderProperty(_RippleDensity, Tips.densityLabel);
                me.ShaderProperty(_RippleSize, Tips.sizeLabel);
            });
        }

        void RainBoth(TabMaterialEditor me){
            MGUI.PropertyGroup(()=>{
                me.TexturePropertySingleLine(Tips.maskLabel, _RainMask, _RainMaskChannel);
                MGUI.TextureSO(me, _RainMask, _RainMask.textureValue);
                me.ShaderProperty(_RainThreshold, Tips.angleThresholdLabel);
                me.ShaderProperty(_RainThresholdSize, Tips.thresholdBlendLabel);
            });
        }

        void DoPackTextures(MaterialEditor me){
            Material[] mats = TexturePacker.GetUnpacked(me.targets, "_Workflow");
            Undo.RecordObjects(mats, "Pack Textures");
            bool allPacked = true;
            foreach (Material target in mats)
                allPacked &= PackPBRTextures(target);
            if (allPacked){
                foreach (Material target in mats){
                    Undo.RecordObject(target, "Pack Textures");
                    target.SetInt("_Workflow", 1);
                    target.SetInt("_OcclusionChannel", 0);
                    target.SetInt("_RoughnessChannel", 1);
                    target.SetInt("_MetallicChannel", 2);
                    target.SetFloat("_PackedMetallicStrength", 1f);
                    target.SetFloat("_PackedRoughnessStrength", 1f);
                    target.SetFloat("_PackedOcclusionStrength", 1f);
                    SetKeywords(target);
                    SetBlendMode(target);
                }
            }
            GUIUtility.ExitGUI();
        }

        static bool PackPBRTextures(Material mat){
            float metallic = mat.GetFloat("_Metallic");
            float roughness = mat.GetFloat("_Roughness");
            TexturePacker.Channel occlusionChannel = new TexturePacker.Channel(mat.GetTexture("_OcclusionMap"), 0, mat.GetFloat("_Occlusion"), 1f, true);
            TexturePacker.Channel roughnessChannel = new TexturePacker.Channel(mat.GetTexture("_RoughnessMap"), 0, roughness, roughness);
            TexturePacker.Channel metallicChannel = new TexturePacker.Channel(mat.GetTexture("_MetallicMap"), 0, metallic, metallic);

            bool shared = TexturePacker.TryGetSharedScaleOffset(mat, out Vector4 sharedST, "_OcclusionMap", "_RoughnessMap", "_MetallicMap");
            if (!shared){
                occlusionChannel.scaleOffset = TexturePacker.GetScaleOffset(mat, "_OcclusionMap");
                roughnessChannel.scaleOffset = TexturePacker.GetScaleOffset(mat, "_RoughnessMap");
                metallicChannel.scaleOffset = TexturePacker.GetScaleOffset(mat, "_MetallicMap");
            }

            if (TexturePacker.PackTextures(mat, "_PackedMap", occlusionChannel, roughnessChannel, metallicChannel) == null)
                return false;
            if (shared){
                mat.SetTextureScale("_PackedMap", new Vector2(sharedST.x, sharedST.y));
                mat.SetTextureOffset("_PackedMap", new Vector2(sharedST.z, sharedST.w));
            }
            return true;
        }

        void SetKeywords(Material mat){
            bool isEmissive = (mat.globalIlluminationFlags & MaterialGlobalIlluminationFlags.EmissiveIsBlack) == 0;
            bool isTwoPass = mat.GetInt("_TwoPass") == 1;
            bool isMobile = MGUI.IsMobileVersion(mat);
            bool rain = mat.GetInt("_RainToggle") == 1 && !isMobile;
            int rainMode = mat.GetInt("_RainMode");
            MGUI.SetKeyword(mat, "_EMISSION_ON", isEmissive);
            MGUI.SetKeyword(mat, "_WORKFLOW_PACKED_ON", mat.GetInt("_Workflow") == 1);
            MGUI.SetKeyword(mat, "_FILAMENT_ON", mat.GetInt("_ShadingModel") == 1);
            MGUI.SetKeyword(mat, "_STOCHASTIC_SAMPLING_ON", mat.GetInt("_SamplingMode") == 1 && !isMobile);
            MGUI.SetKeyword(mat, "_NORMALMAP_ON", mat.GetTexture("_NormalMap"));
            MGUI.SetKeyword(mat, "_RAIN_ON", rain);
            MGUI.SetKeyword(mat, "_RAINMODE_RIPPLE", rain && rainMode == 1);
            MGUI.SetKeyword(mat, "_RAINMODE_AUTO", rain && rainMode == 2);
            SetRainTextures(mat);
            MGUI.SetKeyword(mat, "_LIGHTVOLUMES_ON", mat.GetInt("_LightVolumesToggle") == 1);
            MGUI.SetKeyword(mat, "_LIGHTVOLUMES_PERLIGHT_ON", mat.GetInt("_LightVolumesToggle") == 1 && mat.GetInt("_LightVolumeSpecularity") == 2);
            bool areaLit = mat.GetInt("_AreaLitToggle") == 1 && MGUI.AreaLitInstalled;
            MGUI.SetKeyword(mat, "_AREALIT_ON", areaLit);
            MGUI.SetKeyword(mat, "_OPAQUELIGHTS_OFF", areaLit && mat.GetInt("_OpaqueLights") == 0);
            MGUI.SetKeyword(mat, "LTCGI", mat.GetInt("_LTCGI") == 1 && MGUI.LTCGIInstalled);
            MGUI.SetKeyword(mat, "_REFLECTIONS_ON", mat.GetInt("_ReflectionsToggle") == 1);
            MGUI.SetKeyword(mat, "_SPECULAR_HIGHLIGHTS_ON", mat.GetInt("_SpecularToggle") == 1);
            MGUI.SetKeyword(mat, "_SSR_ON", mat.GetInt("_SSRToggle") == 1 && mat.GetInt("_BlendMode") == 0 && !isTwoPass && !isMobile && SSRCanShow(mat));
            MGUI.SetKeyword(mat, "BAKERY_SH", mat.GetInt("_BakeryMode") == 1);
            MGUI.SetKeyword(mat, "BAKERY_RNM", mat.GetInt("_BakeryMode") == 2);
            MGUI.SetKeyword(mat, "BAKERY_MONOSH", mat.GetInt("_BakeryMode") == 3);
            MGUI.SetKeyword(mat, "BAKERY_LMSPEC", mat.GetInt("_BAKERY_LMSPEC") == 1);
            MGUI.SetKeyword(mat, "_BICUBIC_SAMPLING_ON", mat.GetInt("_BicubicSampling") == 1);
            MGUI.SetTimeSourceKeywords(mat);
            if (mat.HasProperty("_DFG") && mat.GetTexture("_DFG") == null)
                mat.SetTexture("_DFG", AssetDatabase.LoadAssetAtPath<Texture>(AssetDatabase.GUIDToAssetPath("a10c95bc318a7a444b0ea3229dd64b50")));
        }

        public static void SetRainTextures(Material mat){
            MGUI.SetRainTextures(mat, !MGUI.IsMobileVersion(mat) && mat.GetInt("_RainToggle") == 1 && mat.GetInt("_RainMode") != 1);
        }

        static bool SSRCanShow(Material mat){
            if (mat.GetInt("_RainToggle") == 1 && mat.GetInt("_RainMode") != 1)
                return true;
            bool packed = mat.GetInt("_Workflow") == 1;
            float strength = mat.GetFloat(packed ? "_PackedRoughnessStrength" : "_Roughness");
            return mat.GetTexture(packed ? "_PackedMap" : "_RoughnessMap") || strength < 0.2f;
        }

        public void SyncToBuildTarget(Material mat, bool mobile){
            string mobileShader = mat.shader.name.EndsWith(TwoPassSuffix) ? "Hidden/Mochie/Glass Mobile" + TwoPassSuffix : "Mochie/Glass Mobile";
            if (MobileShaderSwap.Swap(mat, mobile, mobileShader)){
                SwapTwoPassShader(mat, false);
                SetBlendMode(mat);
                SetKeywords(mat);
            }
            else if (mat.GetInt("_BlendMode") == 0 && !MGUI.IsMobileVersion(mat))
                SetGrabpassMode(mat, mobile);
        }

        static string GetTwoPassPairName(string shaderName){
            if (shaderName.EndsWith(TwoPassSuffix))
                return shaderName.Substring("Hidden/".Length, shaderName.Length - "Hidden/".Length - TwoPassSuffix.Length);
            return "Hidden/" + shaderName + TwoPassSuffix;
        }

        static bool SwapTwoPassShader(Material mat, bool recordUndo){
            if (mat.parent != null || (mat.GetInt("_TwoPass") == 1) == mat.shader.name.EndsWith(TwoPassSuffix))
                return false;
            Shader shader = Shader.Find(GetTwoPassPairName(mat.shader.name));
            if (shader == null)
                return false;
            if (recordUndo)
                Undo.RecordObject(mat, "Two Pass");
            MobileShaderSwap.SetShader(mat, shader);
            return true;
        }

        static void SetGrabpassMode(Material mat, bool mobile){
            mat.SetInt("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.One);
            mat.SetInt("_DstBlend", (int)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
            mat.SetShaderPassEnabled("GrabPass", !mobile);
        }

        static void SetBlendMode(Material mat){
            bool isMobile = MGUI.IsMobileVersion(mat);
            int blendMode = mat.GetInt("_BlendMode");
            if (isMobile && blendMode == 0)
                blendMode = 1;
            // float roughness = mat.GetFloat("_Roughness");
            // bool rainToggle = mat.GetInt("_RainMode") > 0;
            // bool hasNormal = mat.GetTexture("_NormalMap") && mat.GetFloat("_NormalStrength") > 0;
            // bool canGrab = roughness > 0 || rainToggle || hasNormal;
            // if (blendMode == 0) blendMode = canGrab ? blendMode : 1;

            switch (blendMode){
                case 0: // Grabpass
                    mat.SetOverrideTag("RenderType", "Transparent");
                    mat.SetInt("_ZWrite", 0);
                    mat.renderQueue = (int)UnityEngine.Rendering.RenderQueue.Transparent+mat.GetInt("_QueueOffset");
                    SetGrabpassMode(mat, MGUI.IsMobileBuildTarget());
                    MGUI.SetKeyword(mat, "_GRABPASS_ON", true);
                    MGUI.SetKeyword(mat, "_PREMULTIPLIED_ON", false);
                    break;
                case 1: // Premultiplied
                    mat.SetOverrideTag("RenderType", "Transparent");
                    mat.SetInt("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.One);
                    mat.SetInt("_DstBlend", (int)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
                    mat.SetInt("_ZWrite", 0);
                    mat.renderQueue = (int)UnityEngine.Rendering.RenderQueue.Transparent+mat.GetInt("_QueueOffset");
                    mat.SetShaderPassEnabled("GrabPass", false);
                    MGUI.SetKeyword(mat, "_GRABPASS_ON", false);
                    MGUI.SetKeyword(mat, "_PREMULTIPLIED_ON", true);
                    break;
                case 2: // Opaque
                    mat.SetOverrideTag("RenderType", "Opaque");
                    mat.SetInt("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.One);
                    mat.SetInt("_DstBlend", (int)UnityEngine.Rendering.BlendMode.Zero);
                    mat.SetInt("_ZWrite", 1);
                    mat.renderQueue = (int)UnityEngine.Rendering.RenderQueue.Geometry+mat.GetInt("_QueueOffset");
                    mat.SetShaderPassEnabled("GrabPass", false);
                    MGUI.SetKeyword(mat, "_GRABPASS_ON", false);
                    MGUI.SetKeyword(mat, "_PREMULTIPLIED_ON", false);
                    break;
                default: break;
            }
            if (isMobile){
                Color tint = mat.GetColor("_GrabpassTint");
                mat.SetShaderPassEnabled("Always", blendMode == 1 && (tint.r < 1 || tint.g < 1 || tint.b < 1));
            }
        }

        public override void OnClosed(Material mat){
            base.OnClosed(mat);
            mat.SetShaderPassEnabled("Always", true);
        }

        public override void AssignNewShaderToMaterial(Material mat, Shader oldShader, Shader newShader) {
            base.AssignNewShaderToMaterial(mat, oldShader, newShader);
            mat.SetInt("_TwoPass", newShader.name.EndsWith(TwoPassSuffix) ? 1 : 0);
            MGUI.ClearKeywords(mat);
            SetBlendMode(mat);
            SetKeywords(mat);
        }

        public void OnAfterMaterialUpgraded(Material mat){
            SetKeywords(mat);
        }

        public override void ValidateMaterial(Material mat) => VariantSetup.Queue(mat, variant => {
            SetBlendMode(variant);
            SetKeywords(variant);
        });
    }
}