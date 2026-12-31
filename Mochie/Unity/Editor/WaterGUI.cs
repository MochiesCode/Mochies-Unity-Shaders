using System;
using System.Collections.Generic;
using System.Reflection;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace Mochie {

    public class WaterGUI {

        static FoldoutStates foldouts = new FoldoutStates();
        Toggles toggles = new Toggles(new string[] {
                "Shader Variant",
                "Base",
                "Normal Maps",
                "Primary",
                "Secondary",
                "Specularity",
                "Reflections",
                "Specular Highlights",
                "Depth Effects",
                "Caustics",
                "Fog",
                "Absorption",
                "Edge Fade",
                "Underwater",
                "Volumetric Lighting",
                "Depth of Field",
                "Meniscus",
                "Particles",
                "Waves",
                "Tessellation",
                "Shoaling",
                "FFT Waves",
                "Wave 1",
                "Wave 2",
                "Wave 3",
                "Wave 4",
                "Flipbook",
                "Foam",
                "Edge Foam",
                "Crest Foam",
                "Breaking Foam",
                "Placed Foam",
                "Shoreline",
                "Decals",
                "Wetness",
                "Flow Mapping",
                "Rain",
                "Emission",
                "Ocean",
                "AreaLit",
                "LTCGI",
                "Light Volumes",
                "Lightmap Settings",
                "Render Settings"
        }, 1, "Water-Shader", new Dictionary<string, string> {
                { "Shoaling", "shoaling-" },
                { "FFT Waves", "fft-waves-" },
                { "Wave 1", "waves-1-4" },
                { "Wave 2", "waves-1-4" },
                { "Wave 3", "waves-1-4" },
                { "Wave 4", "waves-1-4" },
                { "Shoreline", "shoreline-" },
                { "Meniscus", "meniscus-" },
                { "Particles", "particles-" },
                { "Tessellation", "tessellation-" },
                { "Breaking Foam", "breaking-foam-" },
                { "Decals", "decals-" },
                { "Ocean", "ocean-" },
        });

        string versionLabel = "v2.2";

        // Base
        MaterialProperty _Color = null;
        MaterialProperty _DepthTint = null;
        MaterialProperty _Roughness = null;
        MaterialProperty _MainTex = null;
        MaterialProperty _MainTexScroll = null;
        MaterialProperty _BaseColorDistortionStrength = null;
        MaterialProperty _BaseColorStochasticToggle = null;
        MaterialProperty _RoughnessMap = null;
        MaterialProperty _Metallic = null;
        MaterialProperty _MetallicMap = null;
        MaterialProperty _Opacity = null;
        MaterialProperty _OpacityMask = null;
        MaterialProperty _OpacityMaskScroll = null;
        MaterialProperty _DistortionStrength = null;
        MaterialProperty _SnellsWindow = null;
        MaterialProperty _SnellsWindowBrightness = null;

        // Normal Maps
        MaterialProperty _NormalMap0 = null;
        MaterialProperty _NormalStr0 = null;
        MaterialProperty _NormalMapScale0 = null;
        MaterialProperty _NormalMapScroll0 = null;
        MaterialProperty _NormalMap1 = null;
        MaterialProperty _NormalStr1 = null;
        MaterialProperty _NormalMapScale1 = null;
        MaterialProperty _NormalMapScroll1 = null;
        MaterialProperty _Normal0StochasticToggle = null;
        MaterialProperty _Normal1StochasticToggle = null;
        MaterialProperty _NormalMapMode = null;
        MaterialProperty _NormalMapFlipbook = null;
        MaterialProperty _NormalMapFlipbookScale = null;
        MaterialProperty _NormalMapFlipbookStrength = null;
        MaterialProperty _NormalMapFlipbookSpeed = null;

        // Flow Mapping
        MaterialProperty _FlowToggle = null;
        MaterialProperty _FlowMap = null;
        MaterialProperty _FlowMapUV = null;
        MaterialProperty _FlowSpeed = null;
        MaterialProperty _FlowStrength = null;
        MaterialProperty _FlowMapScale = null;
        MaterialProperty _BlendNoise = null;
        MaterialProperty _BlendNoiseScale = null;
        MaterialProperty _BlendNoiseSource = null;
        MaterialProperty _VisualizeFlowmap = null;
        MaterialProperty _NormalFlowToggle = null;
        MaterialProperty _BaseColorFlowToggle = null;
        MaterialProperty _RoughnessFlowToggle = null;
        MaterialProperty _MetallicFlowToggle = null;
        MaterialProperty _FoamFlowToggle = null;

        // Foam
        MaterialProperty _FoamToggle = null;
        MaterialProperty _FoamTex = null;
        MaterialProperty _FoamTexScale = null;
        MaterialProperty _FoamTexScroll = null;
        MaterialProperty _FoamThreshold = null;
        MaterialProperty _FoamTex2 = null;
        MaterialProperty _FoamTex2Scale = null;
        MaterialProperty _FoamThreshold2 = null;
        MaterialProperty _FoamColor = null;
        MaterialProperty _FoamRoughness = null;
        MaterialProperty _FoamSwayStrength = null;
        MaterialProperty _FoamSwayThreshold = null;
        MaterialProperty _FoamNoiseTex = null;
        MaterialProperty _FoamNoiseTexScale = null;
        MaterialProperty _FoamNoiseTexScroll = null;
        MaterialProperty _FoamNoiseTexStrength = null;
        MaterialProperty _FoamNormalToggle = null;
        MaterialProperty _FoamNormalStrength = null;
        MaterialProperty _EdgeFoamToggle = null;
        MaterialProperty _FoamPower = null;
        MaterialProperty _FoamEdgeStrength = null;
        MaterialProperty _CrestFoamToggle = null;
        MaterialProperty _CrestFoamThreshold = null;
        MaterialProperty _CrestFoamStrength = null;
        MaterialProperty _PlacedFoamToggle = null;
        MaterialProperty _FoamMode = null;
        MaterialProperty _FoamVertexColorChannel = null;
        MaterialProperty _FoamStrength = null;
        MaterialProperty _FoamMap = null;
        MaterialProperty _FoamMapUVSet = null;

        // Emission
        MaterialProperty _EmissionMap = null;
        MaterialProperty _EmissionColor = null;
        MaterialProperty _EmissionMapScroll = null;
        MaterialProperty _EmissionDistortionStrength = null;
        MaterialProperty _EmissionFlowToggle = null;
        MaterialProperty _AudioLink = null;
        MaterialProperty _AudioLinkBand = null;
        MaterialProperty _AudioLinkStrength = null;

        // Rain
        MaterialProperty _RainToggle = null;
        MaterialProperty _RippleScale = null;
        MaterialProperty _RippleSpeed = null;
        MaterialProperty _RippleStr = null;
        MaterialProperty _RippleSize = null;
        MaterialProperty _RippleDensity = null;
        MaterialProperty _RippleMask = null;

        // Edge Fade
        MaterialProperty _EdgeFadeToggle = null;
        MaterialProperty _EdgeFadePower = null;
        MaterialProperty _EdgeFadeOffset = null;

        // Light Volumes
        MaterialProperty _LightVolumesToggle = null;
        MaterialProperty _LightVolumeStrength = null;
        MaterialProperty _LightVolumeSpecularity = null;
        MaterialProperty _LightVolumeSpecularityStrength = null;
        MaterialProperty _LightVolumeBias = null;
        MaterialProperty _AdditiveLightVolumesToggle = null;
        MaterialProperty _AdditiveLightVolumeStrength = null;

        // AreaLit
        MaterialProperty _AreaLitToggle = null;
        MaterialProperty _AreaLitMask = null;
        MaterialProperty _AreaLitStrength = null;
        MaterialProperty _AreaLitRoughnessMult = null;
        MaterialProperty _AreaLitSpecularOcclusion = null;
        MaterialProperty _OpaqueLights = null;
        MaterialProperty _LightMesh = null;
        MaterialProperty _LightTex0 = null;
        MaterialProperty _LightTex1 = null;
        MaterialProperty _LightTex2 = null;
        MaterialProperty _LightTex3 = null;

        // LTCGI
        MaterialProperty _LTCGI = null;
        MaterialProperty _LTCGIStrength = null;
        MaterialProperty _LTCGIRoughness = null;
        MaterialProperty _LTCGISpecularOcclusion = null;
        MaterialProperty _LTCGI_SpecularColor = null;

        // Lightmap Settings
        MaterialProperty _BicubicSampling = null;
        MaterialProperty _BAKERY_LMSPEC = null;
        MaterialProperty _BakeryLMSpecStrength = null;
        MaterialProperty _BakeryLMSpecRoughness = null;
        MaterialProperty _LightmapDistortion = null;
        MaterialProperty _GodRaysLightmapThresholdMin = null;
        MaterialProperty _GodRaysLightmapThresholdMax = null;
        MaterialProperty _IndirectStrength = null;
        MaterialProperty _IndirectSaturation = null;
        MaterialProperty _BakeryMode = null;
        MaterialProperty _FogContribution = null;
        MaterialProperty _WaterMapSize = null;

        // Waves
        MaterialProperty _VertOffsetToggle = null;
        MaterialProperty _WaveSpeedGlobal = null;
        MaterialProperty _WaveScaleGlobal = null;
        MaterialProperty _WaveStrengthGlobal = null;
        MaterialProperty _WaveDirectionGlobal = null;
        MaterialProperty _WaveToggle0 = null;
        MaterialProperty _WaveToggle1 = null;
        MaterialProperty _WaveToggle2 = null;
        MaterialProperty _WaveToggle3 = null;
        MaterialProperty _WaveSpeed0 = null;
        MaterialProperty _WaveSpeed1 = null;
        MaterialProperty _WaveSpeed2 = null;
        MaterialProperty _WaveSpeed3 = null;
        MaterialProperty _WaveScale0 = null;
        MaterialProperty _WaveScale1 = null;
        MaterialProperty _WaveScale2 = null;
        MaterialProperty _WaveScale3 = null;
        MaterialProperty _WaveStrength0 = null;
        MaterialProperty _WaveStrength1 = null;
        MaterialProperty _WaveStrength2 = null;
        MaterialProperty _WaveStrength3 = null;
        MaterialProperty _WaveDirection0 = null;
        MaterialProperty _WaveDirection1 = null;
        MaterialProperty _WaveDirection2 = null;
        MaterialProperty _WaveDirection3 = null;
        MaterialProperty _WaveWarpStrength = null;
        MaterialProperty _WaveWarpScale = null;
        MaterialProperty _WaveWarpSpeed = null;
        MaterialProperty _EdgeCalm = null;
        MaterialProperty _VertexOffsetMask = null;
        MaterialProperty _VertexOffsetMaskChannel = null;
        MaterialProperty _VertexOffsetMaskStrength = null;
        MaterialProperty _SubsurfaceToggle = null;
        MaterialProperty _SubsurfaceStrength = null;
        MaterialProperty _SubsurfaceThreshold = null;
        MaterialProperty _VertOffsetFlipbookToggle = null;
        MaterialProperty _VertOffsetFlipbook = null;
        MaterialProperty _VertOffsetFlipbookStrength = null;
        MaterialProperty _VertOffsetFlipbookSpeed = null;

        // Wetness
        MaterialProperty _WetnessToggle = null;
        MaterialProperty _WetnessMapSize = null;
        MaterialProperty _WetnessDryingTime = null;

        // Specularity
        MaterialProperty _SpecularOcclusionToggle = null;
        MaterialProperty _SpecularOcclusionStrength = null;
        MaterialProperty _ReflectionsToggle = null;
        MaterialProperty _Reflections = null;
        MaterialProperty _ReflStrength = null;
        MaterialProperty _ReflTint = null;
        MaterialProperty _SSR = null;
        MaterialProperty _SSRStrength = null;
        MaterialProperty _EdgeFadeSSR = null;
        MaterialProperty _SSRSteps = null;
        MaterialProperty _VRSSR = null;
        MaterialProperty _ReflCube = null;
        MaterialProperty _ReflCubeRotation = null;
        MaterialProperty _MirrorNormalOffsetSwizzle = null;
        MaterialProperty _SpecularToggle = null;
        MaterialProperty _SpecStrength = null;
        MaterialProperty _SpecTint = null;
        MaterialProperty _LightDirToggle = null;
        MaterialProperty _LightDir = null;

        // Depth Effects
        MaterialProperty _DepthEffectsToggle = null;
        MaterialProperty _FogToggle = null;
        MaterialProperty _AbsorptionToggle = null;
        MaterialProperty _CausticsToggle = null;
        MaterialProperty _CausticsOpacity = null;
        MaterialProperty _CausticsIndirect = null;
        MaterialProperty _CausticsDisp = null;
        MaterialProperty _CausticsSway = null;
        MaterialProperty _CausticsColor = null;
        MaterialProperty _FogDistance = null;
        MaterialProperty _FogGradient = null;
        MaterialProperty _AbsorptionColor = null;
        MaterialProperty _AbsorptionDistance = null;
        MaterialProperty _AbsorptionDepth = null;

        // Underwater
        MaterialProperty _UnderwaterToggle = null;
        MaterialProperty _FalloffDepth = null;
        MaterialProperty _VolumetricLighting = null;
        MaterialProperty _FogShade = null;
        MaterialProperty _FogSunGlow = null;
        MaterialProperty _DoFToggle = null;
        MaterialProperty _BlurSamples = null;
        MaterialProperty _BlurStr = null;
        MaterialProperty _Radius = null;
        MaterialProperty _Fade = null;
        MaterialProperty _BlurDepthAware = null;

        // Render Settings
        MaterialProperty _TransparencyMode = null;
        MaterialProperty _ZWrite = null;
        MaterialProperty _TexCoordSpace = null;
        MaterialProperty _GlobalTexCoordScaleUV = null;
        MaterialProperty _GlobalTexCoordScaleWorld = null;
        MaterialProperty _QueueOffset = null;
        MaterialProperty _CullMode = null;
        MaterialProperty _TimeSource = null;
        MaterialProperty _StencilRef = null;

        const string TANoiseGUID = "c29b465ac9f3944508dfdf1555925ed5";
        static readonly string[,] causticsSlots = {
            { "_NormalMap0", "_NormalMapCaustics0", "_NormalMapCausticsData0" },
            { "_NormalMap1", "_NormalMapCaustics1", "_NormalMapCausticsData1" },
        };

        // Mochie Pro's settings, drawn in their tabs
        internal static Func<WaterGUI, List<string>, bool> findPro;
        internal static Action<WaterGUI> drawWaves, drawWavesEnd, drawFoam, drawFoamTrail, drawShoreline, drawDecals, drawOcean, drawUnderwater;
        // Draws Edge Foam's Source, true when it's Shoreline
        internal static Func<WaterGUI, bool> drawEdgeFoamSource;
        internal static Action<Material> setProKeywords;

        internal TabMaterialEditor me;
        internal Material mat;
        MaterialProperty[] props;
        bool pro;

        public void OnGUI(MaterialEditor matEditor, MaterialProperty[] props){

            me = new TabMaterialEditor(matEditor);

            if (!me.isVisible)
                return;

            mat = (Material)me.target;
            this.props = props;
            List<string> missing = new List<string>();
            foreach (FieldInfo field in GetType().GetFields(BindingFlags.NonPublic | BindingFlags.Instance)){
                if (field.FieldType != typeof(MaterialProperty))
                    continue;
                MaterialProperty prop = Prop(field.Name);
                field.SetValue(this, prop);
                if (prop == null)
                    missing.Add(field.Name);
            }
            pro = findPro != null && findPro(this, missing);
            if (missing.Count > 0){
                MGUI.DisplayError("The shader doesn't have " + string.Join(", ", missing) + ", so the default inspector draws instead.");
                matEditor.PropertiesDefaultGUI(props);
                return;
            }

            if (!foldouts.ContainsKey(mat))
                foldouts.Add(mat, toggles);

            foreach (Material m in me.targets){
                SetTextures(m);
                SetBlendMode(m, false);
            }

            int transMode = mat.GetInt("_TransparencyMode");

            // Water Mobile reads its water map instead of the depth texture
            bool mobile = WaterMobile.IsMobile(mat);
            List<string> depthFeatures = new List<string>();
            if (transMode > 0 && _DepthEffectsToggle.floatValue == 1 && !mobile){
                depthFeatures.Add("Depth Effects");
                if (transMode == 2 && _SSR.floatValue == 1 && _ReflectionsToggle.floatValue == 1 && _Reflections.floatValue != 2)
                    depthFeatures.Add("Screen Space Reflections");
                if (transMode == 2 && _UnderwaterToggle.floatValue == 1)
                    depthFeatures.Add("Underwater");
            }

            Rect header = MGUI.DoHeader(mobile ? "WATER MOBILE" : pro ? "WATER PRO" : "WATER");
            WaterMaps.DrawHeader(MGUI.DepthLightButton(header, depthFeatures), Array.ConvertAll(me.targets, t => (Material)t));

            EditorGUI.BeginChangeCheck(); {

                // Shader Variant
                Foldouts.DoFoldout(foldouts, mat, "Shader Variant", 1, Foldouts.Style.StandardButton);
                if (Foldouts.DoFoldoutButton(MGUI.collapseLabel, 11)) Toggles.CollapseFoldouts(mat, foldouts, 2);
                if (Foldouts.BeginFoldout(foldouts, mat, "Shader Variant")) {
                    MGUI.PropertyGroupParent(()=>{
                        MGUI.PropertyGroup(()=>{
                            me.ShaderProperty(_TimeSource, WaterTips.timeSourceLabel);
                            EditorGUI.BeginChangeCheck();
                            me.ShaderProperty(_TransparencyMode, WaterTips.blendingModeLabel);
                            if (EditorGUI.EndChangeCheck()){
                                foreach (Material m in me.targets)
                                    SetBlendMode(m, true);
                            }
                            MGUI.Vector3FieldToggle(WaterTips.lightDirectionLabel, _LightDirToggle, _LightDir);
                        });
                        MGUI.PropertyGroup(()=>{
                            me.ShaderProperty(_TexCoordSpace, WaterTips.waterTexCoordSpaceLabel);
                            if (_TexCoordSpace.floatValue == 1f)
                                me.ShaderProperty(_GlobalTexCoordScaleWorld, WaterTips.textureCoordinateScaleLabel);
                            else
                                me.ShaderProperty(_GlobalTexCoordScaleUV, WaterTips.textureCoordinateScaleLabel);
                        });
                    });
                }
                Foldouts.EndFoldout();

                // Base
                if (Foldouts.DoFoldout(foldouts, mat, "Base", Foldouts.Style.Standard)) {
                    MGUI.PropertyGroupParent(()=>{
                        MGUI.PropertyGroup(()=>{
                            me.TexturePropertySingleLine(WaterTips.baseColorLabel, _MainTex);
                            if (_MainTex.textureValue){
                                MGUI.TextureSOScroll(me, _MainTex, _MainTexScroll);
                                me.ShaderProperty(_BaseColorDistortionStrength, WaterTips.distortionStrengthLabel);
                                me.ShaderProperty(_BaseColorStochasticToggle, WaterTips.stochasticLabel);
                                MGUI.Space4();
                            }
                            if (transMode > 0){
                                me.TexturePropertySingleLine(WaterTips.opacityLabel, _OpacityMask, _Opacity);
                                MGUI.TextureSOScroll(me, _OpacityMask, _OpacityMaskScroll, _OpacityMask.textureValue);
                            }
                            me.TexturePropertySingleLine(WaterTips.roughnessLabel, _RoughnessMap, _Roughness);
                            MGUI.TextureSO(me, _RoughnessMap, _RoughnessMap.textureValue);
                            me.TexturePropertySingleLine(WaterTips.metallicLabel, _MetallicMap, _Metallic);
                            MGUI.TextureSO(me, _MetallicMap, _MetallicMap.textureValue);
                        });
                        MGUI.PropertyGroup(()=>{
                            me.ShaderProperty(_Color, WaterTips.surfaceTintLabel);
                            me.ShaderProperty(_DepthTint, WaterTips.depthTintLabel);
                            me.ShaderProperty(_SnellsWindow, WaterTips.snellsWindowLabel);
                            if (_SnellsWindow.floatValue == 1)
                                me.ShaderProperty(_SnellsWindowBrightness, WaterTips.snellsWindowBrightnessLabel);
                        });
                    });
                }
                Foldouts.EndFoldout();

                // Normal Maps
                if (Foldouts.DoFoldout(foldouts, mat, "Normal Maps", Foldouts.Style.Standard)) {
                    MGUI.PropertyGroupParent(()=>{
                        MGUI.PropertyGroup(()=>{
                            me.ShaderProperty(_NormalMapMode, WaterTips.normalMapModeLabel);
                            if (!mobile)
                                me.ShaderProperty(_DistortionStrength, WaterTips.refractionStrengthLabel);
                        });
                        if (_NormalMapMode.floatValue == 1){
                            MGUI.PropertyGroup(()=>{
                                me.TexturePropertySingleLine(WaterTips.normalMapFlipbookLabel, _NormalMapFlipbook);
                                MGUI.Vector2Field(_NormalMapFlipbookScale, WaterTips.flipbookScaleLabel);
                                me.ShaderProperty(_NormalMapFlipbookStrength, WaterTips.strengthLabel);
                                me.ShaderProperty(_NormalMapFlipbookSpeed, WaterTips.flipbookSpeedLabel);
                            });
                        }
                    });
                    if (_NormalMapMode.floatValue != 1){
                        DoNormalMapFoldout("Primary", _NormalMap0, _NormalStr0, _NormalMapScale0, _NormalMapScroll0, _Normal0StochasticToggle);
                        DoNormalMapFoldout("Secondary", _NormalMap1, _NormalStr1, _NormalMapScale1, _NormalMapScroll1, _Normal1StochasticToggle);
                    }
                    MGUI.Space6();
                }
                Foldouts.EndFoldout();

                // Specularity
                if (Foldouts.DoFoldout(foldouts, mat, "Specularity", Foldouts.Style.Standard)) {
                    MGUI.PropertyGroupParent(()=>{
                        MGUI.PropertyGroup(()=>{
                            MGUI.ToggleSlider(me, WaterTips.specularOcclusionLabel, _SpecularOcclusionToggle, _SpecularOcclusionStrength);
                        });
                    });
                    if (Foldouts.DoFoldout(foldouts, mat, me, _ReflectionsToggle, "Reflections", Foldouts.Style.ThinToggle)) {
                        MGUI.PropertyGroupParent(()=>{
                            MGUI.ToggleGroup(_ReflectionsToggle.floatValue == 0);
                            MGUI.PropertyGroup(()=>{
                                me.ShaderProperty(_Reflections, WaterTips.reflSourceLabel);
                                if (_Reflections.floatValue == 1){
                                    me.TexturePropertySingleLine(WaterTips.cubemapLabel, _ReflCube, _ReflTint);
                                    MGUI.Vector3Field(_ReflCubeRotation, WaterTips.rotationLabel, false);
                                }
                                else {
                                    if (_Reflections.floatValue == 2)
                                        me.ShaderProperty(_MirrorNormalOffsetSwizzle, WaterTips.mirrorNormalSwizzleLabel);
                                    me.ShaderProperty(_ReflTint, WaterTips.tintLabel);
                                }
                                me.ShaderProperty(_ReflStrength, WaterTips.strengthLabel);
                                if (transMode == 2 && _Reflections.floatValue != 2 && _DepthEffectsToggle.floatValue == 1 && !mobile){
                                    MGUI.ToggleFloat(me, WaterTips.ssrLabel, _SSR, _SSRStrength);
                                    if (_SSR.floatValue > 0){
                                        me.ShaderProperty(_EdgeFadeSSR, WaterTips.ssrEdgeFadeLabel);
                                        me.ShaderProperty(_SSRSteps, WaterTips.ssrStepsLabel);
                                        me.ShaderProperty(_VRSSR, WaterTips.enableInVRLabel);
                                    }
                                }
                            });
                            MGUI.ToggleGroupEnd();
                            if (_ReflectionsToggle.floatValue == 1 && _Reflections.floatValue == 2)
                                MGUI.DisplayWarning(WaterTips.mirrorWarning);
                        });
                    }
                    Foldouts.EndFoldout();

                    if (Foldouts.DoFoldout(foldouts, mat, me, _SpecularToggle, "Specular Highlights", Foldouts.Style.ThinToggle)) {
                        MGUI.PropertyGroupParent(()=>{
                            MGUI.ToggleGroup(_SpecularToggle.floatValue == 0);
                            MGUI.PropertyGroup(()=>{
                                me.ShaderProperty(_SpecTint, WaterTips.tintLabel);
                                me.ShaderProperty(_SpecStrength, WaterTips.strengthLabel);
                            });
                            MGUI.ToggleGroupEnd();
                        });
                    }
                    Foldouts.EndFoldout();
                    MGUI.Space6();
                }
                Foldouts.EndFoldout();

                // Depth Effects
                if (transMode > 0){
                    if (Foldouts.DoFoldout(foldouts, mat, me, _DepthEffectsToggle, "Depth Effects", Foldouts.Style.StandardToggle)) {
                        MGUI.ToggleGroup(_DepthEffectsToggle.floatValue == 0);
                        MGUI.Space6();

                        // Caustics
                        if (!mobile){
                            if (Foldouts.DoFoldout(foldouts, mat, me, _CausticsToggle, "Caustics", Foldouts.Style.ThinToggle)) {
                                MGUI.PropertyGroupParent(()=>{
                                    MGUI.ToggleGroup(_CausticsToggle.floatValue == 0);
                                    MGUI.PropertyGroup(()=>{
                                        me.ShaderProperty(_CausticsColor, WaterTips.colorLabel);
                                        me.ShaderProperty(_CausticsOpacity, WaterTips.strengthLabel);
                                        me.ShaderProperty(_CausticsIndirect, WaterTips.causticsIndirectLabel);
                                        me.ShaderProperty(_CausticsDisp, WaterTips.causticsDispersionLabel);
                                        me.ShaderProperty(_CausticsSway, WaterTips.causticsSwayLabel);
                                    });
                                    MGUI.ToggleGroupEnd();
                                });
                            }
                            Foldouts.EndFoldout();
                        }

                        // Fog
                        if (Foldouts.DoFoldout(foldouts, mat, me, _FogToggle, "Fog", Foldouts.Style.ThinToggle)) {
                            MGUI.PropertyGroupParent(()=>{
                                MGUI.ToggleGroup(_FogToggle.floatValue == 0);
                                MGUI.PropertyGroup(()=>{
                                    me.ShaderProperty(_FogDistance, WaterTips.fogDistanceLabel);
                                    me.ShaderProperty(_FogGradient, WaterTips.fogGradientLabel);
                                });
                                MGUI.ToggleGroupEnd();
                            });
                        }
                        Foldouts.EndFoldout();

                        // Absorption
                        if (Foldouts.DoFoldout(foldouts, mat, me, _AbsorptionToggle, "Absorption", Foldouts.Style.ThinToggle)) {
                            MGUI.PropertyGroupParent(()=>{
                                MGUI.ToggleGroup(_AbsorptionToggle.floatValue == 0);
                                MGUI.PropertyGroup(()=>{
                                    me.ShaderProperty(_AbsorptionColor, WaterTips.absorptionColorLabel);
                                    me.ShaderProperty(_AbsorptionDistance, WaterTips.absorptionDistanceLabel);
                                    me.ShaderProperty(_AbsorptionDepth, WaterTips.absorptionDepthLabel);
                                });
                                MGUI.ToggleGroupEnd();
                            });
                        }
                        Foldouts.EndFoldout();

                        // Edge Fade
                        if (Foldouts.DoFoldout(foldouts, mat, me, _EdgeFadeToggle, "Edge Fade", Foldouts.Style.ThinToggle)) {
                            MGUI.PropertyGroupParent(()=>{
                                MGUI.PropertyGroup(()=>{
                                    MGUI.ToggleGroup(_EdgeFadeToggle.floatValue == 0);
                                    me.ShaderProperty(_EdgeFadePower, WaterTips.powerLabel);
                                    me.ShaderProperty(_EdgeFadeOffset, WaterTips.offsetLabel);
                                    MGUI.ToggleGroupEnd();
                                });
                            });
                        }
                        Foldouts.EndFoldout();

                        // Underwater
                        if (transMode == 2 && !mobile){
                            if (Foldouts.DoFoldout(foldouts, mat, me, _UnderwaterToggle, "Underwater", Foldouts.Style.ThinToggle)) {
                                MGUI.ToggleGroup(_UnderwaterToggle.floatValue == 0);
                                DoUnderwater();
                                MGUI.ToggleGroupEnd();
                            }
                            Foldouts.EndFoldout();
                        }

                        MGUI.Space6();
                        MGUI.ToggleGroupEnd();
                    }
                    Foldouts.EndFoldout();
                }

                // Waves
                if (Foldouts.DoFoldout(foldouts, mat, me, _VertOffsetToggle, "Waves", Foldouts.Style.StandardToggle)) {
                    MGUI.ToggleGroup(_VertOffsetToggle.floatValue == 0);
                    MGUI.PropertyGroupParent(()=>{
                        MGUI.PropertyGroup(()=>{
                            me.ShaderProperty(_WaveStrengthGlobal, WaterTips.strengthLabel);
                            me.ShaderProperty(_WaveScaleGlobal, WaterTips.scaleLabel);
                            me.ShaderProperty(_WaveSpeedGlobal, WaterTips.speedLabel);
                            me.ShaderProperty(_WaveDirectionGlobal, WaterTips.directionLabel);
                        });
                        if (!mobile){
                            MGUI.PropertyGroup(()=>{
                                me.ShaderProperty(_WaveWarpStrength, WaterTips.waveWarpStrengthLabel);
                                me.ShaderProperty(_WaveWarpScale, WaterTips.warpScaleLabel);
                                me.ShaderProperty(_WaveWarpSpeed, WaterTips.warpSpeedLabel);
                            });
                        }
                        MGUI.PropertyGroup(()=>{
                            me.ShaderProperty(_EdgeCalm, WaterTips.edgeCalmLabel);
                            me.TexturePropertySingleLine(WaterTips.waveMaskLabel, _VertexOffsetMask, _VertexOffsetMaskStrength, _VertexOffsetMaskChannel);
                            MGUI.TextureSO(me, _VertexOffsetMask, _VertexOffsetMask.textureValue);
                        });
                        MGUI.PropertyGroup(()=>{
                            MGUI.ToggleSlider(me, WaterTips.subsurfaceLabel, _SubsurfaceToggle, _SubsurfaceStrength);
                            if (_SubsurfaceToggle.floatValue == 1)
                                me.ShaderProperty(_SubsurfaceThreshold, WaterTips.subsurfaceThresholdLabel);
                        });
                    });
                    DoWaveFoldout("Wave 1", _WaveToggle0, _WaveStrength0, _WaveScale0, _WaveSpeed0, _WaveDirection0);
                    DoWaveFoldout("Wave 2", _WaveToggle1, _WaveStrength1, _WaveScale1, _WaveSpeed1, _WaveDirection1);
                    DoWaveFoldout("Wave 3", _WaveToggle2, _WaveStrength2, _WaveScale2, _WaveSpeed2, _WaveDirection2);
                    DoWaveFoldout("Wave 4", _WaveToggle3, _WaveStrength3, _WaveScale3, _WaveSpeed3, _WaveDirection3);
                    if (pro)
                        drawWaves?.Invoke(this);
                    DoWaveFlipbookFoldout();
                    if (pro)
                        drawWavesEnd?.Invoke(this);
                    MGUI.Space6();
                    MGUI.ToggleGroupEnd();
                }
                Foldouts.EndFoldout();

                // Foam
                if (Foldouts.DoFoldout(foldouts, mat, me, _FoamToggle, "Foam", Foldouts.Style.StandardToggle)) {
                    MGUI.ToggleGroup(_FoamToggle.floatValue == 0);
                    MGUI.PropertyGroupParent(()=>{
                        MGUI.PropertyGroup(()=>{
                            me.TexturePropertySingleLine(WaterTips.foamTextureLabel, _FoamTex, _FoamColor);
                            MGUI.Vector2Field(_FoamTexScale, WaterTips.scaleLabel);
                            MGUI.Vector2Field(_FoamTexScroll, WaterTips.scrollingLabel);
                            MGUI.ToggleFloat(me, WaterTips.foamNormalLabel, _FoamNormalToggle, _FoamNormalStrength);
                            me.ShaderProperty(_FoamThreshold, WaterTips.foamThresholdLabel);
                            me.ShaderProperty(_FoamRoughness, WaterTips.foamRoughnessLabel);
                            if (pro)
                                drawFoamTrail?.Invoke(this);
                        });
                        MGUI.PropertyGroup(()=>{
                            me.TexturePropertySingleLine(WaterTips.laceTextureLabel, _FoamTex2);
                            MGUI.Vector2Field(_FoamTex2Scale, WaterTips.scaleLabel);
                            me.ShaderProperty(_FoamThreshold2, WaterTips.laceThresholdLabel);
                        });
                        if (!mobile){
                            MGUI.PropertyGroup(()=>{
                                me.TexturePropertySingleLine(WaterTips.noiseTextureLabel, _FoamNoiseTex);
                                MGUI.Vector2Field(_FoamNoiseTexScale, WaterTips.scaleLabel);
                                MGUI.Vector2Field(_FoamNoiseTexScroll, WaterTips.scrollingLabel);
                                me.ShaderProperty(_FoamNoiseTexStrength, WaterTips.foamNoiseLabel);
                            });
                        }
                        MGUI.PropertyGroup(()=>{
                            me.ShaderProperty(_FoamSwayStrength, WaterTips.foamSwayStrengthLabel);
                            me.ShaderProperty(_FoamSwayThreshold, WaterTips.foamSwayThresholdLabel);
                        });
                    });

                    if (Foldouts.DoFoldout(foldouts, mat, me, _EdgeFoamToggle, "Edge Foam", Foldouts.Style.ThinToggle)) {
                        MGUI.PropertyGroupParent(()=>{
                            MGUI.PropertyGroup(()=>{
                                MGUI.ToggleGroup(_EdgeFoamToggle.floatValue == 0);
                                // Water Pro's Shoreline source reads the shore map. Opaque water takes its thickness from the
                                // water map, so neither needs the depth texture
                                bool shoreline = pro && drawEdgeFoamSource != null && drawEdgeFoamSource(this);
                                if (!shoreline)
                                    me.ShaderProperty(_FoamPower, WaterTips.foamPowerLabel);
                                me.ShaderProperty(_FoamEdgeStrength, WaterTips.foamEdgeStrengthLabel);
                                MGUI.ToggleGroupEnd();
                            });
                        });
                    }
                    Foldouts.EndFoldout();

                    if (Foldouts.DoFoldout(foldouts, mat, me, _CrestFoamToggle, "Crest Foam", Foldouts.Style.ThinToggle)) {
                        MGUI.PropertyGroupParent(()=>{
                            MGUI.PropertyGroup(()=>{
                                MGUI.ToggleGroup(_CrestFoamToggle.floatValue == 0 || _VertOffsetToggle.floatValue == 0);
                                me.ShaderProperty(_CrestFoamStrength, WaterTips.crestFoamStrengthLabel);
                                me.ShaderProperty(_CrestFoamThreshold, WaterTips.crestFoamThresholdLabel);
                                MGUI.ToggleGroupEnd();
                            });
                        });
                    }
                    Foldouts.EndFoldout();

                    if (pro)
                        drawFoam?.Invoke(this);

                    if (Foldouts.DoFoldout(foldouts, mat, me, _PlacedFoamToggle, "Placed Foam", Foldouts.Style.ThinToggle)) {
                        MGUI.PropertyGroupParent(()=>{
                            MGUI.PropertyGroup(()=>{
                                MGUI.ToggleGroup(_PlacedFoamToggle.floatValue == 0);
                                me.ShaderProperty(_FoamMode, WaterTips.placedFoamSourceLabel);
                                if (_FoamMode.floatValue == 1){
                                    me.ShaderProperty(_FoamVertexColorChannel, WaterTips.channelLabel);
                                }
                                else {
                                    me.TexturePropertySingleLine(WaterTips.foamMapLabel, _FoamMap);
                                    MGUI.TextureSO(me, _FoamMap);
                                    me.ShaderProperty(_FoamMapUVSet, WaterTips.uvSetLabel);
                                }
                                me.ShaderProperty(_FoamStrength, WaterTips.strengthLabel);
                                MGUI.ToggleGroupEnd();
                            });
                        });
                    }
                    Foldouts.EndFoldout();

                    MGUI.ToggleGroupEnd();
                    MGUI.Space6();
                }
                Foldouts.EndFoldout();

                if (pro){
                    drawShoreline?.Invoke(this);
                    drawDecals?.Invoke(this);
                }

                // Wetness
                if (!mobile){
                    if (Foldouts.DoFoldout(foldouts, mat, me, _WetnessToggle, "Wetness", Foldouts.Style.StandardToggle)) {
                        MGUI.PropertyGroupParent(()=>{
                            MGUI.ToggleGroup(_WetnessToggle.floatValue == 0);
                            MGUI.PropertyGroup(()=>{
                                DrawMapSize(_WetnessMapSize, WaterTips.wetnessMapSizeLabel);
                                me.ShaderProperty(_WetnessDryingTime, WaterTips.wetnessDryingTimeLabel);
                            });
                            MGUI.ToggleGroupEnd();
                            MGUI.DisplayInfo(WaterTips.wetnessInfo);
                        });
                    }
                    Foldouts.EndFoldout();
                }

                // Flow Mapping
                if (Foldouts.DoFoldout(foldouts, mat, me, _FlowToggle, "Flow Mapping", Foldouts.Style.StandardToggle)) {
                    MGUI.PropertyGroupParent(()=>{
                        MGUI.PropertyGroup(()=>{
                            MGUI.ToggleGroup(_FlowToggle.floatValue == 0);
                            me.TexturePropertySingleLine(WaterTips.flowMapLabel, _FlowMap, _FlowMapUV);
                            MGUI.sRGBWarning(_FlowMap);
                            if (_BlendNoiseSource.floatValue == 1){
                                me.TexturePropertySingleLine(WaterTips.blendNoiseLabel, _BlendNoise);
                                MGUI.sRGBWarning(_BlendNoise);
                            }
                            MGUI.Vector2Field(_FlowMapScale, WaterTips.flowMapScaleLabel);
                            if (_BlendNoiseSource.floatValue == 1)
                                MGUI.Vector2Field(_BlendNoiseScale, WaterTips.blendNoiseScaleLabel);
                            me.ShaderProperty(_FlowSpeed, WaterTips.speedLabel);
                            me.ShaderProperty(_FlowStrength, WaterTips.strengthLabel);
                            me.ShaderProperty(_BlendNoiseSource, WaterTips.blendNoiseSourceLabel);
                            if (!mobile)
                                me.ShaderProperty(_VisualizeFlowmap, WaterTips.visualizeLabel);
                            MGUI.ToggleGroupEnd();
                        });
                        MGUI.PropertyGroup(()=>{
                            MGUI.ToggleGroup(_FlowToggle.floatValue == 0);
                            me.ShaderProperty(_NormalFlowToggle, WaterTips.normalMapsFlowLabel);
                            me.ShaderProperty(_BaseColorFlowToggle, WaterTips.baseColorFlowLabel);
                            me.ShaderProperty(_RoughnessFlowToggle, WaterTips.roughnessFlowLabel);
                            me.ShaderProperty(_MetallicFlowToggle, WaterTips.metallicFlowLabel);
                            me.ShaderProperty(_FoamFlowToggle, WaterTips.foamFlowLabel);
                            me.ShaderProperty(_EmissionFlowToggle, WaterTips.emissionFlowLabel);
                            MGUI.ToggleGroupEnd();
                        });
                    });
                }
                Foldouts.EndFoldout();

                // Rain
                if (Foldouts.DoFoldout(foldouts, mat, me, _RainToggle, "Rain", Foldouts.Style.StandardToggle)) {
                    MGUI.PropertyGroupParent(()=>{
                        MGUI.ToggleGroup(_RainToggle.floatValue == 0);
                        MGUI.PropertyGroup(()=>{
                            me.TexturePropertySingleLine(WaterTips.maskLabel, _RippleMask);
                            MGUI.TextureSO(me, _RippleMask, _RippleMask.textureValue);
                            me.ShaderProperty(_RippleStr, WaterTips.strengthLabel);
                            me.ShaderProperty(_RippleSpeed, WaterTips.speedLabel);
                            me.ShaderProperty(_RippleScale, WaterTips.scaleLabel);
                        });
                        MGUI.PropertyGroup(()=>{
                            me.ShaderProperty(_RippleDensity, WaterTips.rippleDensityLabel);
                            me.ShaderProperty(_RippleSize, WaterTips.rippleSizeLabel);
                        });
                        MGUI.ToggleGroupEnd();
                    });
                }
                Foldouts.EndFoldout();

                // Emission
                if (Foldouts.DoEmissionFoldout(foldouts, mat, me, "Emission")) {
                    MGUI.PropertyGroupParent(()=>{
                        MGUI.ToggleGroup(mat.globalIlluminationFlags == MaterialGlobalIlluminationFlags.EmissiveIsBlack);
                        MGUI.PropertyGroup(()=>{
                            me.LightmapEmissionFlagsProperty(0, true);
                            me.TexturePropertySingleLine(WaterTips.emissTexLabel, _EmissionMap);
                            me.ShaderProperty(_EmissionColor, WaterTips.tintLabel);
                            MGUI.TextureSOScroll(me, _EmissionMap, _EmissionMapScroll);
                            me.ShaderProperty(_EmissionDistortionStrength, WaterTips.distortionStrengthLabel);
                            me.ShaderProperty(_AudioLink, WaterTips.audioLinkLabel);
                            if (_AudioLink.floatValue == 1){
                                MGUI.PropertyGroup(()=>{
                                    me.ShaderProperty(_AudioLinkBand, WaterTips.bandLabel);
                                    me.ShaderProperty(_AudioLinkStrength, WaterTips.strengthLabel);
                                });
                            }
                        });
                        MGUI.ToggleGroupEnd();
                    });
                }
                Foldouts.EndFoldout();

                if (pro)
                    drawOcean?.Invoke(this);

                // AreaLit and LTCGI, when they're in the project
                if (MGUI.AreaLitInstalled && !mobile){
                    if (Foldouts.DoFoldout(foldouts, mat, me, _AreaLitToggle, "AreaLit", Foldouts.Style.StandardToggle)) {
                        MGUI.ToggleGroup(_AreaLitToggle.floatValue == 0);
                        MGUI.PropertyGroupParent(()=>{
                            MGUI.PropertyGroup(()=>{
                                me.TexturePropertySingleLine(WaterTips.maskLabel, _AreaLitMask);
                                MGUI.TextureSO(me, _AreaLitMask, _AreaLitMask.textureValue);
                                me.ShaderProperty(_AreaLitStrength, WaterTips.strengthLabel);
                                me.ShaderProperty(_AreaLitRoughnessMult, WaterTips.roughnessMultiplierLabel);
                                me.ShaderProperty(_AreaLitSpecularOcclusion, WaterTips.applySpecularOcclusionLabel);
                                me.ShaderProperty(_OpaqueLights, WaterTips.opaqueLightsLabel);
                            });
                            MGUI.PropertyGroup(()=>{
                                me.TexturePropertySingleLine(WaterTips.lightMeshLabel, _LightMesh);
                                me.TexturePropertySingleLine(WaterTips.lightTex0Label, _LightTex0);
                                me.TexturePropertySingleLine(WaterTips.lightTex1Label, _LightTex1);
                                me.TexturePropertySingleLine(WaterTips.lightTex2Label, _LightTex2);
                                me.TexturePropertySingleLine(WaterTips.lightTex3Label, _LightTex3);
                            });
                        });
                        MGUI.ToggleGroupEnd();
                    }
                    Foldouts.EndFoldout();
                }
                if (MGUI.LTCGIInstalled && !mobile){
                    if (Foldouts.DoFoldout(foldouts, mat, me, _LTCGI, "LTCGI", Foldouts.Style.StandardToggle)) {
                        MGUI.ToggleGroup(_LTCGI.floatValue == 0);
                        MGUI.PropertyGroupParent(()=>{
                            MGUI.PropertyGroup(()=>{
                                me.ShaderProperty(_LTCGIStrength, WaterTips.strengthLabel);
                                me.ShaderProperty(_LTCGIRoughness, WaterTips.roughnessMultiplierLabel);
                                me.ShaderProperty(_LTCGISpecularOcclusion, WaterTips.applySpecularOcclusionLabel);
                                me.ShaderProperty(_LTCGI_SpecularColor, WaterTips.tintLabel);
                            });
                        });
                        MGUI.ToggleGroupEnd();
                    }
                    Foldouts.EndFoldout();
                }

                // Light Volumes
                if (Foldouts.DoFoldout(foldouts, mat, me, _LightVolumesToggle, "Light Volumes", Foldouts.Style.StandardToggle)) {
                    MGUI.ToggleGroup(_LightVolumesToggle.floatValue == 0);
                    MGUI.PropertyGroupParent(() => {
                        MGUI.PropertyGroup(() => {
                            me.ShaderProperty(_LightVolumeStrength, WaterTips.strengthLabel);
                            MGUI.ToggleFloat(me, WaterTips.additiveLightVolumeLabel, _AdditiveLightVolumesToggle, _AdditiveLightVolumeStrength);
                            MGUI.PopupFloat(me, WaterTips.lightVolumeSpecLabel, _LightVolumeSpecularity, _LightVolumeSpecularityStrength, Tips.lightVolumeSpecModes);
                            me.ShaderProperty(_LightVolumeBias, WaterTips.lightVolumeBiasLabel);
                        });
                    });
                    MGUI.ToggleGroupEnd();
                }
                Foldouts.EndFoldout();

                // Lightmap Settings
                if (Foldouts.DoFoldout(foldouts, mat, "Lightmap Settings", Foldouts.Style.Standard)) {
                    MGUI.PropertyGroupParent(()=>{
                        MGUI.PropertyGroup(()=>{
                            me.ShaderProperty(_BakeryMode, WaterTips.bakeryModeLabel);
                            me.ShaderProperty(_LightmapDistortion, WaterTips.lightmapUVDistortionLabel);
                            MGUI.SliderMinMax(_GodRaysLightmapThresholdMin, _GodRaysLightmapThresholdMax, 0, 2, WaterTips.sunlightThresholdLabel, 0);
                            me.ShaderProperty(_IndirectStrength, WaterTips.lightmapStrengthLabel);
                            me.ShaderProperty(_IndirectSaturation, WaterTips.lightmapSaturationLabel);
                            MGUI.ToggleFloat(me, WaterTips.lightmapSpecularLabel, _BAKERY_LMSPEC, _BakeryLMSpecStrength);
                            if (_BAKERY_LMSPEC.floatValue == 1)
                                me.ShaderProperty(_BakeryLMSpecRoughness, WaterTips.roughnessModifierLabel);
                            me.ShaderProperty(_FogContribution, WaterTips.fogContributionLabel);
                            if (!mobile)
                                me.ShaderProperty(_BicubicSampling, WaterTips.bicubicLightmapLabel);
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
                            EditorGUI.BeginChangeCheck();
                            me.ShaderProperty(_QueueOffset, WaterTips.queueOffsetLabel);
                            if (EditorGUI.EndChangeCheck()){
                                foreach (Material m in me.targets)
                                    SetRenderQueue(m);
                            }
                            MGUI.SpaceN1();
                            MGUI.DummyProperty(WaterTips.renderQueueLabel, mat.renderQueue.ToString());
                            me.ShaderProperty(_CullMode, WaterTips.cullingLabel);
                            me.ShaderProperty(_ZWrite, WaterTips.zWriteLabel);
                            me.EnableInstancingField();
                            if (!mobile)
                                me.ShaderProperty(_StencilRef, WaterTips.stencilReferenceLabel);
                            DrawMapSize(_WaterMapSize, WaterTips.waterMapSizeLabel, waterMapSizeNames, waterMapSizes);
                        });
                    });
                }
                Foldouts.EndFoldout();

            }
            if (EditorGUI.EndChangeCheck()){
                foreach (Material m in me.targets)
                    SetKeywords(m);
            }

            if (mobile){
                MGUI.Space10();
                MGUI.DisplayInfo("Water Mobile leaves out refraction, caustics, underwater, screen space reflections, LTCGI, AreaLit, wave warp and foam noise. Its depth effects take the water's depth from its water map.");
                int textures = GetMobileTextureCount(mat);
                if (textures > 16)
                    MGUI.DisplayWarning($"These settings can read up to {textures} textures, but Android GPUs only have 16, so the water won't draw there. Turn off some features or maps.");
            }
            MGUI.DoFooter(versionLabel, "Water-Shader");
        }

        internal MaterialProperty Prop(string name){
            foreach (MaterialProperty prop in props){
                if (prop.name == name)
                    return prop;
            }
            return null;
        }

        internal bool DoFoldout(MaterialProperty toggle, string header, Foldouts.Style style){
            return Foldouts.DoFoldout(foldouts, mat, me, toggle, header, style);
        }

        void DoUnderwater(){
            MGUI.PropertyGroupParent(()=>{
                MGUI.PropertyGroup(()=>{
                    me.ShaderProperty(_FalloffDepth, WaterTips.waterDepthLabel);
                });
            });
            DoUnderwaterFeature("Volumetric Lighting", _VolumetricLighting, ()=>{
                me.ShaderProperty(_FogShade, WaterTips.shadeLabel);
                me.ShaderProperty(_FogSunGlow, WaterTips.sunGlowLabel);
            });
            DoUnderwaterFeature("Depth of Field", _DoFToggle, ()=>{
                me.ShaderProperty(_BlurStr, WaterTips.strengthLabel);
                me.ShaderProperty(_BlurSamples, WaterTips.samplesLabel);
                me.ShaderProperty(_Radius, WaterTips.radiusLabel);
                me.ShaderProperty(_Fade, WaterTips.fadeLabel);
                me.ShaderProperty(_BlurDepthAware, WaterTips.depthAwareLabel);
            });
            if (pro)
                drawUnderwater?.Invoke(this);
            MGUI.Space2();
        }

        // A ThinShort sub tab with its toggle, over the groups it turns on
        internal void DoUnderwaterFeature(string header, MaterialProperty toggle, params Action[] groups){
            if (Foldouts.DoFoldout(foldouts, mat, me, toggle, header, Foldouts.Style.ThinShortToggle)) {
                MGUI.PropertyGroupParent(()=>{
                    MGUI.ToggleGroup(toggle.floatValue == 0);
                    foreach (Action group in groups){
                        if (group != null)
                            MGUI.PropertyGroup(group);
                    }
                    MGUI.ToggleGroupEnd();
                });
            }
            Foldouts.EndFoldout();
        }

        void DoNormalMapFoldout(string header, MaterialProperty normalMap, MaterialProperty strength, MaterialProperty scale, MaterialProperty scroll, MaterialProperty stochastic){
            if (Foldouts.DoFoldout(foldouts, mat, header, Foldouts.Style.Thin)) {
                MGUI.PropertyGroupParent(()=>{
                    MGUI.PropertyGroup(()=>{
                        me.TexturePropertySingleLine(WaterTips.normalMapLabel, normalMap);
                        me.ShaderProperty(strength, WaterTips.strengthLabel);
                        MGUI.Vector2Field(scale, WaterTips.scaleLabel);
                        MGUI.Vector2Field(scroll, WaterTips.scrollingLabel);
                        me.ShaderProperty(stochastic, WaterTips.stochasticLabel);
                    });
                });
            }
            Foldouts.EndFoldout();
        }

        void DoWaveFoldout(string header, MaterialProperty toggle, MaterialProperty strength, MaterialProperty scale, MaterialProperty speed, MaterialProperty direction){
            if (Foldouts.DoFoldout(foldouts, mat, me, toggle, header, Foldouts.Style.ThinToggle)) {
                MGUI.PropertyGroupParent(()=>{
                    MGUI.ToggleGroup(toggle.floatValue == 0);
                    MGUI.PropertyGroup(() => {
                        me.ShaderProperty(strength, WaterTips.strengthLabel);
                        me.ShaderProperty(scale, WaterTips.scaleLabel);
                        me.ShaderProperty(speed, WaterTips.speedLabel);
                        me.ShaderProperty(direction, WaterTips.directionLabel);
                    });
                    MGUI.ToggleGroupEnd();
                });
            }
            Foldouts.EndFoldout();
        }

        void DoWaveFlipbookFoldout(){
            if (Foldouts.DoFoldout(foldouts, mat, me, _VertOffsetFlipbookToggle, "Flipbook", Foldouts.Style.ThinToggle)) {
                MGUI.PropertyGroupParent(()=>{
                    MGUI.ToggleGroup(_VertOffsetFlipbookToggle.floatValue == 0);
                    MGUI.PropertyGroup(() => {
                        me.TexturePropertySingleLine(WaterTips.waveFlipbookLabel, _VertOffsetFlipbook);
                        MGUI.Vector2Field(_NormalMapFlipbookScale, WaterTips.flipbookScaleLabel);
                        me.ShaderProperty(_VertOffsetFlipbookStrength, WaterTips.strengthLabel);
                        me.ShaderProperty(_VertOffsetFlipbookSpeed, WaterTips.flipbookSpeedLabel);
                    });
                    MGUI.ToggleGroupEnd();
                });
            }
            Foldouts.EndFoldout();
        }

        static readonly GUIContent[] mapSizeNames = { new GUIContent("256"), new GUIContent("512"), new GUIContent("1024") };
        static readonly int[] mapSizes = { 256, 512, 1024 };
        static readonly GUIContent[] waterMapSizeNames = { new GUIContent("512"), new GUIContent("1024"), new GUIContent("2048") };
        static readonly int[] waterMapSizes = { 512, 1024, 2048 };

        internal static void DrawMapSize(MaterialProperty size, GUIContent label) => DrawMapSize(size, label, mapSizeNames, mapSizes);

        static void DrawMapSize(MaterialProperty size, GUIContent label, GUIContent[] names, int[] sizes){
            EditorGUI.showMixedValue = size.hasMixedValue;
            EditorGUI.BeginChangeCheck();
            int picked = EditorGUILayout.IntPopup(label, (int)size.floatValue, names, sizes);
            if (EditorGUI.EndChangeCheck())
                size.floatValue = picked;
            EditorGUI.showMixedValue = false;
        }

        internal static void DrawLayerMask(MaterialProperty layers, GUIContent label){
            EditorGUI.showMixedValue = layers.hasMixedValue;
            EditorGUI.BeginChangeCheck();
            int picked = EditorGUILayout.MaskField(label, UnityEditorInternal.InternalEditorUtility.LayerMaskToConcatenatedLayersMask(layers.intValue), UnityEditorInternal.InternalEditorUtility.layers);
            if (EditorGUI.EndChangeCheck())
                layers.intValue = UnityEditorInternal.InternalEditorUtility.ConcatenatedLayersMaskToLayerMask(picked);
            EditorGUI.showMixedValue = false;
        }

        // A new shader takes everything from the material's settings
        internal static void Setup(Material mat){
            MGUI.ClearKeywords(mat);
            SetBlendMode(mat, true);
            SetKeywords(mat);
        }

        // What the blending mode decides on its own. reset also gives the mode its queue and ZWrite, which can be changed after
        internal static void SetBlendMode(Material mat, bool reset){
            // Premultiplied is gone, so its materials take the grab pass
            if (mat.GetInt("_TransparencyMode") == 1)
                mat.SetInt("_TransparencyMode", 2);
            if (mat.IsKeywordEnabled("_PREMUL_MODE_ON"))
                mat.DisableKeyword("_PREMUL_MODE_ON");
            int transMode = mat.GetInt("_TransparencyMode");
            string renderType = transMode == 0 ? "Opaque" : "Transparent";
            if (mat.GetTag("RenderType", false) != renderType)
                mat.SetOverrideTag("RenderType", renderType);
            SetInt(mat, "_SrcBlend", (int)BlendMode.One);
            SetInt(mat, "_DstBlend", (int)(transMode == 0 ? BlendMode.Zero : BlendMode.OneMinusSrcAlpha));
            SetPass(mat, "GrabPass", transMode == 2);
            SetPass(mat, "ShadowCaster", transMode == 0);
            SetKeyword(mat, "_OPAQUE_MODE_ON", transMode == 0);
            if (reset){
                SetInt(mat, "_ZWrite", transMode == 0 ? 1 : 0);
                SetRenderQueue(mat);
            }
        }

        internal static void SetRenderQueue(Material mat){
            int queue = (int)(mat.GetInt("_TransparencyMode") == 0 ? RenderQueue.Geometry : RenderQueue.Transparent);
            if (mat.HasProperty("_QueueOffset"))
                queue += mat.GetInt("_QueueOffset");
            mat.renderQueue = queue;
        }

        internal static void SetKeywords(Material mat){
            MaterialGlobalIlluminationFlags flags = MaterialEditor.FixupEmissiveFlag(mat.GetColor("_EmissionColor"), mat.globalIlluminationFlags);
            if (mat.globalIlluminationFlags != flags)
                mat.globalIlluminationFlags = flags;
            if (mat.HasProperty("_EmissionToggle"))
                SetInt(mat, "_EmissionToggle", (flags & MaterialGlobalIlluminationFlags.EmissiveIsBlack) == 0 ? 1 : 0);
            bool reflOn = mat.GetInt("_ReflectionsToggle") == 1;
            int reflMode = mat.GetInt("_Reflections");
            int timeSource = mat.GetInt("_TimeSource");
            SetKeyword(mat, "_REFLECTIONS_MANUAL_ON", reflOn && reflMode == 1);
            SetKeyword(mat, "_REFLECTIONS_MIRROR_ON", reflOn && reflMode == 2);
            int bakeryMode = mat.GetInt("_BakeryMode");
            SetKeyword(mat, "BAKERY_SH", bakeryMode == 1);
            SetKeyword(mat, "BAKERY_RNM", bakeryMode == 2);
            SetKeyword(mat, "BAKERY_MONOSH", bakeryMode == 3);
            SetKeyword(mat, "_TIME_VRCHAT_ON", timeSource == 1);
            SetKeyword(mat, "_TIME_AUDIOLINK_ON", timeSource == 2);
            SetKeyword(mat, "BAKERY_LMSPEC", mat.GetInt("_BAKERY_LMSPEC") == 1);
            SetKeyword(mat, "_LIGHTVOLUMES_PERLIGHT_ON", mat.GetInt("_LightVolumesToggle") == 1 && mat.GetInt("_LightVolumeSpecularity") == 2);
            SetKeyword(mat, "LTCGI", mat.GetInt("_LTCGI") == 1 && MGUI.LTCGIInstalled);
            SetKeyword(mat, "_AREALIT_ON", mat.GetInt("_AreaLitToggle") == 1 && MGUI.AreaLitInstalled);
            SetKeyword(mat, "_NORMALMAP_FLIPBOOK_ON", mat.GetInt("_NormalMapMode") == 1 && mat.GetTexture("_NormalMapFlipbook") is Texture2DArray);
            SetKeyword(mat, "_VERT_FLIPBOOK_ON", mat.GetInt("_VertOffsetFlipbookToggle") == 1 && mat.GetTexture("_VertOffsetFlipbook") is Texture2DArray);
            SetToggleKeywords(mat);
            SetMobileKeywords(mat);
            setProKeywords?.Invoke(mat);
        }

        // Water Mobile's features that read textures are keywords on mobile targets, where GLES only has 16 texture units
        static (string keyword, int textures, bool on)[] GetMobileFeatures(Material mat){
            bool emission = mat.GetInt("_EmissionToggle") == 1;
            return new[] {
                ("_FOAM_ON", 3, mat.GetInt("_FoamToggle") == 1),
                ("_FLOW_ON", 2, mat.GetInt("_FlowToggle") == 1),
                ("_RAIN_ON", 1, mat.GetInt("_RainToggle") == 1),
                ("_EMISSION_ON", 1, emission),
                ("_AUDIOLINK_ON", 1, emission && mat.GetInt("_AudioLink") == 1),
                ("_ROUGHNESS_MAP_ON", 1, mat.GetTexture("_RoughnessMap") != null),
                ("_METALLIC_MAP_ON", 1, mat.GetTexture("_MetallicMap") != null),
                ("_WAVE_MASK_ON", 1, mat.GetTexture("_VertexOffsetMask") != null && mat.GetFloat("_VertexOffsetMaskStrength") > 0),
                ("_SHORE_FIX_ON", 1, mat.GetTexture("_WaterMapShoreFix") != null && mat.GetVector("_WaterMapShoreFixUV").x > 0)
            };
        }

        internal static void SetMobileKeywords(Material mat){
            bool mobile = WaterMobile.IsMobile(mat);
            // Off mobile targets no shader declares them, and IsKeywordEnabled doesn't see undeclared keywords
            var enabled = new HashSet<string>(mat.shaderKeywords);
            foreach (var feature in GetMobileFeatures(mat)){
                bool on = mobile && feature.on;
                if (enabled.Contains(feature.keyword) != on)
                    MGUI.SetKeyword(mat, feature.keyword, on);
            }
        }

        // The most textures Water Mobile's surface pass reads on mobile, lightmapped
        internal static int GetMobileTextureCount(Material mat){
            // Reflection probe or cubemap, normal maps, base color and water map
            int count = mat.IsKeywordEnabled("_NORMALMAP_FLIPBOOK_ON") ? 4 : 5;
            count += mat.IsKeywordEnabled("BAKERY_SH") ? 4 : mat.IsKeywordEnabled("BAKERY_RNM") ? 3 : 2;
            if (mat.IsKeywordEnabled("_REFLECTIONS_MIRROR_ON"))
                count += 2;
            if (mat.IsKeywordEnabled("_VERT_FLIPBOOK_ON"))
                count++;
            if (mat.IsKeywordEnabled("_LIGHTVOLUMES_ON"))
                count += 4;
            if (!mat.IsKeywordEnabled("_OPAQUE_MODE_ON"))
                count++;
            foreach (var feature in GetMobileFeatures(mat)){
                if (feature.on)
                    count += feature.textures;
            }
            return count;
        }

        // Every [Toggle(KEYWORD)] keyword follows its tickbox
        static void SetToggleKeywords(Material mat){
            Shader shader = mat.shader;
            for (int p = 0; p < shader.GetPropertyCount(); p++){
                foreach (string attribute in shader.GetPropertyAttributes(p)){
                    if (attribute.Length > 8 && attribute.StartsWith("Toggle(", StringComparison.Ordinal) && attribute.EndsWith(")", StringComparison.Ordinal))
                        SetKeyword(mat, attribute.Substring(7, attribute.Length - 8), mat.GetFloat(shader.GetPropertyName(p)) != 0);
                }
            }
        }

        // The wave warp's noise, and the baked caustics of the normal maps or the normal map flipbook. A normal map's caustics map
        // that isn't a baked array came from elsewhere, so it stays. bakeNow bakes what's missing right away instead of a moment later
        internal static void SetTextures(Material mat, bool bakeNow = false){
            // Water Mobile has neither, and keeps the ones it was swapped with
            if (WaterMobile.IsMobile(mat))
                return;
            if (mat.HasProperty("_TANoiseTex") && mat.GetTexture("_TANoiseTex") == null)
                mat.SetTexture("_TANoiseTex", AssetDatabase.LoadAssetAtPath<Texture2D>(AssetDatabase.GUIDToAssetPath(TANoiseGUID)));
            if (mat.GetInt("_CausticsToggle") != 1)
                return;
            if (mat.HasProperty("_NormalMapMode") && mat.GetInt("_NormalMapMode") == 1){
                SetFlipbookCaustics(mat, bakeNow);
                return;
            }
            for (int i = 0; i < causticsSlots.GetLength(0); i++){
                if (!mat.HasProperty(causticsSlots[i, 1]) || !mat.HasProperty(causticsSlots[i, 2]))
                    continue;
                Texture normalMap = mat.GetTexture(causticsSlots[i, 0]);
                Texture current = mat.GetTexture(causticsSlots[i, 1]);
                if (current != null && !(current is Texture2DArray))
                    continue;
                if (normalMap == null){
                    if (current != null)
                        mat.SetTexture(causticsSlots[i, 1], null);
                }
                else if (WaterCausticsMaps.TryGet(normalMap, bakeNow, out Texture caustics, out Vector4 data, out _)){
                    if (current != caustics)
                        mat.SetTexture(causticsSlots[i, 1], caustics);
                    if (mat.GetVector(causticsSlots[i, 2]) != data)
                        mat.SetVector(causticsSlots[i, 2], data);
                }
            }
        }

        static void SetFlipbookCaustics(Material mat, bool bakeNow){
            if (!mat.HasProperty("_NormalMapFlipbookCaustics") || !mat.HasProperty("_NormalMapFlipbookCausticsData"))
                return;
            var flipbook = mat.GetTexture("_NormalMapFlipbook") as Texture2DArray;
            Texture current = mat.GetTexture("_NormalMapFlipbookCaustics");
            if (flipbook == null){
                if (current != null)
                    mat.SetTexture("_NormalMapFlipbookCaustics", null);
            }
            else if (WaterFlipbookCaustics.TryGet(flipbook, bakeNow, out Texture2DArray caustics, out Vector4 data)){
                if (current != caustics)
                    mat.SetTexture("_NormalMapFlipbookCaustics", caustics);
                if (mat.GetVector("_NormalMapFlipbookCausticsData") != data)
                    mat.SetVector("_NormalMapFlipbookCausticsData", data);
            }
        }

        internal static void SetKeyword(Material mat, string keyword, bool on){
            if (mat.IsKeywordEnabled(keyword) == on)
                return;
            if (on)
                mat.EnableKeyword(keyword);
            else
                mat.DisableKeyword(keyword);
        }

        static void SetInt(Material mat, string name, int value){
            if (mat.GetInt(name) != value)
                mat.SetInt(name, value);
        }

        static void SetPass(Material mat, string pass, bool on){
            if (mat.GetShaderPassEnabled(pass) != on)
                mat.SetShaderPassEnabled(pass, on);
        }
    }
}
