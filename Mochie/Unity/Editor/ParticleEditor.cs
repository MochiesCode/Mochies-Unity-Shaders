using UnityEditor;
using UnityEngine;
using System;
using System.Linq;
using System.Reflection;
using System.Collections.Generic;
using Mochie;

namespace Mochie {

    public class ParticleEditor : ShaderGUI, IBuildTargetSyncCallback {

        GUIContent applyStreamsText = new GUIContent("Fix Vertex Streams", "Applies the vertex streams this material needs to all Particle Systems that use it.");

        static FoldoutStates foldouts = new FoldoutStates();
        Toggles toggles = new Toggles(new string[] {
                "Shader Variant",
                "Base",
                "Lighting",
                "Filtering", 
                "Distortion", 
                "Pulse", 
                "Falloff",
                "Audio Link",
                "Filtering ",
                "Distortion ",
                "Dissolve",
                "Opacity",
                "Cutout",
                "Random Hue",
                "Outlines",
                "Outlines ",
                "Emission ",
                "Rim Light",
                "Light Volumes",
                "Render Settings"
        }, 1, "Particle-Shader", new Dictionary<string, string> {
                { "Dissolve", "dissolve-" },
                { "Random Hue", "random-hue-" },
                { "Rim Light", "rim-light-" },
                { "Outlines", "outlines-" },
                { "Filtering ", "audio-link" },
                { "Distortion ", "audio-link" },
                { "Opacity", "audio-link" },
                { "Cutout", "audio-link" },
                { "Outlines ", "audio-link" },
                { "Emission ", "audio-link" },
        });

        string versionLabel = "v3.4.3";

        // Render Settings
        MaterialProperty _BlendMode = null;
        MaterialProperty _AlphaSource = null;
        MaterialProperty _DstBlend = null;
        MaterialProperty _Culling = null;
        MaterialProperty _ZTest = null;
        MaterialProperty _Falloff = null;
        MaterialProperty _IsCutout = null;
        MaterialProperty _Cutoff = null;
        MaterialProperty _FlipbookBlending = null;
        MaterialProperty _LightingToggle = null;
        MaterialProperty _ShadingModel = null;
        MaterialProperty _TimeSource = null;

        // Color
        MaterialProperty _MainTex = null;
        MaterialProperty _MainTexUVMode = null;
        MaterialProperty _MainTexSpeed = null;
        MaterialProperty _MainTexPolarRotation = null;
        MaterialProperty _MainTexPolarSpeed = null;
        MaterialProperty _MainTexPolarRadius = null;
        MaterialProperty _AlphaMask = null;
        MaterialProperty _AlphaMaskUVMode = null;
        MaterialProperty _AlphaMaskSpeed = null;
        MaterialProperty _AlphaMaskPolarRotation = null;
        MaterialProperty _AlphaMaskPolarSpeed = null;
        MaterialProperty _AlphaMaskPolarRadius = null;
        MaterialProperty _AlphaMaskChannel = null;
        MaterialProperty _SecondTex = null;
        MaterialProperty _SecondTexUVMode = null;
        MaterialProperty _SecondTexSpeed = null;
        MaterialProperty _SecondTexPolarRotation = null;
        MaterialProperty _SecondTexPolarSpeed = null;
        MaterialProperty _SecondTexPolarRadius = null;
        MaterialProperty _TexBlendMode = null;
        MaterialProperty _Color = null;
        MaterialProperty _SecondColor = null;
        MaterialProperty _Softening = null;
        MaterialProperty _SoftenStr = null;
        MaterialProperty _Opacity = null;
        MaterialProperty _CutoutRim = null;
        MaterialProperty _CutoutRimWidth = null;
        MaterialProperty _CutoutRimColor = null;
        MaterialProperty _CutoutRimBlend = null;

        // Lighting
        MaterialProperty _Workflow = null;
        MaterialProperty _NormalMapLighting = null;
        MaterialProperty _NormalMapLightingUVMode = null;
        MaterialProperty _NormalMapLightingSpeed = null;
        MaterialProperty _NormalMapLightingPolarRotation = null;
        MaterialProperty _NormalMapLightingPolarSpeed = null;
        MaterialProperty _NormalMapLightingPolarRadius = null;
        MaterialProperty _NormalMapLightingScale = null;
        MaterialProperty _Metallic = null;
        MaterialProperty _Roughness = null;
        MaterialProperty _Occlusion = null;
        MaterialProperty _MetallicMap = null;
        MaterialProperty _MetallicMapUVMode = null;
        MaterialProperty _MetallicMapSpeed = null;
        MaterialProperty _MetallicMapPolarRotation = null;
        MaterialProperty _MetallicMapPolarSpeed = null;
        MaterialProperty _MetallicMapPolarRadius = null;
        MaterialProperty _RoughnessMap = null;
        MaterialProperty _RoughnessMapUVMode = null;
        MaterialProperty _RoughnessMapSpeed = null;
        MaterialProperty _RoughnessMapPolarRotation = null;
        MaterialProperty _RoughnessMapPolarSpeed = null;
        MaterialProperty _RoughnessMapPolarRadius = null;
        MaterialProperty _OcclusionMap = null;
        MaterialProperty _OcclusionMapUVMode = null;
        MaterialProperty _OcclusionMapSpeed = null;
        MaterialProperty _OcclusionMapPolarRotation = null;
        MaterialProperty _OcclusionMapPolarSpeed = null;
        MaterialProperty _OcclusionMapPolarRadius = null;
        MaterialProperty _PackedMap = null;
        MaterialProperty _PackedMapUVMode = null;
        MaterialProperty _PackedMapSpeed = null;
        MaterialProperty _PackedMapPolarRotation = null;
        MaterialProperty _PackedMapPolarSpeed = null;
        MaterialProperty _PackedMapPolarRadius = null;
        MaterialProperty _MetallicChannel = null;
        MaterialProperty _RoughnessChannel = null;
        MaterialProperty _OcclusionChannel = null;
        MaterialProperty _PackedMetallicStrength = null;
        MaterialProperty _PackedRoughnessStrength = null;
        MaterialProperty _PackedOcclusionStrength = null;
        MaterialProperty _ReflectionsToggle = null;
        MaterialProperty _SpecularHighlightsToggle = null;
        MaterialProperty _ReflectionStrength = null;
        MaterialProperty _SpecularHighlightStrength = null;
        MaterialProperty _SharpHighlights = null;
        MaterialProperty _SharpHighlightSteps = null;
        MaterialProperty _SphericalHarmonics = null;
        MaterialProperty _Emission = null;
        MaterialProperty _EmissionColor = null;
        MaterialProperty _EmissionMap = null;
        MaterialProperty _EmissionMapUVMode = null;
        MaterialProperty _EmissionMapSpeed = null;
        MaterialProperty _EmissionMapPolarRotation = null;
        MaterialProperty _EmissionMapPolarSpeed = null;
        MaterialProperty _EmissionMapPolarRadius = null;
        MaterialProperty _EmissionLightReactivity = null;
        MaterialProperty _EmissionLightReactivityMin = null;
        MaterialProperty _EmissionLightReactivityMax = null;

        // Filtering
        MaterialProperty _Filtering = null;
        MaterialProperty _AutoShift = null;
        MaterialProperty _AutoShiftSpeed = null;
        MaterialProperty _Hue = null;
        MaterialProperty _Saturation = null;
        MaterialProperty _Contrast = null;
        MaterialProperty _HDR = null;
        MaterialProperty _Brightness = null;
        MaterialProperty _HueMode = null;
        MaterialProperty _MonoTint = null;

        // Distortion
        MaterialProperty _Distortion = null;
        MaterialProperty _NormalMap = null;
        MaterialProperty _NormalMapUVMode = null;
        MaterialProperty _NormalMapSpeed = null;
        MaterialProperty _NormalMapPolarRotation = null;
        MaterialProperty _NormalMapPolarSpeed = null;
        MaterialProperty _NormalMapPolarRadius = null;
        MaterialProperty _DistortionStr = null;
        MaterialProperty _DistortionBlend = null;
        MaterialProperty _DistortMainTex = null;
        MaterialProperty _MeshRefraction = null;
        MaterialProperty _RefractionIOR = null;

        // Rim Light
        MaterialProperty _RimLight = null;
        MaterialProperty _RimTex = null;
        MaterialProperty _RimTexUVMode = null;
        MaterialProperty _RimTexSpeed = null;
        MaterialProperty _RimTexPolarRotation = null;
        MaterialProperty _RimTexPolarSpeed = null;
        MaterialProperty _RimTexPolarRadius = null;
        MaterialProperty _RimColor = null;
        MaterialProperty _RimBlending = null;
        MaterialProperty _RimStrength = null;
        MaterialProperty _RimWidth = null;
        MaterialProperty _RimEdge = null;
        MaterialProperty _RimLifetime = null;
        MaterialProperty _RimLifetimeMax = null;
        MaterialProperty _RimLifetimeMin = null;
        MaterialProperty _RimStartWidth = null;
        MaterialProperty _RimEndWidth = null;

        // Pulse
        MaterialProperty _Pulse = null;
        MaterialProperty _Waveform = null;
        MaterialProperty _PulseStr = null;
        MaterialProperty _PulseSpeed = null;

        // Falloff
        MaterialProperty _MinRange = null;
        MaterialProperty _MaxRange = null;
        MaterialProperty _NearMinRange = null;
        MaterialProperty _NearMaxRange = null;

        //Dissolve
        MaterialProperty _Dissolve = null;
        MaterialProperty _DissolveMode = null;
        MaterialProperty _DissolveNoise = null;
        MaterialProperty _DissolveNoiseUVMode = null;
        MaterialProperty _DissolveNoiseSpeed = null;
        MaterialProperty _DissolveNoisePolarRotation = null;
        MaterialProperty _DissolveNoisePolarSpeed = null;
        MaterialProperty _DissolveNoisePolarRadius = null;
        MaterialProperty _DissolveAgeThresholdMin = null;
        MaterialProperty _DissolveAgeThresholdMax = null;
        MaterialProperty _DissolveAmount = null;
        MaterialProperty _DissolveRandomOffset = null;
        MaterialProperty _DissolveRimColor = null;
        MaterialProperty _DissolveRimWidth = null;
        MaterialProperty _DissolveRimBlend = null;

        // Random Hue
        MaterialProperty _RandomHue = null;
        MaterialProperty _RandomHueMode = null;
        MaterialProperty _RandomHueMonoTint = null;
        MaterialProperty _RandomHueMax = null;
        MaterialProperty _RandomHueMin = null;
        MaterialProperty _RandomSatMax = null;
        MaterialProperty _RandomSatMin = null;

        // Outlines
        MaterialProperty _Outlines = null;
        MaterialProperty _OutlineThickness = null;
        MaterialProperty _OutlineColor = null;
        MaterialProperty _OutlineStencilPass = null;
        MaterialProperty _OutlineStencilCompare = null;
        MaterialProperty _OutlineStencilToggle = null;

        // Light Volumes
        MaterialProperty _LightVolumesToggle = null;
        MaterialProperty _LightVolumeStrength = null;
        MaterialProperty _LightVolumeSpecularity = null;
        MaterialProperty _LightVolumeSpecularityStrength = null;
        MaterialProperty _LightVolumeBias = null;

        // Audio Link
        MaterialProperty _AudioLink = null;
        MaterialProperty _AudioLinkStrength = null;
        MaterialProperty _AudioLinkRemapMin = null;
        MaterialProperty _AudioLinkRemapMax = null;

        MaterialProperty _AudioLinkFilterBand = null;
        MaterialProperty _AudioLinkFilterStrength = null;
        MaterialProperty _AudioLinkRemapFilterMin = null;
        MaterialProperty _AudioLinkRemapFilterMax = null;

        MaterialProperty _AudioLinkDistortionBand = null;
        MaterialProperty _AudioLinkDistortionStrength = null;
        MaterialProperty _AudioLinkRemapDistortionMin = null;
        MaterialProperty _AudioLinkRemapDistortionMax = null;

        MaterialProperty _AudioLinkOpacityBand = null;
        MaterialProperty _AudioLinkOpacityStrength = null;
        MaterialProperty _AudioLinkRemapOpacityMin = null;
        MaterialProperty _AudioLinkRemapOpacityMax = null;

        MaterialProperty _AudioLinkCutoutBand = null;
        MaterialProperty _AudioLinkCutoutStrength = null;
        MaterialProperty _AudioLinkRemapCutoutMin = null;
        MaterialProperty _AudioLinkRemapCutoutMax = null;

        MaterialProperty _AudioLinkEmissionBand = null;
        MaterialProperty _AudioLinkEmissionStrength = null;
        MaterialProperty _AudioLinkRemapEmissionMin = null;
        MaterialProperty _AudioLinkRemapEmissionMax = null;

        MaterialProperty _AudioLinkOutlineBand = null;
        MaterialProperty _AudioLinkOutlineStrength = null;
        MaterialProperty _AudioLinkRemapOutlineMin = null;
        MaterialProperty _AudioLinkRemapOutlineMax = null;

        // Stencil
        MaterialProperty _StencilRef = null;
        MaterialProperty _StencilPass = null;
        MaterialProperty _StencilFail = null;
        MaterialProperty _StencilZFail = null;
        MaterialProperty _StencilCompare = null;

        // Render Settings
        MaterialProperty _QueueOffset = null;


        BindingFlags bindingFlags = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.Static;
        List<ParticleSystemRenderer> m_RenderersUsingThisMaterial = new List<ParticleSystemRenderer>();
        bool m_FirstTimeApply = true;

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

            Material mat = (Material)me.target;
            bool proProperties = MGUI.IsProVersion(mat);
            foreach (var property in GetType().GetFields(bindingFlags)){
                if (property.FieldType == typeof(MaterialProperty))
                    property.SetValue(this, FindProperty(property.Name, props, proProperties));
            }
            if (_DstBlend.floatValue == 0) _DstBlend.floatValue = 10;
            if (m_FirstTimeApply){
                CacheRenderersUsingThisMaterial(mat);
                m_FirstTimeApply = false;
            }

            if (mat.GetInt("_MaterialResetCheck") == 0){
                mat.SetInt("_MaterialResetCheck", 1);
                ApplyMaterialSettings(mat);
            }
            
            bool isProVersion = MGUI.IsProVersion(mat);

            List<ParticleSystemVertexStream> streams = new List<ParticleSystemVertexStream>();
            streams.Add(ParticleSystemVertexStream.Position);
            streams.Add(ParticleSystemVertexStream.Normal);
            streams.Add(ParticleSystemVertexStream.Tangent);
            streams.Add(ParticleSystemVertexStream.Color);
            streams.Add(ParticleSystemVertexStream.UV);
            streams.Add(ParticleSystemVertexStream.UV2);
            streams.Add(ParticleSystemVertexStream.AnimBlend);
            streams.Add(ParticleSystemVertexStream.AnimFrame);
            streams.Add(ParticleSystemVertexStream.Center);
            streams.Add(ParticleSystemVertexStream.AgePercent);
            streams.Add(ParticleSystemVertexStream.StableRandomXYZW);
            
            string warnings = "";
            List<ParticleSystemVertexStream> rendererStreams = new List<ParticleSystemVertexStream>();
            foreach (ParticleSystemRenderer renderer in m_RenderersUsingThisMaterial){
                if (renderer != null){
                    renderer.GetActiveVertexStreams(rendererStreams);
                    bool streamsValid = rendererStreams.SequenceEqual(streams);
                    if (!streamsValid) warnings += "  " + renderer.name + "\n";
                }
            }

            Rect header = MGUI.DoHeader(isProVersion ? "PARTICLES PRO" : "PARTICLES");

            List<string> depthFeatures = new List<string>();
            if (_BlendMode.floatValue != 6 && _Softening.floatValue == 1)
                depthFeatures.Add("Softening");
            MGUI.DepthLightButton(header, depthFeatures);

            EditorGUI.BeginChangeCheck(); {

                foreach (var obj in _BlendMode.targets)
                    ApplyMaterialSettings((Material)obj);

                if (!foldouts.ContainsKey(mat))
                    foldouts.Add(mat, toggles);
                
                bool notOpaque = false;
                if (_BlendMode.floatValue != 6)
                    notOpaque = true;

                bool mobile = MGUI.IsMobileBuildTarget();

                // Vertex Stream Handler
                if (warnings != ""){
                    EditorGUILayout.HelpBox("Incorrect or missing vertex streams detected:\n" + warnings, MessageType.Warning, true);
                    if (GUILayout.Button(applyStreamsText, EditorStyles.miniButton)){
                        foreach (ParticleSystemRenderer renderer in m_RenderersUsingThisMaterial){
                            if (renderer != null){
                                Undo.RecordObject(renderer, "Apply Vertex Streams");
                                renderer.SetActiveVertexStreams(streams);
                            }
                        }
                    }
                    MGUI.Space4();
                }

                // Shader Variant
                Foldouts.DoFoldout(foldouts, mat, "Shader Variant", 1, Foldouts.Style.StandardButton);
                if (Foldouts.DoFoldoutButton(MGUI.collapseLabel, 11)) Toggles.CollapseFoldouts(mat, foldouts, 2);
                if (Foldouts.BeginFoldout(foldouts, mat, "Shader Variant")) {
                    MGUI.PropertyGroupParent(()=>{
                        MGUI.PropertyGroup(() =>{
                            me.ShaderProperty(_LightingToggle, Tips.particleShadingLabel);
                            if (_LightingToggle.floatValue == 1)
                                me.ShaderProperty(_ShadingModel, Tips.specularShadingModelLabel);
                            me.ShaderProperty(_TimeSource, Tips.timeSourceLabel);
                            me.ShaderProperty(_BlendMode, Tips.blendingModeLabel);
                            if (notOpaque || _IsCutout.floatValue == 1){
                                me.ShaderProperty(_AlphaSource, Tips.alphaSourceLabel);
                            }
                            if (notOpaque)
                                me.ShaderProperty(_Opacity, Tips.opacityLabel);
                            MGUI.ToggleSlider(me, Tips.cutoutLabel, _IsCutout, _Cutoff);
                            if (notOpaque && !mobile)
                                MGUI.ToggleSlider(me, Tips.softeningLabel, _Softening, _SoftenStr);
                            me.ShaderProperty(_FlipbookBlending, Tips.flipbookBlendingLabel);
                        });
                    });
                }
                Foldouts.EndFoldout();

                // Base
                if (Foldouts.DoFoldout(foldouts, mat, "Base", Foldouts.Style.Standard)) {
                    MGUI.PropertyGroupParent(()=>{
                        if (_IsCutout.floatValue == 1 && isProVersion){
                            MGUI.PropertyGroup(() =>{
                                me.ShaderProperty(_CutoutRim, Tips.cutoutRimLabel);
                                if (_CutoutRim.floatValue == 1){
                                    me.ShaderProperty(_CutoutRimWidth, Tips.rimWidthLabel);
                                    me.ShaderProperty(_CutoutRimColor, Tips.rimColorLabel);
                                    me.ShaderProperty(_CutoutRimBlend, Tips.rimBlendLabel);
                                }
                            });
                        }
                        MGUI.PropertyGroup( () => {
                            me.TexturePropertySingleLine(Tips.baseColorAlphaLabel, _MainTex, _Color);
                            DrawUVBlock(mat, me, _MainTex, _MainTexUVMode, _MainTexSpeed, _MainTexPolarRadius, _MainTexPolarRotation, _MainTexPolarSpeed);
                            me.TexturePropertySingleLine(Tips.secondaryColorLabel, _SecondTex, _SecondColor, _TexBlendMode);
                            MGUI.TexPropLabel(Tips.blendingLabel, 113, true);
                            DrawUVBlock(mat, me, _SecondTex, _SecondTexUVMode, _SecondTexSpeed, _SecondTexPolarRadius, _SecondTexPolarRotation, _SecondTexPolarSpeed);
                            if (_AlphaSource.floatValue == 1 && (notOpaque || _IsCutout.floatValue == 1)){
                                me.TexturePropertySingleLine(Tips.alphaMaskLabel, _AlphaMask, _AlphaMaskChannel);
                                DrawUVBlock(mat, me, _AlphaMask, _AlphaMaskUVMode, _AlphaMaskSpeed, _AlphaMaskPolarRadius, _AlphaMaskPolarRotation, _AlphaMaskPolarSpeed);
                            }
                        });
                    });
                }
                Foldouts.EndFoldout();

                // Lighting
                if (_LightingToggle.floatValue > 0){
                    bool simple = _LightingToggle.floatValue == 2;
                    bool canPack = _Workflow.floatValue == 0 && !simple;
                    Foldouts.DoFoldout(foldouts, mat, "Lighting", canPack ? 1 : 0, Foldouts.Style.StandardButton);
                    if (Foldouts.DoFoldoutButton(MGUI.packLabel, 11, canPack)) DoPackTextures(me);
                    if (Foldouts.BeginFoldout(foldouts, mat, "Lighting")){
                        MGUI.PropertyGroupParent(()=>{
                            if (!simple){
                                MGUI.PropertyGroup(()=>{
                                    me.ShaderProperty(_Workflow, Tips.workflowLabel);
                                    me.TexturePropertySingleLine(Tips.normalMapLabel, _NormalMapLighting, _NormalMapLighting.textureValue ? _NormalMapLightingScale : null);
                                    DrawUVBlock(mat, me, _NormalMapLighting, _NormalMapLightingUVMode, _NormalMapLightingSpeed, _NormalMapLightingPolarRadius, _NormalMapLightingPolarRotation, _NormalMapLightingPolarSpeed);
                                    if (_Workflow.floatValue == 0){
                                        me.TexturePropertySingleLine(Tips.metallicLabel, _MetallicMap, _Metallic);
                                        DrawUVBlock(mat, me, _MetallicMap, _MetallicMapUVMode, _MetallicMapSpeed, _MetallicMapPolarRadius, _MetallicMapPolarRotation, _MetallicMapPolarSpeed);
                                        me.TexturePropertySingleLine(Tips.roughnessLabel, _RoughnessMap, _Roughness);
                                        DrawUVBlock(mat, me, _RoughnessMap, _RoughnessMapUVMode, _RoughnessMapSpeed, _RoughnessMapPolarRadius, _RoughnessMapPolarRotation, _RoughnessMapPolarSpeed);
                                        me.TexturePropertySingleLine(Tips.occlusionLabel, _OcclusionMap, _OcclusionMap.textureValue ? _Occlusion : null);
                                        DrawUVBlock(mat, me, _OcclusionMap, _OcclusionMapUVMode, _OcclusionMapSpeed, _OcclusionMapPolarRadius, _OcclusionMapPolarRotation, _OcclusionMapPolarSpeed);
                                    }
                                    else {
                                        me.TexturePropertySingleLine(Tips.packedMapLabel, _PackedMap);
                                        DrawUVBlock(mat, me, _PackedMap, _PackedMapUVMode, _PackedMapSpeed, _PackedMapPolarRadius, _PackedMapPolarRotation, _PackedMapPolarSpeed);
                                        me.ShaderProperty(_MetallicChannel, Tips.metallicChannelLabel);
                                        me.ShaderProperty(_RoughnessChannel, Tips.roughnessChannelLabel);
                                        me.ShaderProperty(_OcclusionChannel, Tips.occlusionChannelLabel);
                                        me.ShaderProperty(_PackedMetallicStrength, Tips.metallicPackedLabel);
                                        me.ShaderProperty(_PackedRoughnessStrength, Tips.roughnessPackedLabel);
                                        me.ShaderProperty(_PackedOcclusionStrength, Tips.occlusionPackedLabel);
                                    }
                                });
                            }
                            MGUI.PropertyGroup(()=>{
                                me.ShaderProperty(_Emission, Tips.emissLabel);
                                MGUI.ToggleGroup(_Emission.floatValue == 0);
                                if (isProVersion){
                                    me.ShaderProperty(_EmissionLightReactivity, Tips.lightReactivityLabel);
                                    if (_EmissionLightReactivity.floatValue == 1)
                                        MGUI.SliderMinMax01(_EmissionLightReactivityMin, _EmissionLightReactivityMax, Tips.lightingThresholdLabel, 0);
                                }
                                me.TexturePropertySingleLine(Tips.emissionLabel, _EmissionMap, _EmissionColor);
                                DrawUVBlock(mat, me, _EmissionMap, _EmissionMapUVMode, _EmissionMapSpeed, _EmissionMapPolarRadius, _EmissionMapPolarRotation, _EmissionMapPolarSpeed);
                                MGUI.ToggleGroupEnd();
                            });
                            MGUI.PropertyGroup(()=>{
                                if (!simple){
                                    MGUI.ToggleFloat(me, Tips.cubemapReflectionsLabel, _ReflectionsToggle, _ReflectionStrength);
                                    MGUI.ToggleFloat(me, Tips.specularHighlightsLabel, _SpecularHighlightsToggle, _SpecularHighlightStrength);
                                    if (_SpecularHighlightsToggle.floatValue == 1){
                                        MGUI.ToggleIntSlider(me, Tips.sharpHighlightsLabel, _SharpHighlights, _SharpHighlightSteps);
                                    }
                                }
                                me.ShaderProperty(_SphericalHarmonics, Tips.shStrLabel);
                            });
                            MGUI.DisplayInfo("Please note that for full lighting support you need to enable the various lighting options at the bottom of the particle system 'Renderer' tab.");
                            MGUI.SpaceN1();
                        });
                    }
                    Foldouts.EndFoldout();
                }

                // Filtering
                if (Foldouts.DoFoldout(foldouts, mat, me, _Filtering, "Filtering", Foldouts.Style.StandardToggle)) {
                    MGUI.PropertyGroupParent(()=>{
                        MGUI.ToggleGroup(_Filtering.floatValue == 0);
                        MGUI.PropertyGroup(()=>{
                            me.ShaderProperty(_HueMode, Tips.hueModeLabel);
                            me.ShaderProperty(_AutoShift, Tips.autoShiftLabel);
                            me.ShaderProperty(_MonoTint, Tips.monoTintLabel);
                            if (_AutoShift.floatValue == 1)
                                me.ShaderProperty(_AutoShiftSpeed, Tips.speedLabel);
                            else
                                me.ShaderProperty(_Hue, Tips.hueLabel);
                            me.ShaderProperty(_Saturation, Tips.saturationLabel);
                            me.ShaderProperty(_Brightness, Tips.brightnessLabel);
                            me.ShaderProperty(_Contrast, Tips.contrastLabel);
                            me.ShaderProperty(_HDR, Tips.hdrLabel);
                        });
                        MGUI.ToggleGroupEnd();
                    });
                }
                Foldouts.EndFoldout();

                // Distortion
                if (Foldouts.DoFoldout(foldouts, mat, me, _Distortion, "Distortion", Foldouts.Style.StandardToggle)) {
                    MGUI.PropertyGroupParent(()=>{
                        MGUI.ToggleGroup(_Distortion.floatValue == 0);
                        MGUI.PropertyGroup(()=>{
                            me.TexturePropertySingleLine(Tips.normalMapLabel, _NormalMap, _DistortMainTex);
                            MGUI.TexPropLabel(Tips.distortUVsLabel, 124, false);
                            DrawUVBlock(mat, me, _NormalMap, _NormalMapUVMode, _NormalMapSpeed, _NormalMapPolarRadius, _NormalMapPolarRotation, _NormalMapPolarSpeed);
                            me.ShaderProperty(_DistortionStr, Tips.strengthLabel);
                            MGUI.ToggleFloat(me, Tips.meshRefractionLabel, _MeshRefraction, _RefractionIOR);
                            if (_BlendMode.floatValue != 6 && !mobile)
                                me.ShaderProperty(_DistortionBlend, Tips.blendLabel);
                        });
                        if (_BlendMode.floatValue == 6)
                            MGUI.DisplayInfo("Please note that when the material is opaque only UV distortion is functional.");  
                        else if (mobile)
                            MGUI.DisplayInfo("Please note that only UV distortion is functional on mobile platforms.");
                        MGUI.ToggleGroupEnd();
                    });
                }
                Foldouts.EndFoldout();

                // Special Effects
                if (isProVersion){

                    // Dissolve
                    if (Foldouts.DoFoldout(foldouts, mat, me, _Dissolve, "Dissolve", Foldouts.Style.StandardToggle)) {
                        MGUI.PropertyGroupParent(()=>{
                            MGUI.ToggleGroup(_Dissolve.floatValue == 0);
                            MGUI.PropertyGroup(()=>{
                                me.ShaderProperty(_DissolveMode, Tips.modeLabel);
                                MGUI.Space2();
                                me.TexturePropertySingleLine(Tips.noiseLabel, _DissolveNoise, _DissolveRandomOffset);
                                MGUI.TexPropLabel(Tips.randomOffsetLabel, 100, false);
                                DrawUVBlock(mat, me, _DissolveNoise, _DissolveNoiseUVMode, _DissolveNoiseSpeed, _DissolveNoisePolarRadius, _DissolveNoisePolarRotation, _DissolveNoisePolarSpeed);
                                if (_DissolveMode.floatValue == 1)
                                    me.ShaderProperty(_DissolveAmount, Tips.dissolveAmountLabel);
                                else
                                    MGUI.SliderMinMax01(_DissolveAgeThresholdMin, _DissolveAgeThresholdMax, Tips.ageThresholdLabel, 0); // me.ShaderProperty(_DissolveAgeThreshold, "Age Threshold");
                            });
                            MGUI.PropertyGroup(()=>{
                            me.ShaderProperty(_DissolveRimBlend, Tips.rimBlendLabel);
                            me.ShaderProperty(_DissolveRimColor, Tips.rimColorLabel);
                            me.ShaderProperty(_DissolveRimWidth, Tips.rimWidthLabel); 
                            });
                            MGUI.ToggleGroupEnd();
                        });
                    }
                    Foldouts.EndFoldout();

                    // Randomn Hue
                    if (Foldouts.DoFoldout(foldouts, mat, me, _RandomHue, "Random Hue", Foldouts.Style.StandardToggle)){
                        MGUI.PropertyGroupParent(()=>{
                            MGUI.ToggleGroup(_RandomHue.floatValue == 0);
                            MGUI.PropertyGroup(()=>{
                                me.ShaderProperty(_RandomHueMode, Tips.modeLabel);
                                me.ShaderProperty(_RandomHueMonoTint, Tips.monoTintLabel);
                                MGUI.SliderMinMax01(_RandomHueMin, _RandomHueMax, Tips.hueRangeLabel, 0);
                                MGUI.SliderMinMax01(_RandomSatMin, _RandomSatMax, Tips.saturationRangeLabel, 0);
                            });
                            MGUI.ToggleGroupEnd();
                        });
                    }
                    Foldouts.EndFoldout();
                    
                    // Rim Light
                    if (Foldouts.DoFoldout(foldouts, mat, me, _RimLight, "Rim Light", Foldouts.Style.StandardToggle)){
                        MGUI.PropertyGroupParent(()=>{
                            MGUI.ToggleGroup(_RimLight.floatValue == 0);
                            MGUI.PropertyGroup(()=>{
                                me.TexturePropertySingleLine(Tips.colorLabel, _RimTex, _RimColor, _RimBlending);
                                MGUI.TexPropLabel(Tips.blendingLabel, 105, true);
                                DrawUVBlock(mat, me, _RimTex, _RimTexUVMode, _RimTexSpeed, _RimTexPolarRadius, _RimTexPolarRotation, _RimTexPolarSpeed);
                                me.ShaderProperty(_RimStrength, Tips.strengthLabel);
                                me.ShaderProperty(_RimEdge, Tips.sharpnessLabel);
                                if (_RimLifetime.floatValue == 0){
                                    me.ShaderProperty(_RimWidth, Tips.widthLabel);
                                }
                                else {
                                    me.ShaderProperty(_RimStartWidth, Tips.startingWidthLabel);
                                    me.ShaderProperty(_RimEndWidth, Tips.endingWidthLabel);
                                    MGUI.SliderMinMax01(_RimLifetimeMin, _RimLifetimeMax, Tips.ageThresholdLabel, 0);
                                }
                                me.ShaderProperty(_RimLifetime, Tips.scaleByLifetimeLabel);
                            });
                            MGUI.ToggleGroupEnd();
                        });
                    }
                    Foldouts.EndFoldout();

                    // Outlines
                    if (Foldouts.DoFoldout(foldouts, mat, me, _Outlines, "Outlines", Foldouts.Style.StandardToggle)){
                        if (_BlendMode.floatValue != 6){
                            MGUI.Space6();
                            MGUI.DisplayError("Outlines are only available to opaque materials.");
                            MGUI.SpaceN6();
                        } 
                        MGUI.ToggleGroup(_BlendMode.floatValue != 6);
                        MGUI.PropertyGroupParent(()=>{
                            MGUI.ToggleGroup(_Outlines.floatValue == 0);
                            MGUI.PropertyGroup(()=>{
                                me.ShaderProperty(_OutlineColor, Tips.colorLabel);
                                me.ShaderProperty(_OutlineThickness, Tips.thicknessLabel);
                                EditorGUI.BeginChangeCheck();
                                me.ShaderProperty(_OutlineStencilToggle, Tips.stencilModeLabel);
                                if (EditorGUI.EndChangeCheck()){
                                    if (_OutlineStencilToggle.floatValue == 0)
                                        DoStencilReset();
                                    else {
                                        foreach (Material target in me.targets)
                                            ApplyOutlineStencilConfig(target);
                                    }
                                }
                            });
                            MGUI.ToggleGroupEnd();
                        });
                        MGUI.ToggleGroupEnd();
                    }
                    Foldouts.EndFoldout();
                }

                // Pulse
                if (Foldouts.DoFoldout(foldouts, mat, me, _Pulse, "Pulse", Foldouts.Style.StandardToggle)) {
                    MGUI.PropertyGroupParent(()=>{
                        MGUI.ToggleGroup(_Pulse.floatValue == 0);
                        MGUI.PropertyGroup(()=>{
                            me.ShaderProperty(_Waveform, Tips.waveformLabel);
                            me.ShaderProperty(_PulseStr, Tips.strengthLabel);
                            me.ShaderProperty(_PulseSpeed, Tips.speedLabel);
                        });
                        MGUI.ToggleGroupEnd();
                    });
                }
                Foldouts.EndFoldout();

                // Falloff
                if (notOpaque){
                    if (Foldouts.DoFoldout(foldouts, mat, me, _Falloff, "Falloff", Foldouts.Style.StandardToggle)) {
                        MGUI.PropertyGroupParent(()=>{
                            MGUI.ToggleGroup(_Falloff.floatValue == 0);
                            MGUI.PropertyGroup(()=>{
                                me.ShaderProperty(_MinRange, Tips.farMinRangeLabel);
                                me.ShaderProperty(_MaxRange, Tips.farMaxRangeLabel);
                                MGUI.Space4();
                                me.ShaderProperty(_NearMinRange, Tips.nearMinRangeLabel);
                                me.ShaderProperty(_NearMaxRange, Tips.nearMaxRangeLabel);
                            });
                            MGUI.ToggleGroupEnd();
                        });
                    }
                    Foldouts.EndFoldout();
                }

                // Audio Link
                if (Foldouts.DoFoldout(foldouts, mat, me, _AudioLink, "Audio Link", Foldouts.Style.StandardToggle)) {
                    MGUI.ToggleGroup(_AudioLink.floatValue == 0);
                    MGUI.PropertyGroupParent(()=>{
                        MGUI.PropertyGroup(()=>{
                            me.ShaderProperty(_AudioLinkStrength, Tips.globalStrengthLabel);
                            MGUI.SliderMinMax01(_AudioLinkRemapMin, _AudioLinkRemapMax, Tips.globalRemapLabel, 1);
                        });
                    });

                    if (Foldouts.DoFoldout(foldouts, mat, "Filtering ", Foldouts.Style.Thin)) {
                        MGUI.PropertyGroupParent(()=>{
                            MGUI.PropertyGroup(()=>{
                                me.ShaderProperty(_AudioLinkFilterBand, Tips.bandLabel);
                                me.ShaderProperty(_AudioLinkFilterStrength, Tips.strengthLabel);
                                MGUI.SliderMinMax01(_AudioLinkRemapFilterMin, _AudioLinkRemapFilterMax, Tips.remapLabel, 1);
                            });
                        });
                    }
                    Foldouts.EndFoldout();

                    if (Foldouts.DoFoldout(foldouts, mat, "Distortion ", Foldouts.Style.Thin)) {
                        MGUI.PropertyGroupParent(()=>{
                            MGUI.PropertyGroup(()=>{
                                me.ShaderProperty(_AudioLinkDistortionBand, Tips.bandLabel);
                                me.ShaderProperty(_AudioLinkDistortionStrength, Tips.strengthLabel);
                                MGUI.SliderMinMax01(_AudioLinkRemapDistortionMin, _AudioLinkRemapDistortionMax, Tips.remapLabel, 1);
                            });
                        });
                    }
                    Foldouts.EndFoldout();

                    if (notOpaque){
                        if (Foldouts.DoFoldout(foldouts, mat, "Opacity", Foldouts.Style.Thin)) {
                            MGUI.PropertyGroupParent(()=>{
                                MGUI.PropertyGroup(()=>{
                                    me.ShaderProperty(_AudioLinkOpacityBand, Tips.bandLabel);
                                    me.ShaderProperty(_AudioLinkOpacityStrength, Tips.strengthLabel);
                                    MGUI.SliderMinMax01(_AudioLinkRemapOpacityMin, _AudioLinkRemapOpacityMax, Tips.remapLabel, 1);
                                });
                            });
                        }
                        Foldouts.EndFoldout();
                    }

                    if (Foldouts.DoFoldout(foldouts, mat, "Cutout", Foldouts.Style.Thin)) {
                        MGUI.PropertyGroupParent(()=>{
                            MGUI.PropertyGroup(()=>{
                                me.ShaderProperty(_AudioLinkCutoutBand, Tips.bandLabel);
                                me.ShaderProperty(_AudioLinkCutoutStrength, Tips.strengthLabel);
                                MGUI.SliderMinMax01(_AudioLinkRemapCutoutMin, _AudioLinkRemapCutoutMax, Tips.remapLabel, 1);
                            });
                        });
                    }
                    Foldouts.EndFoldout();

                    if (isProVersion && !notOpaque){
                        if (Foldouts.DoFoldout(foldouts, mat, "Outlines ", Foldouts.Style.Thin)) {
                            MGUI.PropertyGroupParent(()=>{
                                MGUI.PropertyGroup(()=>{
                                    me.ShaderProperty(_AudioLinkOutlineBand, Tips.bandLabel);
                                    me.ShaderProperty(_AudioLinkOutlineStrength, Tips.strengthLabel);
                                    MGUI.SliderMinMax01(_AudioLinkRemapOutlineMin, _AudioLinkRemapOutlineMax, Tips.remapLabel, 1);
                                });
                            });
                        }
                        Foldouts.EndFoldout();
                    }

                    if (Foldouts.DoFoldout(foldouts, mat, "Emission ", Foldouts.Style.Thin)) {
                        MGUI.PropertyGroupParent(()=>{
                            MGUI.PropertyGroup(()=>{
                                me.ShaderProperty(_AudioLinkEmissionBand, Tips.bandLabel);
                                me.ShaderProperty(_AudioLinkEmissionStrength, Tips.strengthLabel);
                                MGUI.SliderMinMax01(_AudioLinkRemapEmissionMin, _AudioLinkRemapEmissionMax, Tips.remapLabel, 1);
                            });
                        });
                    }
                    Foldouts.EndFoldout();
                    MGUI.Space6();
                    MGUI.ToggleGroupEnd();
                }
                Foldouts.EndFoldout();

                // Light Volumes
                if (_LightingToggle.floatValue > 0){
                    if (Foldouts.DoFoldout(foldouts, mat, me, _LightVolumesToggle, "Light Volumes", Foldouts.Style.StandardToggle)) {
                        MGUI.ToggleGroup(_LightVolumesToggle.floatValue == 0);
                        MGUI.PropertyGroupParent(() => {
                            MGUI.PropertyGroup(() => {
                                me.ShaderProperty(_LightVolumeStrength, Tips.strengthLabel);
                                if (_LightingToggle.floatValue == 1)
                                    MGUI.ToggleFloat(me, Tips.lightVolumeSpecLabel, _LightVolumeSpecularity, _LightVolumeSpecularityStrength);
                                me.ShaderProperty(_LightVolumeBias, Tips.lightVolumeBiasLabel);
                            });
                        });
                        MGUI.ToggleGroupEnd();
                    }
                    Foldouts.EndFoldout();
                }

                // Rendering
                if (Foldouts.DoFoldout(foldouts, mat, "Render Settings", Foldouts.Style.Standard)) {
                    MGUI.PropertyGroupParent(()=>{
                        MGUI.PropertyGroup(()=>{
                            if (!_QueueOffset.hasMixedValue)
                                _QueueOffset.floatValue = (int)_QueueOffset.floatValue;
                            me.ShaderProperty(_QueueOffset, Tips.queueOffsetLabel);
                            MGUI.SpaceN1();
                            MGUI.DummyProperty(Tips.renderQueueLabel, mat.renderQueue.ToString());
                            me.ShaderProperty(_Culling, Tips.cullingLabel);
                            me.ShaderProperty(_ZTest, Tips.zTestLabel);
                            me.EnableInstancingField();
                        });
                        MGUI.PropertyGroup(()=>{
                            me.ShaderProperty(_StencilRef, Tips.referenceValueLabel);
                            me.ShaderProperty(_StencilPass, Tips.passOperationLabel);
                            me.ShaderProperty(_StencilFail, Tips.failOperationLabel);
                            me.ShaderProperty(_StencilZFail, Tips.zFailOperationLabel);
                            me.ShaderProperty(_StencilCompare, Tips.compareFunctionLabel);
                        });
                    });
                }
                Foldouts.EndFoldout();
            }
            
            MGUI.DoFooter(versionLabel, "Particle-Shader");
        }

        // Set blending mode
        public static void SetBlendMode(Material mat) {
            switch (mat.GetInt("_BlendMode")) {
                case 0:
                    mat.SetOverrideTag("RenderType", "Transparent");
                    mat.EnableKeyword("_ALPHABLEND_ON");
                    mat.DisableKeyword("_ALPHAPREMULTIPLY_ON");
                    mat.DisableKeyword("_ALPHA_ADD_ON");
                    mat.DisableKeyword("_ALPHA_ADD_SOFT_ON");
                    mat.DisableKeyword("_ALPHA_MUL_ON");
                    mat.DisableKeyword("_ALPHA_MULX2_ON");
                    mat.SetInt("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.SrcAlpha);
                    mat.SetInt("_DstBlend", (int)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
                    mat.SetInt("_ZWrite", 0);
                    mat.renderQueue = (int)UnityEngine.Rendering.RenderQueue.Transparent+mat.GetInt("_QueueOffset");
                    break;
                case 1:
                    mat.SetOverrideTag("RenderType", "Transparent");
                    mat.DisableKeyword("_ALPHABLEND_ON");
                    mat.EnableKeyword("_ALPHAPREMULTIPLY_ON");
                    mat.DisableKeyword("_ALPHA_ADD_ON");
                    mat.DisableKeyword("_ALPHA_ADD_SOFT_ON");
                    mat.DisableKeyword("_ALPHA_MUL_ON");
                    mat.DisableKeyword("_ALPHA_MULX2_ON");
                    mat.SetInt("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.One);
                    mat.SetInt("_DstBlend", (int)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
                    mat.SetInt("_ZWrite", 0);
                    mat.renderQueue = (int)UnityEngine.Rendering.RenderQueue.Transparent+mat.GetInt("_QueueOffset");
                    break;
                case 2:
                    mat.SetOverrideTag("RenderType", "Transparent");
                    mat.DisableKeyword("_ALPHABLEND_ON");
                    mat.DisableKeyword("_ALPHAPREMULTIPLY_ON");
                    mat.EnableKeyword("_ALPHA_ADD_ON");
                    mat.DisableKeyword("_ALPHA_ADD_SOFT_ON");
                    mat.DisableKeyword("_ALPHA_MUL_ON");
                    mat.DisableKeyword("_ALPHA_MULX2_ON");
                    mat.SetInt("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.SrcAlpha);
                    mat.SetInt("_DstBlend", (int)UnityEngine.Rendering.BlendMode.One);
                    mat.SetInt("_ZWrite", 0);
                    mat.renderQueue = (int)UnityEngine.Rendering.RenderQueue.Transparent+mat.GetInt("_QueueOffset");
                    break;
                case 3:
                    mat.SetOverrideTag("RenderType", "Transparent");
                    mat.DisableKeyword("_ALPHABLEND_ON");
                    mat.DisableKeyword("_ALPHAPREMULTIPLY_ON");
                    mat.DisableKeyword("_ALPHA_ADD_ON");
                    mat.EnableKeyword("_ALPHA_ADD_SOFT_ON");
                    mat.DisableKeyword("_ALPHA_MUL_ON");
                    mat.DisableKeyword("_ALPHA_MULX2_ON");
                    mat.SetInt("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.One);
                    mat.SetInt("_DstBlend", (int)UnityEngine.Rendering.BlendMode.OneMinusSrcColor);
                    mat.SetInt("_ZWrite", 0);
                    mat.renderQueue = (int)UnityEngine.Rendering.RenderQueue.Transparent+mat.GetInt("_QueueOffset");
                    break;
                case 4:
                    mat.SetOverrideTag("RenderType", "Transparent");
                    mat.DisableKeyword("_ALPHABLEND_ON");
                    mat.DisableKeyword("_ALPHAPREMULTIPLY_ON");
                    mat.DisableKeyword("_ALPHA_ADD_ON");
                    mat.DisableKeyword("_ALPHA_ADD_SOFT_ON");
                    mat.EnableKeyword("_ALPHA_MUL_ON");
                    mat.DisableKeyword("_ALPHA_MULX2_ON");
                    mat.SetInt("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.Zero);
                    mat.SetInt("_DstBlend", (int)UnityEngine.Rendering.BlendMode.SrcColor);
                    mat.SetInt("_ZWrite", 0);
                    mat.renderQueue = (int)UnityEngine.Rendering.RenderQueue.Transparent+mat.GetInt("_QueueOffset");
                    break;
                case 5:
                    mat.SetOverrideTag("RenderType", "Transparent");
                    mat.DisableKeyword("_ALPHABLEND_ON");
                    mat.DisableKeyword("_ALPHAPREMULTIPLY_ON");
                    mat.DisableKeyword("_ALPHA_ADD_ON");
                    mat.DisableKeyword("_ALPHA_ADD_SOFT_ON");
                    mat.DisableKeyword("_ALPHA_MUL_ON");
                    mat.EnableKeyword("_ALPHA_MULX2_ON");
                    mat.SetInt("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.DstColor);
                    mat.SetInt("_DstBlend", (int)UnityEngine.Rendering.BlendMode.SrcColor);
                    mat.SetInt("_ZWrite", 0);
                    mat.renderQueue = (int)UnityEngine.Rendering.RenderQueue.Transparent+mat.GetInt("_QueueOffset");
                    break;
                case 6:
                    mat.DisableKeyword("_ALPHABLEND_ON");
                    mat.DisableKeyword("_ALPHAPREMULTIPLY_ON");
                    mat.DisableKeyword("_ALPHA_ADD_ON");
                    mat.DisableKeyword("_ALPHA_ADD_SOFT_ON");
                    mat.DisableKeyword("_ALPHA_MUL_ON");
                    mat.DisableKeyword("_ALPHA_MULX2_ON");
                    mat.SetInt("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.One);
                    mat.SetInt("_DstBlend", (int)UnityEngine.Rendering.BlendMode.Zero);
                    mat.SetInt("_ZWrite", 1);
                    if (mat.GetInt("_IsCutout") == 1 || (MGUI.IsProVersion(mat) && mat.GetInt("_Dissolve") == 1)){
                        mat.renderQueue = (int)UnityEngine.Rendering.RenderQueue.AlphaTest+mat.GetInt("_QueueOffset");
                        mat.SetOverrideTag("RenderType", "TransparentCutout");
                    }
                    else {
                        mat.renderQueue = (int)UnityEngine.Rendering.RenderQueue.Geometry+mat.GetInt("_QueueOffset");
                        mat.SetOverrideTag("RenderType", "Opaque");
                    }
                    break;
            }
        }

        void ApplyMaterialSettings(Material mat){
            bool isPro = MGUI.IsProVersion(mat);
            int blendMode = mat.GetInt("_BlendMode");
            int workflow = mat.GetInt("_Workflow");
            bool softening = mat.GetInt("_Softening") == 1 && blendMode != 6;
            bool distortion = mat.GetInt("_Distortion") == 1;
            bool distortUV = mat.GetInt("_DistortMainTex") == 1 && distortion;
            bool layering = mat.GetTexture("_SecondTex");
            bool pulse = mat.GetInt("_Pulse") == 1;
            bool falloff = mat.GetInt("_Falloff") == 1 && blendMode != 6;
            bool flipbook = mat.GetInt("_FlipbookBlending") == 1;
            bool cutout = mat.GetInt("_IsCutout") == 1;
            bool alphaMask = mat.GetTexture("_AlphaMask") && (blendMode != 6 || cutout) && mat.GetInt("_AlphaSource") == 1;
            bool filtering = mat.GetInt("_Filtering") == 1;
            bool audiolink = mat.GetInt("_AudioLink") == 1;
            bool lighting = mat.GetInt("_LightingToggle") == 1;
            bool simpleLighting = mat.GetInt("_LightingToggle") == 2;
            bool normalMap = mat.GetTexture("_NormalMapLighting") && lighting;
            bool reflections = mat.GetInt("_ReflectionsToggle") == 1 && lighting;
            bool specHighlight = mat.GetInt("_SpecularHighlightsToggle") == 1 && lighting;
            bool metallicMap = mat.GetTexture("_MetallicMap") && lighting && workflow == 0;
            bool roughnessMap = mat.GetTexture("_RoughnessMap") && lighting && workflow == 0;
            bool occlusionMap = mat.GetTexture("_OcclusionMap") && lighting && workflow == 0;
            bool packedMode = lighting && workflow == 1;
            bool filament = lighting && mat.GetInt("_ShadingModel") == 1;
            bool dissolve = isPro && mat.GetInt("_Dissolve") == 1;
            bool randomHue = isPro && mat.GetInt("_RandomHue") == 1;
            bool outlines = isPro && mat.GetInt("_Outlines") == 1 && blendMode == 6;
            bool outlineStencil = isPro && mat.GetInt("_OutlineStencilToggle") == 1;
            bool emission = mat.GetInt("_Emission") == 1 && (lighting || simpleLighting);
            bool rimLight = isPro && mat.GetInt("_RimLight") == 1;

            MGUI.SetKeyword(mat, "_ALPHATEST_ON", cutout);
            MGUI.SetKeyword(mat, "_FADING_ON", softening);
            MGUI.SetKeyword(mat, "_DISTORTION_ON", distortion);
            MGUI.SetKeyword(mat, "_DISTORTION_UV_ON", distortUV);
            MGUI.SetKeyword(mat, "_LAYERED_TEX_ON", layering);
            MGUI.SetKeyword(mat, "_PULSE_ON", pulse);
            MGUI.SetKeyword(mat, "_FALLOFF_ON", falloff);
            MGUI.SetKeyword(mat, "_FLIPBOOK_BLENDING", flipbook);
            MGUI.SetKeyword(mat, "_FILTERING_ON", filtering);
            MGUI.SetKeyword(mat, "_AUDIOLINK_ON", audiolink);
            MGUI.SetKeyword(mat, "_LIGHTING_ON", lighting);
            MGUI.SetKeyword(mat, "_LIGHTING_SIMPLE_ON", simpleLighting);
            MGUI.SetKeyword(mat, "_NORMALMAP_ON", normalMap);
            MGUI.SetKeyword(mat, "_REFLECTIONS_ON", reflections);
            MGUI.SetKeyword(mat, "_SPECULAR_HIGHLIGHTS_ON", specHighlight);
            MGUI.SetKeyword(mat, "_METALLIC_MAP_ON", metallicMap);
            MGUI.SetKeyword(mat, "_ROUGHNESS_MAP_ON", roughnessMap);
            MGUI.SetKeyword(mat, "_OCCLUSION_MAP_ON", occlusionMap);
            MGUI.SetKeyword(mat, "_WORKFLOW_PACKED_ON", packedMode);
            MGUI.SetKeyword(mat, "_FILAMENT_ON", filament);
            MGUI.SetKeyword(mat, "_DISSOLVE_ON", dissolve);
            MGUI.SetKeyword(mat, "_ALPHA_MASK_ON", alphaMask);
            MGUI.SetKeyword(mat, "_RANDOM_HUE_ON", randomHue);
            MGUI.SetKeyword(mat, "_EMISSION_ON", emission);
            MGUI.SetKeyword(mat, "_RIMLIGHT_ON", rimLight);
            MGUI.SetTimeSourceKeywords(mat);

            if (mat.HasProperty("_DFG") && mat.GetTexture("_DFG") == null)
                mat.SetTexture("_DFG", AssetDatabase.LoadAssetAtPath<Texture>(AssetDatabase.GUIDToAssetPath("a10c95bc318a7a444b0ea3229dd64b50")));

            mat.SetShaderPassEnabled("ForwardAdd", (lighting || simpleLighting) && blendMode != 4 && blendMode != 5);
            mat.SetShaderPassEnabled("Always", outlines);
            SetGrabPass(mat, MGUI.IsMobileBuildTarget());

            if (isPro){
                if (outlineStencil)
                    mat.SetInt("_OutlineCulling", 0);
                else
                    mat.SetInt("_OutlineCulling", 1);

                if (!outlineStencil){
                    mat.SetFloat("_OutlineStencilPass", mat.GetFloat("_StencilPass"));
                    mat.SetFloat("_OutlineStencilCompare", mat.GetFloat("_StencilCompare"));
                }
            }

            SetBlendMode(mat);
        }

        static void SetGrabPass(Material mat, bool mobile){
            mat.SetShaderPassEnabled("GrabPass", mat.GetInt("_Distortion") == 1 && mat.GetInt("_BlendMode") != 6 && !mobile);
        }

        public void SyncToBuildTarget(Material mat, bool mobile){
            SetGrabPass(mat, mobile);
        }

        void ApplyOutlineStencilConfig(Material mat){
            mat.SetFloat("_StencilPass", (float)UnityEngine.Rendering.StencilOp.Replace);
            mat.SetFloat("_StencilFail", (float)UnityEngine.Rendering.StencilOp.Keep);
            mat.SetFloat("_StencilZFail", (float)UnityEngine.Rendering.StencilOp.Keep);
            mat.SetFloat("_StencilCompare", (float)UnityEngine.Rendering.CompareFunction.Always);

            mat.SetFloat("_OutlineStencilPass", (float)UnityEngine.Rendering.StencilOp.Keep);
            mat.SetFloat("_OutlineStencilCompare", (float)UnityEngine.Rendering.CompareFunction.NotEqual);
        }

        void DoStencilReset(){
            _StencilRef.floatValue = 1f;
            _StencilPass.floatValue = (float)UnityEngine.Rendering.StencilOp.Keep;
            _StencilFail.floatValue = (float)UnityEngine.Rendering.StencilOp.Keep;
            _StencilZFail.floatValue = (float)UnityEngine.Rendering.StencilOp.Keep;
            _StencilCompare.floatValue = (float)UnityEngine.Rendering.CompareFunction.Always;
            _OutlineStencilPass.floatValue = (float)UnityEngine.Rendering.StencilOp.Keep;
            _OutlineStencilCompare.floatValue = (float)UnityEngine.Rendering.CompareFunction.Always;
        }

        public override void OnClosed(Material mat){
            base.OnClosed(mat);
            mat.SetShaderPassEnabled("ForwardAdd", true);
            mat.SetShaderPassEnabled("Always", true);
        }

        public override void AssignNewShaderToMaterial(Material mat, Shader oldShader, Shader newShader) {
            base.AssignNewShaderToMaterial(mat, oldShader, newShader);
            MGUI.ClearKeywords(mat);
            ApplyMaterialSettings(mat);
        }

        public override void ValidateMaterial(Material mat) => VariantSetup.Queue(mat, ApplyMaterialSettings);

        struct UVSettings {
            public int mode;
            public Vector4 scaleOffset;
            public Vector4 speed;
            public float polarRadius;
            public float polarRotation;
            public float polarSpeed;

            public static UVSettings Get(Material mat, string texName){
                return new UVSettings {
                    mode = MGUI.IsProVersion(mat) ? mat.GetInt(texName + "UVMode") : 0,
                    scaleOffset = TexturePacker.GetScaleOffset(mat, texName),
                    speed = mat.GetVector(texName + "Speed"),
                    polarRadius = mat.GetFloat(texName + "PolarRadius"),
                    polarRotation = mat.GetFloat(texName + "PolarRotation"),
                    polarSpeed = mat.GetFloat(texName + "PolarSpeed")
                };
            }

            public void Apply(Material mat, string texName){
                mat.SetInt(texName + "UVMode", mode);
                mat.SetTextureScale(texName, new Vector2(scaleOffset.x, scaleOffset.y));
                mat.SetTextureOffset(texName, new Vector2(scaleOffset.z, scaleOffset.w));
                mat.SetVector(texName + "Speed", speed);
                mat.SetFloat(texName + "PolarRadius", polarRadius);
                mat.SetFloat(texName + "PolarRotation", polarRotation);
                mat.SetFloat(texName + "PolarSpeed", polarSpeed);
            }

            public bool IsStatic => mode == 0 && speed.x == 0f && speed.y == 0f;

            public bool Matches(UVSettings other){
                if (mode != other.mode)
                    return false;
                if (mode == 1)
                    return polarRadius == other.polarRadius && polarRotation == other.polarRotation && polarSpeed == other.polarSpeed;
                return scaleOffset == other.scaleOffset && speed == other.speed;
            }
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
                    ApplyMaterialSettings(target);
                }
            }
            GUIUtility.ExitGUI();
        }

        static bool PackPBRTextures(Material mat){
            string[] maps = { "_OcclusionMap", "_RoughnessMap", "_MetallicMap" };
            UVSettings[] uvs = new UVSettings[maps.Length];
            UVSettings? sharedUV = null;
            bool allMatch = true;
            bool allStatic = true;
            for (int i = 0; i < maps.Length; i++){
                uvs[i] = UVSettings.Get(mat, maps[i]);
                if (!mat.GetTexture(maps[i]))
                    continue;
                if (sharedUV == null)
                    sharedUV = uvs[i];
                else if (!uvs[i].Matches(sharedUV.Value))
                    allMatch = false;
                allStatic &= uvs[i].IsStatic;
            }

            if (!allMatch && !allStatic){
                string message = $"The maps on {mat.name} use different scrolling or polar UV settings, which can't be combined into one packed map. "
                    + "Packing bakes in their tiling and drops the UV animation.";
                if (!EditorUtility.DisplayDialog("Pack Textures", message, "Pack Anyway", "Cancel"))
                    return false;
            }

            float metallic = mat.GetFloat("_Metallic");
            float roughness = mat.GetFloat("_Roughness");
            TexturePacker.Channel[] channels = {
                new TexturePacker.Channel(mat.GetTexture(maps[0]), 1, mat.GetFloat("_Occlusion"), 1f, true),
                new TexturePacker.Channel(mat.GetTexture(maps[1]), 1, roughness, roughness),
                new TexturePacker.Channel(mat.GetTexture(maps[2]), 1, metallic, metallic)
            };
            if (!allMatch){
                for (int i = 0; i < channels.Length; i++)
                    channels[i].scaleOffset = uvs[i].scaleOffset;
            }

            if (TexturePacker.PackTextures(mat, "_PackedMap", channels[0], channels[1], channels[2]) == null)
                return false;

            if (allMatch && sharedUV != null){
                sharedUV.Value.Apply(mat, "_PackedMap");
            }
            else {
                mat.SetInt("_PackedMapUVMode", 0);
                mat.SetVector("_PackedMapSpeed", Vector4.zero);
            }
            return true;
        }

        void DrawUVBlock(
            Material mat,
            TabMaterialEditor me,
            MaterialProperty texture,
            MaterialProperty uvMode,
            MaterialProperty speed,
            MaterialProperty polarRadius,
            MaterialProperty polarRotation,
            MaterialProperty polarSpeed
        ){
            if (texture.textureValue){
                if (MGUI.IsProVersion(mat)){
                    me.ShaderProperty(uvMode, Tips.uvModeLabel);
                    if (uvMode.floatValue != 1){
                        MGUI.TextureSOScroll(me, texture, speed);
                    }
                    else {
                        me.ShaderProperty(polarRadius, Tips.radiusLabel);
                        me.ShaderProperty(polarRotation, Tips.rotationLabel);
                        me.ShaderProperty(polarSpeed, Tips.rotationSpeedLabel);
                    }
                }
                else {
                    MGUI.TextureSOScroll(me, texture, speed);
                }
                MGUI.Space6();
            }
        }

        void CacheRenderersUsingThisMaterial(Material mat){
            m_RenderersUsingThisMaterial.Clear();

            ParticleSystemRenderer[] renderers = UnityEngine.Object.FindObjectsOfType(typeof(ParticleSystemRenderer)) as ParticleSystemRenderer[];
            foreach (ParticleSystemRenderer renderer in renderers)
            {
                if (renderer.sharedMaterial == mat)
                    m_RenderersUsingThisMaterial.Add(renderer);
            }
        }
    }
}