using System.IO;
using UnityEditor;
using UnityEngine;
using System.Reflection;
using System.Collections.Generic;

namespace Mochie {
    
    public class StandardEditor : ShaderGUI, IPostMaterialUpgradeCallback, IBuildTargetSyncCallback {

        public static FoldoutStates foldouts = new FoldoutStates();
        Toggles toggles = new Toggles(new string[] {
            "Shader Variant",
            "Primary Textures",
            "Detail Textures",
            "Specularity",
            "Emission",
            "Vertex Manipulation",
            "Subsurface Scattering",
            "Rain",
            "Puddles",
            "Wetness",
            "Filtering",
            "Extra UVs",
            "Light Volumes",
            "AreaLit",
            "LTCGI",
            "Lightmap Settings",
            "Render Settings",
            "Debug",
            "Wind",
            "Droplets",
            "Ripples",
            "Both",
            "Post Processing",
            "Base Color",
            "Detail Base Color",
            "Filtering/Emission",
            "Detail Mask",
            "Height Mask",
            "Emission Mask",
            "Rain Mask",
            "Alpha Mask",
            "Vertex Manipulation Mask",
            "Default Textures",
            "Debug/Render Settings"
        }, 3, "Standard-Shader", new Dictionary<string, string> {
            { "Filtering/Emission", "emission-1" },
            { "Detail Mask", "extra-uvs" },
            { "Height Mask", "extra-uvs" },
            { "Emission Mask", "extra-uvs" },
            { "Rain Mask", "extra-uvs" },
            { "Alpha Mask", "extra-uvs" },
            { "Vertex Manipulation Mask", "extra-uvs" },
            { "Debug/Render Settings", "render-settings-1" },
        });
        
        string versionLabel = "v2.17";

        // Variant Settings
        MaterialProperty _BlendMode = null;
        MaterialProperty _SmoothnessToggle = null;
        MaterialProperty _TriplanarCoordSpace = null;
        MaterialProperty _TimeSource = null;
        MaterialProperty _Cutoff = null;
        MaterialProperty _SoftenEdgeToggle = null;
        MaterialProperty _SoftenEdge = null;
        MaterialProperty _SoftenEdgeBias = null;
        MaterialProperty _AlphaSource = null;
        MaterialProperty _MipMapRescaling = null;
        MaterialProperty _MipMapScale = null;

        // Primary Textures
        MaterialProperty _PrimaryWorkflow = null;
        MaterialProperty _PrimarySampleMode = null;
        MaterialProperty _StochasticSharpness = null;
        MaterialProperty _PackedHeight = null;
        MaterialProperty _MainTex = null;
        MaterialProperty _Color = null;
        MaterialProperty _NormalMap = null;
        MaterialProperty _NormalStrength = null;
        MaterialProperty _PackedMap = null;
        MaterialProperty _SpecGlossMap = null;
        MaterialProperty _SpecCol = null;
        MaterialProperty _SpecTint = null;
        MaterialProperty _SmoothnessSource = null;
        MaterialProperty _MetallicMap = null;
        MaterialProperty _MetallicStrength = null;
        MaterialProperty _PackedMetallicStrength = null;
        MaterialProperty _MetallicChannel = null;
        MaterialProperty _RoughnessMap = null;
        MaterialProperty _RoughnessStrength = null;
        MaterialProperty _PackedRoughnessStrength = null;
        MaterialProperty _RoughnessChannel = null;
        MaterialProperty _OcclusionMap = null;
        MaterialProperty _OcclusionStrength = null;
        MaterialProperty _PackedOcclusionStrength = null;
        MaterialProperty _OcclusionChannel = null;
        MaterialProperty _HeightMap = null;
        MaterialProperty _HeightStrength = null;
        MaterialProperty _HeightOffset = null;
        MaterialProperty _HeightSteps = null;
        MaterialProperty _HeightRefineSteps = null;
        // MaterialProperty _MaxHeightSteps = null;
        // MaterialProperty _MinHeightSteps = null;
        MaterialProperty _HeightChannel = null;
        MaterialProperty _HeightFalloff = null;
        MaterialProperty _HeightMinRange = null;
        MaterialProperty _HeightMaxRange = null;
        MaterialProperty _WriteDepth = null;
        MaterialProperty _UVMainSet = null;
        MaterialProperty _UVMainSwizzle = null;
        MaterialProperty _UVMainScroll = null;
        MaterialProperty _UVMainRotation = null;

        // Emission/Audiolink
        MaterialProperty _EmissionMap = null;
        MaterialProperty _EmissionStrength = null;
        MaterialProperty _EmissionColor = null;
        MaterialProperty _EmissionPulseWave = null;
        MaterialProperty _EmissionPulseSpeed = null;
        MaterialProperty _EmissionPulseStrength = null;
        MaterialProperty _AudioLinkEmission = null;
        MaterialProperty _AudioLinkEmissionStrength = null;
        MaterialProperty _AudioLinkEmissionMeta = null;
        MaterialProperty _AudioLinkMin = null;
        MaterialProperty _AudioLinkMax = null;
        MaterialProperty _UVEmissionSet = null;
        MaterialProperty _UVEmissionSwizzle = null;
        MaterialProperty _UVEmissionScroll = null;
        MaterialProperty _UVEmissionRotation = null;

        // Detail Textures
        MaterialProperty _DetailWorkflow = null;
        MaterialProperty _DetailSampleMode = null;
        MaterialProperty _DetailStochasticSharpness = null;
        MaterialProperty _DetailMaskMode = null;
        MaterialProperty _DetailMainTex = null;
        MaterialProperty _DetailMainTexStrength = null;
        MaterialProperty _DetailColor = null;
        MaterialProperty _DetailMainTexBlend = null;
        MaterialProperty _DetailNormalMap = null;
        MaterialProperty _DetailNormalStrength = null;
        MaterialProperty _DetailPackedMap = null;
        MaterialProperty _DetailMetallicMap = null;
        MaterialProperty _DetailMetallicStrength = null;
        MaterialProperty _DetailMetallicBlend = null;
        MaterialProperty _DetailMetallicChannel = null;
        MaterialProperty _DetailRoughnessMap = null;
        MaterialProperty _DetailRoughnessStrength = null;
        MaterialProperty _DetailRoughnessBlend = null;
        MaterialProperty _DetailRoughnessChannel = null;
        MaterialProperty _DetailOcclusionMap = null;
        MaterialProperty _DetailOcclusionStrength = null;
        MaterialProperty _DetailOcclusionBlend = null;
        MaterialProperty _DetailOcclusionChannel = null;
        MaterialProperty _UVDetailSet = null;
        MaterialProperty _UVDetailSwizzle = null;
        MaterialProperty _UVDetailScroll = null;
        MaterialProperty _UVDetailRotation = null;

        // Independant Textures
        MaterialProperty _DetailMask = null;
        MaterialProperty _DetailMaskChannel = null;
        MaterialProperty _UVDetailMaskSet = null;
        MaterialProperty _UVDetailMaskSwizzle = null;
        MaterialProperty _UVDetailMaskScroll = null;
        MaterialProperty _UVDetailMaskRotation = null;

        MaterialProperty _HeightMask = null;
        MaterialProperty _HeightMaskChannel = null;
        MaterialProperty _UVHeightMaskSet = null;
        MaterialProperty _UVHeightMaskSwizzle = null;
        MaterialProperty _UVHeightMaskScroll = null;
        MaterialProperty _UVHeightMaskRotation = null;

        MaterialProperty _RainMask = null;
        MaterialProperty _RainMaskChannel = null;
        MaterialProperty _UVRainMaskSet = null;
        MaterialProperty _UVRainMaskSwizzle = null;
        MaterialProperty _UVRainMaskScroll = null;
        MaterialProperty _UVRainMaskRotation = null;

        MaterialProperty _EmissionMask = null;
        MaterialProperty _EmissionMaskChannel = null;
        MaterialProperty _UVEmissionMaskSet = null;
        MaterialProperty _UVEmissionMaskSwizzle = null;
        MaterialProperty _UVEmissionMaskScroll = null;
        MaterialProperty _UVEmissionMaskRotation = null;

        MaterialProperty _AlphaMask = null;
        MaterialProperty _AlphaMaskChannel = null;
        MaterialProperty _UVAlphaMaskSet = null;
        MaterialProperty _UVAlphaMaskSwizzle = null;
        MaterialProperty _UVAlphaMaskScroll = null;
        MaterialProperty _UVAlphaMaskRotation = null;
        MaterialProperty _AlphaMaskOpacity = null;

        MaterialProperty _VertexMask = null;
        MaterialProperty _VertexMaskChannel = null;
        MaterialProperty _UVVertexMaskSet = null;
        MaterialProperty _UVVertexMaskScroll = null;
        MaterialProperty _UVVertexMaskRotation = null;

        // Specularity
        MaterialProperty _ShadingModel = null;
        MaterialProperty _ReflectionsToggle = null;
        MaterialProperty _SpecularHighlightsToggle = null;
        MaterialProperty _SpecularOcclusionToggle = null;
        MaterialProperty _SpecularOcclusionStrength = null;
        MaterialProperty _SpecularHighlightStrength = null;
        MaterialProperty _ReflectionStrength = null;
        MaterialProperty _FresnelToggle = null;
        MaterialProperty _FresnelStrength = null;
        MaterialProperty _SSRToggle = null;
        MaterialProperty _VRSSR = null;
        MaterialProperty _SSRStrength = null;
        MaterialProperty _SSREdgeFade = null;
        MaterialProperty _SSRSteps = null;
        MaterialProperty _ContactHardening = null;
        MaterialProperty _GSAAToggle = null;
        MaterialProperty _GSAAStrength = null;
        MaterialProperty _MirrorReflectionsToggle = null;
        MaterialProperty _MirrorReflectionStrength = null;

        // Vertex Manipulation
        MaterialProperty _VertexManipulationToggle = null;
        MaterialProperty _VertexRotationStatic = null;
        MaterialProperty _VertexRotationAnimated = null;
        MaterialProperty _VertexOffset = null;
        MaterialProperty _WindToggle = null;
        MaterialProperty _WindMaskingMode = null;
        MaterialProperty _WindSymmetry = null;
        MaterialProperty _WindLayers = null;
        MaterialProperty _WindStrength = null;
        MaterialProperty _WindNoiseTex = null;
        MaterialProperty _WindDirection = null;
        MaterialProperty _WindScale0 = null;
        MaterialProperty _WindScale1 = null;
        MaterialProperty _WindScale2 = null;
        MaterialProperty _WindSpeed0 = null;
        MaterialProperty _WindSpeed1 = null;
        MaterialProperty _WindSpeed2 = null;
        MaterialProperty _WindContribution0 = null;
        MaterialProperty _WindContribution1 = null;
        MaterialProperty _WindContribution2 = null;
        MaterialProperty _WindSmoothness0 = null;
        MaterialProperty _WindSmoothness1 = null;
        MaterialProperty _WindSmoothness2 = null;
        
        // Subsurface Scattering
        MaterialProperty _Subsurface = null;
        MaterialProperty _ThicknessMap = null;
        MaterialProperty _ScatterCol = null;
        MaterialProperty _ThicknessMapPower = null;
        MaterialProperty _ScatterAmbient = null;
        MaterialProperty _ScatterIntensity = null;
        MaterialProperty _ScatterPow = null;
        MaterialProperty _ScatterDist = null;
        MaterialProperty _ScatterShadow = null;
        MaterialProperty _ScatterDirectionality = null;
        MaterialProperty _WrappingFactor = null;
        MaterialProperty _ScatterBaseColorTint = null;

        // Filtering
        MaterialProperty _Filtering = null;
        MaterialProperty _HueMode = null;
        MaterialProperty _MonoTint = null;
        MaterialProperty _HuePost = null;
        MaterialProperty _SaturationPost = null;
        MaterialProperty _BrightnessPost = null;
        MaterialProperty _ContrastPost = null;
        MaterialProperty _Tonemapping = null;
        // MaterialProperty _ColorGradingLUT = null;
        // MaterialProperty _ColorGradingLUTStrength = null;
        MaterialProperty _Hue = null;
        MaterialProperty _Saturation = null;
        MaterialProperty _Brightness = null;
        MaterialProperty _Contrast = null;
        MaterialProperty _HueDet = null;
        MaterialProperty _SaturationDet = null;
        MaterialProperty _BrightnessDet = null;
        MaterialProperty _ContrastDet = null;
        MaterialProperty _HueEmiss = null;
        MaterialProperty _SaturationEmiss = null;
        MaterialProperty _BrightnessEmiss = null;
        MaterialProperty _ContrastEmiss = null;
        
        // Rain
        MaterialProperty _RainToggle = null;
        MaterialProperty _RainMode = null;
        MaterialProperty _UVRainSet = null;
        MaterialProperty _UVRainSwizzle = null;
        MaterialProperty _UVRainRotation = null;
        MaterialProperty _UVRippleSet = null;
        MaterialProperty _UVRippleSwizzle = null;
        MaterialProperty _UVRippleRotation = null;
        MaterialProperty _RainSheet = null;
        MaterialProperty _RainRows = null;
        MaterialProperty _RainColumns = null;
        MaterialProperty _RainSpeed = null;
        MaterialProperty _RainScale = null;
        MaterialProperty _RainStrength = null;
        MaterialProperty _DropletMask = null;
        MaterialProperty _DynamicDroplets = null;
        MaterialProperty _RainThreshold = null;
        MaterialProperty _RainThresholdSize = null;
        MaterialProperty _RippleScale = null;
        MaterialProperty _RippleSpeed = null;
        MaterialProperty _RippleStrength = null;
        MaterialProperty _RippleDensity = null;
        MaterialProperty _RippleSize = null;
        MaterialProperty _RippleHorizonAdjustment = null;
        MaterialProperty _RippleHorizonAdjustmentDistance = null;
        MaterialProperty _PuddleRippleStrength;
        MaterialProperty _PuddleRippleSpeed;
        MaterialProperty _PuddleRippleSize;
        MaterialProperty _PuddleRippleDensity;

        // Puddles
        MaterialProperty _PuddleToggle = null;
        MaterialProperty _PuddleUseHeightMap = null;
        MaterialProperty _PuddleHeightBasedTint = null;
        MaterialProperty _PuddleTexture = null;
        MaterialProperty _UVPuddleScroll = null;
        MaterialProperty _UVPuddleRotation = null;
        MaterialProperty _UVPuddleSet = null;
        MaterialProperty _UVPuddleSwizzle = null;
        MaterialProperty _PuddleStrength = null;
        MaterialProperty _PuddleMetallic = null;
        MaterialProperty _PuddleOcclusionStrength = null;
        MaterialProperty _PuddleTint = null;
        MaterialProperty _PuddleHeightStrength = null;
        MaterialProperty _PuddleThresholdMin = null;
        MaterialProperty _PuddleThresholdMax = null;

        // Lightmapping Settings
        MaterialProperty _BAKERY_LMSPEC = null;
        MaterialProperty _BakeryLMSpecStrength = null;
        MaterialProperty _BakeryLMSpecRoughness = null;
        MaterialProperty _BAKERY_SHNONLINEAR = null;
        MaterialProperty _BakeryMode = null;
        MaterialProperty _BicubicSampling = null;
        MaterialProperty _IgnoreRealtimeGI = null;
        MaterialProperty _ApplyHeightOffset = null;

        // Light Volumes
        MaterialProperty _LightVolumesToggle = null;
        MaterialProperty _LightVolumeStrength = null;
        MaterialProperty _AdditiveLightVolumesToggle = null;
        MaterialProperty _AdditiveLightVolumeStrength = null;
        MaterialProperty _LightVolumeSpecularity = null;
        MaterialProperty _LightVolumeSpecularityStrength = null;
        MaterialProperty _LightVolumeBias = null;

        // AreaLit
        MaterialProperty _AreaLitToggle = null;
        MaterialProperty _AreaLitStrength = null;
        MaterialProperty _AreaLitRoughnessMultiplier = null;
        MaterialProperty _AreaLitSpecularOcclusion = null;
        MaterialProperty _LightMesh = null;
        MaterialProperty _LightTex0 = null;
        MaterialProperty _LightTex1 = null;
        MaterialProperty _LightTex2 = null;
        MaterialProperty _LightTex3 = null;
        MaterialProperty _OpaqueLights = null;
        MaterialProperty _AreaLitOcclusion = null;
        MaterialProperty _AreaLitOcclusionUVSet = null;

        // LTCGI
        MaterialProperty _LTCGI = null;
        MaterialProperty _LTCGIStrength = null;
        MaterialProperty _LTCGIRoughness = null;
        MaterialProperty _LTCGISpecularOcclusion = null;
        MaterialProperty _LTCGI_DiffuseColor = null;
        MaterialProperty _LTCGI_SpecularColor = null;

        // Render Settings
        MaterialProperty _Culling = null;
        MaterialProperty _OffsetFactor = null;
        MaterialProperty _OffsetUnits = null;
        MaterialProperty _QueueOffset = null;
        MaterialProperty _UnityFogToggle = null;
        MaterialProperty _VertexBaseColor = null;
        MaterialProperty _MaterialDebugMode = null;
        MaterialProperty _FlipBackfaceNormals = null;

        // Debug
        MaterialProperty _DebugFlags = null;
        MaterialProperty _NoiseTexSSR = null;
        MaterialProperty _DefaultSampler = null;
        MaterialProperty _DefaultDetailSampler = null;
        MaterialProperty _SrcBlend = null;
        MaterialProperty _DstBlend = null;
        MaterialProperty _ZWrite = null;
        MaterialProperty _ZTest = null;
        MaterialProperty _DFG = null;

        TabMaterialEditor me;
        BindingFlags bindingFlags = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.Static;

        bool emissionEnabled = false;
        bool firstTimeApply = true;
        bool isHeightmapped = false;
        bool isTriplanar = false;

        #region OnGUI
        public override void OnMaterialPreviewGUI(MaterialEditor materialEditor, Rect r, GUIStyle background){
            MGUI.DoAsyncPreview(materialEditor, r, background);
        }

        public override void OnMaterialInteractivePreviewGUI(MaterialEditor materialEditor, Rect r, GUIStyle background){
            MGUI.DoAsyncPreview(materialEditor, r, background);
        }

        public override void OnGUI(MaterialEditor materialEditor, MaterialProperty[] props) {
            me = new TabMaterialEditor(materialEditor);
            
            if (!me.isVisible)
                return;

            foreach (var property in GetType().GetFields(bindingFlags)){
                if (property.FieldType == typeof(MaterialProperty))
                    property.SetValue(this, FindProperty(property.Name, props));
            }
            Material mat = (Material)me.target;

            bool isMobile = MGUI.IsMobileVersion(mat);

            foreach (Material target in me.targets)
                SetGrabPass(target, MGUI.IsMobileBuildTarget());

            if (firstTimeApply){
                SetKeywords(mat);
                SetBlendMode(mat);
                firstTimeApply = false;
            }

            foreach (Material target in me.targets){
                if (target.GetInt("_MaterialResetCheck") == 0){
                    target.SetInt("_MaterialResetCheck", 1);
                    SetKeywords(target);
                    SetBlendMode(target);
                }
            }

            // Add mat to foldout dictionary if it isn't in there yet
            if (!foldouts.ContainsKey(mat))
                foldouts.Add(mat, toggles);

            isTriplanar = !isMobile && _PrimarySampleMode.floatValue == 3;
            isHeightmapped = !isTriplanar && !isMobile && ((_PrimaryWorkflow.floatValue == 1 && _PackedHeight.floatValue == 1) || (_PrimaryWorkflow.floatValue != 1 && _HeightMap.textureValue));

            string headerText = "STANDARD";
            if (isMobile) headerText += " MOBILE";
            Rect header = MGUI.DoHeader(headerText);

            List<string> depthFeatures = new List<string>();
            if (!isMobile && _SSRToggle.floatValue == 1)
                depthFeatures.Add("Screen Space Reflections");
            MGUI.DepthLightButton(header, depthFeatures);

            EditorGUI.BeginChangeCheck(); {
                DoVariant(mat, isMobile);
                DoPrimaryTextures(mat, isMobile);
                if (!isMobile)
                    DoDetailTextures(mat);
                else
                    DoDetailTexturesMobile(mat);
                DoSpecularity(mat, isMobile);
                DoEmission(mat, isMobile);
                if (!isMobile){
                    DoVertexManipulation(mat);
                    DoSubsurface(mat);
                    DoRain(mat);
                    DoPuddles(mat);
                    DoWetness(mat, props);
                }
                DoFiltering(mat);
                DoUVs(mat, isMobile);
                DoAreaLit(mat);
                DoLTCGI(mat);
                DoLightVolumes(mat);
                DoLightmapSettings(mat);
                DoRenderSettings(mat);
                DoDebug(mat);
            }
            if (EditorGUI.EndChangeCheck()){
                foreach (Material target in me.targets){
                    WetnessMap.PickWater(target);
                    WetnessMap.ApplyToSurface(target);
                    SetKeywords(target);
                    SetBlendMode(target);
                }
            }

            MGUI.Space10();
            MGUI.DoFooter(versionLabel, "Standard-Shader");
        }
        #endregion

        #region Variant Settings
        void DoVariant(Material mat, bool isMobile){
            Foldouts.DoFoldout(foldouts, mat, "Shader Variant", 1, Foldouts.Style.StandardButton);
            if (Foldouts.DoFoldoutButton(MGUI.collapseLabel, 11)) Toggles.CollapseFoldouts(mat, foldouts, 4);
            if (Foldouts.BeginFoldout(foldouts, mat, "Shader Variant")) {
                MGUI.PropertyGroupParent(()=>{
                    MGUI.PropertyGroup(()=>{
                        me.ShaderProperty(_ShadingModel, Tips.shadingModelLabel);
                        if (isMobile){
                            me.ShaderProperty(_PrimaryWorkflow, Tips.workflowLabel);
                            if (_PrimaryWorkflow.floatValue == 2){
                                me.ShaderProperty(_SmoothnessSource, _SmoothnessToggle.floatValue == 0 ? Tips.roughnessSourceLabel : Tips.smoothnessSourceLabel);
                            }
                        }
                        me.ShaderProperty(_SmoothnessToggle, Tips.smoothnessModeLabel);
                        if (isTriplanar || (_DetailSampleMode.floatValue == 3 && !isMobile))
                            me.ShaderProperty(_TriplanarCoordSpace, Tips.triplanarCoordinatesLabel);
                        me.ShaderProperty(_TimeSource, Tips.timeSourceLabel);
                        me.ShaderProperty(_BlendMode, Tips.standBlendModeLabel);
                        if (_BlendMode.floatValue > 0 && !isMobile){
                            me.ShaderProperty(_AlphaSource, Tips.useAlphaMaskLabel);
                        }
                    });
                    if (_BlendMode.floatValue == 1){
                        MGUI.PropertyGroup(()=>{
                            me.ShaderProperty(_MipMapRescaling, Tips.mipRescalingLabel);
                            if (_MipMapRescaling.floatValue == 1){
                                me.ShaderProperty(_MipMapScale, Tips.mipMapScaleLabel);
                            }
                            me.ShaderProperty(_Cutoff, Tips.alphaCutoffLabel);
                            MGUI.ToggleSlider(me, Tips.softenEdgeLabel, _SoftenEdgeToggle, _SoftenEdge);
                            if (_SoftenEdgeToggle.floatValue == 1)
                                me.ShaderProperty(_SoftenEdgeBias, Tips.softenEdgeBiasLabel);
                        });
                    }
                    if ((_BlendMode.floatValue == 1 || _BlendMode.floatValue == 4) && MGUI.IsMobileBuildTarget()){
                        MGUI.DisplayWarning("Please note that cutout and dithered can be EXTREMELY expensive on mobile platforms, and it is HIGHLY recommended to avoid using them there.");
                        MGUI.Space2();
                    }
                    if (isMobile && EditorUserBuildSettings.activeBuildTarget == BuildTarget.Android){
                        List<string> drops = GetMobileSamplerDrops(mat);
                        if (drops.Count > 0){
                            MGUI.DisplayInfo("Android shaders can use at most 16 textures. In a lightmapped scene with shadowmask and realtime shadows, this material would use more, so Android drops: " + string.Join(", ", drops) + ".");
                            MGUI.Space2();
                        }
                    }
                });
            }
            Foldouts.EndFoldout();
        }

        // Mirrors the sampler budget at the top of StandardDefines.cginc
        static List<string> GetMobileSamplerDrops(Material mat){
            bool lightVolumes = mat.IsKeywordEnabled("_LIGHTVOLUMES_ON");
            bool detailBase = mat.IsKeywordEnabled("_DETAIL_MAINTEX_ON");
            bool detailNormal = mat.IsKeywordEnabled("_DETAIL_NORMAL_ON");
            bool detail = detailBase || detailNormal;
            bool reflections = mat.IsKeywordEnabled("_REFLECTIONS_ON");
            bool blending = reflections && ProbeBlendingOnMobile();
            bool areaLit = mat.IsKeywordEnabled("_AREALIT_ON");
            bool ltcgi = mat.IsKeywordEnabled("LTCGI");
            int lightmaps = mat.IsKeywordEnabled("BAKERY_SH") || mat.IsKeywordEnabled("BAKERY_RNM") ? 4 : 2;
            int count = 2 + (mat.IsKeywordEnabled("_WORKFLOW_PACKED_ON") ? 1 : 3) + (mat.IsKeywordEnabled("_NORMALMAP_ON") ? 1 : 0) + (mat.IsKeywordEnabled("_EMISSION_ON") ? 1 : 0)
                + (detailBase ? 1 : 0) + (detailNormal ? 1 : 0) + (detail ? 2 : 0) + (reflections ? 1 : 0) + (blending ? 1 : 0) + (lightVolumes ? 4 : 0)
                + lightmaps + 2 + (areaLit ? 6 : 0) + (ltcgi ? 8 : 0);
            var drops = new List<string>();
            void Drop(bool present, int samplers, string label){
                if (present && count > 16){
                    drops.Add(label);
                    count -= samplers;
                }
            }
            Drop(lightVolumes, 1, "Light Volumes clustering");
            Drop(lightVolumes, 1, "Light Volumes light shadows");
            Drop(detail, 1, "the detail mask");
            Drop(blending, 1, "reflection probe blending");
            Drop(lightVolumes, 1, "Light Volumes light cookies");
            Drop(detail, (detailBase ? 1 : 0) + (detailNormal ? 1 : 0) + 1, "the detail maps");
            Drop(areaLit, 6, "AreaLit");
            Drop(ltcgi, 8, "LTCGI");
            return drops;
        }

        static bool ProbeBlendingOnMobile(){
            foreach (var tier in new[]{UnityEngine.Rendering.GraphicsTier.Tier1, UnityEngine.Rendering.GraphicsTier.Tier2, UnityEngine.Rendering.GraphicsTier.Tier3}){
                if (UnityEditor.Rendering.EditorGraphicsSettings.GetTierSettings(BuildTargetGroup.Android, tier).reflectionProbeBlending)
                    return true;
            }
            return false;
        }
        #endregion

        #region Primary Tex
        void DoPrimaryTextures(Material mat, bool isMobile){
            bool canPack = _PrimaryWorkflow.floatValue == 0;
            Foldouts.DoFoldout(foldouts, mat, "Primary Textures", canPack ? 1 : 0, Foldouts.Style.StandardButton);
            if (Foldouts.DoFoldoutButton(MGUI.packLabel, 11, canPack)) DoPackPrimaryTextures();
            if (Foldouts.BeginFoldout(foldouts, mat, "Primary Textures")) {
                MGUI.PropertyGroupParent(()=>{
                    if (!isMobile){
                        MGUI.PropertyGroup(()=>{
                            me.ShaderProperty(_PrimaryWorkflow, Tips.workflowLabel);
                            me.ShaderProperty(_PrimarySampleMode, Tips.samplingModeLabel);
                            if (_PrimarySampleMode.floatValue == 1)
                                me.ShaderProperty(_StochasticSharpness, Tips.stochasticSharpnessLabel);
                            if (_PrimaryWorkflow.floatValue == 1){
                                me.ShaderProperty(_PackedHeight, Tips.packedHeightLabel);
                            }
                            else if (_PrimaryWorkflow.floatValue == 2){
                                me.ShaderProperty(_SmoothnessSource, _SmoothnessToggle.floatValue == 0 ? Tips.roughnessSourceLabel : Tips.smoothnessSourceLabel);
                            }
                        });
                    }
                    MGUI.PropertyGroup(()=>{
                        me.TexturePropertySingleLine(Tips.baseColorAlphaLabel, _MainTex, _Color);
                        if (_BlendMode.floatValue > 0 && _AlphaSource.floatValue == 1 && !isMobile)
                            me.TexturePropertySingleLine(Tips.alphaMaskLabel, _AlphaMask, _AlphaMask.textureValue ? _AlphaMaskOpacity : null, _AlphaMask.textureValue ? _AlphaMaskChannel : null);
                        me.TexturePropertySingleLine(Tips.normalMapLabel, _NormalMap, _NormalMap.textureValue ? _NormalStrength : null);
                        MGUI.NormalWarning(_NormalMap);
                        if (_PrimaryWorkflow.floatValue == 0){
                            me.TexturePropertySingleLine(Tips.metallicLabel, _MetallicMap, _MetallicStrength);
                            MGUI.sRGBWarning(_MetallicMap);
                            me.TexturePropertySingleLine(_SmoothnessToggle.floatValue == 0 ? Tips.roughnessLabel : Tips.smoothnessLabel, _RoughnessMap, _RoughnessStrength);
                            MGUI.sRGBWarning(_RoughnessMap);
                            me.TexturePropertySingleLine(Tips.occlusionLabel, _OcclusionMap, _OcclusionMap.textureValue ? _OcclusionStrength : null);
                            MGUI.sRGBWarning(_OcclusionMap);
                            DoHeightMap(isMobile);
                        }
                        else if (_PrimaryWorkflow.floatValue == 1) {
                            me.TexturePropertySingleLine(Tips.packedMapLabel, _PackedMap);
                            MGUI.sRGBWarning(_PackedMap);
                            if (_PackedHeight.floatValue == 1 && !isTriplanar && !isMobile){
                                me.TexturePropertySingleLine(Tips.heightMaskLabel, _HeightMask, _HeightMask.textureValue ? _HeightMaskChannel : null);
                            }
                        }
                        else if (_PrimaryWorkflow.floatValue == 2) {
                            me.TexturePropertySingleLine(Tips.standSpecularMapLabel, _SpecGlossMap, _SpecGlossMap.textureValue ? _SpecTint : _SpecCol);
                            if (_SmoothnessSource.floatValue == 0){
                                me.TexturePropertySingleLine(_SmoothnessToggle.floatValue == 0 ? Tips.roughnessLabel : Tips.smoothnessLabel, _RoughnessMap, _RoughnessStrength);
                                MGUI.sRGBWarning(_RoughnessMap);
                            }
                            else {
                                me.ShaderProperty(_RoughnessStrength, _SmoothnessToggle.floatValue == 0 ? Tips.roughnessLabel : Tips.smoothnessLabel, 2);
                            }
                            me.TexturePropertySingleLine(Tips.occlusionLabel, _OcclusionMap, _OcclusionMap.textureValue ? _OcclusionStrength : null);
                            MGUI.sRGBWarning(_OcclusionMap);
                            DoHeightMap(isMobile);
                        }
                    });

                    if (_PrimaryWorkflow.floatValue == 1){
                        MGUI.PropertyGroup(()=>{
                            me.ShaderProperty(_MetallicChannel, Tips.metallicChannelLabel);
                            me.ShaderProperty(_RoughnessChannel, _SmoothnessToggle.floatValue == 0 ? Tips.roughnessChannelLabel : Tips.smoothnessChannelLabel);
                            me.ShaderProperty(_OcclusionChannel, Tips.occlusionChannelLabel);
                            if (_PackedHeight.floatValue == 1 && !isTriplanar && !isMobile){
                                me.ShaderProperty(_HeightChannel, Tips.heightChannelLabel);
                            }
                        });
                        MGUI.PropertyGroup(()=>{
                            me.ShaderProperty(_PackedMetallicStrength, Tips.metallicPackedLabel);
                            me.ShaderProperty(_PackedRoughnessStrength, _SmoothnessToggle.floatValue == 0 ? Tips.roughnessPackedLabel : Tips.smoothnessPackedLabel);
                            me.ShaderProperty(_PackedOcclusionStrength, Tips.occlusionPackedLabel);
                        });
                    }

                    if (isHeightmapped){
                        MGUI.PropertyGroup(()=>{
                            me.ShaderProperty(_HeightStrength, Tips.heightMapPackedLabel);
                            me.ShaderProperty(_HeightSteps, Tips.heightStepsLabel);
                            me.ShaderProperty(_HeightRefineSteps, Tips.heightRefineStepsLabel);
                            // me.ShaderProperty(_MinHeightSteps, "Min Height Steps");
                            // me.ShaderProperty(_MaxHeightSteps, "Max Height Steps");
                            me.ShaderProperty(_HeightOffset, Tips.heightOffsetLabel);
                            me.ShaderProperty(_HeightFalloff, Tips.heightFalloffLabel);
                            if (_HeightFalloff.floatValue == 1) {
                                me.ShaderProperty(_HeightMinRange, Tips.minRangeLabel);
                                me.ShaderProperty(_HeightMaxRange, Tips.maxRangeLabel);
                            }
                            me.ShaderProperty(_WriteDepth, Tips.writeDepthLabel);
                        });
                    }

                    MGUI.PropertyGroup(()=>{
                        if (!isTriplanar){
                            me.ShaderProperty(_UVMainSet, Tips.uvSetLabel);
                            if (_UVMainSet.floatValue >= 5){
                                me.ShaderProperty(_UVMainSwizzle, Tips.swizzleLabel);
                            }
                            MGUI.TextureSOScroll(me, _MainTex, _UVMainScroll);
                            me.ShaderProperty(_UVMainRotation, Tips.rotationLabel);
                        }
                        else {
                            MGUI.TextureSO(me, _MainTex);
                        }
                    });
                });
            }
            Foldouts.EndFoldout();
        }

        void DoHeightMap(bool isMobile){
            if (!isTriplanar && !isMobile){
                me.TexturePropertySingleLine(Tips.heightMapLabel, _HeightMap);
                MGUI.sRGBWarning(_HeightMap);
                if (_HeightMap.textureValue)
                    me.TexturePropertySingleLine(Tips.heightMaskLabel, _HeightMask, _HeightMask.textureValue ? _HeightMaskChannel : null);
            }
        }
        #endregion

        #region Emission
        void DoEmission(Material mat, bool isMobile){
            bool open = Foldouts.DoEmissionFoldout(foldouts, mat, me, "Emission");
            emissionEnabled = mat.globalIlluminationFlags != MaterialGlobalIlluminationFlags.EmissiveIsBlack;
            if (open){
                MGUI.PropertyGroupParent(()=>{
                    MGUI.ToggleGroup(!emissionEnabled);
                    MGUI.PropertyGroup(()=>{
                        bool hadEmissionTexture = _EmissionMap.textureValue != null;
                        me.LightmapEmissionFlagsProperty(0, true);
                        me.TexturePropertySingleLine(Tips.emissionLabel, _EmissionMap, _EmissionColor, _EmissionStrength);
                        if (!isMobile)
                            me.TexturePropertySingleLine(Tips.maskLabel, _EmissionMask, _EmissionMask.textureValue ? _EmissionMaskChannel : null);
                        float brightness = _EmissionColor.colorValue.maxColorComponent;
                        if (_EmissionMap.textureValue != null && !hadEmissionTexture && brightness <= 0f)
                            _EmissionColor.colorValue = Color.white;
                    });
                    if (!isMobile){
                        MGUI.PropertyGroup(()=>{
                            me.ShaderProperty(_EmissionPulseWave, Tips.emissPulseWaveLabel);
                            MGUI.ToggleGroup(_EmissionPulseWave.floatValue == 0);
                            me.ShaderProperty(_EmissionPulseStrength, Tips.pulseStrengthLabel);
                            me.ShaderProperty(_EmissionPulseSpeed, Tips.emissPulseSpeedLabel);
                            MGUI.ToggleGroupEnd();
                        });
                    }
                    MGUI.PropertyGroup(()=>{
                        me.ShaderProperty(_AudioLinkEmission, Tips.audioLinkLabel);
                        MGUI.ToggleGroup(_AudioLinkEmission.floatValue == 0);
                        me.ShaderProperty(_AudioLinkEmissionStrength, Tips.audioLinkEmissionStrengthLabel);
                        MGUI.SliderMinMax(_AudioLinkMin, _AudioLinkMax, 0f, 2f, Tips.remapLabel, 0);
                        me.ShaderProperty(_AudioLinkEmissionMeta, Tips.audioLinkEmissionMetaLabel);
                        MGUI.ToggleGroupEnd();
                    });
                    if (_EmissionMap.textureValue){
                        MGUI.PropertyGroup(()=>{
                            if (!isTriplanar){
                                me.ShaderProperty(_UVEmissionSet, Tips.uvSetLabel);
                                if (_UVEmissionSet.floatValue >= 5){
                                    me.ShaderProperty(_UVEmissionSwizzle, Tips.swizzleLabel);
                                }
                                MGUI.TextureSOScroll(me, _EmissionMap, _UVEmissionScroll);
                                me.ShaderProperty(_UVEmissionRotation, Tips.rotationLabel);
                            }
                            else {
                                MGUI.TextureSO(me, _EmissionMap);
                            }
                        });
                    }
                    MGUI.ToggleGroupEnd();
                });
            }
            Foldouts.EndFoldout();
        }
        #endregion

        #region Detail Tex
        void DoDetailTextures(Material mat){
            bool canPack = _DetailWorkflow.floatValue == 0;
            bool usesMetallic = _PrimaryWorkflow.floatValue != 2;
            Foldouts.DoFoldout(foldouts, mat, "Detail Textures", canPack ? 1 : 0, Foldouts.Style.StandardButton);
            if (Foldouts.DoFoldoutButton(MGUI.packLabel, 11, canPack)) DoPackDetailTextures();
            if (Foldouts.BeginFoldout(foldouts, mat, "Detail Textures")) {
                MGUI.PropertyGroupParent(()=>{
                    MGUI.PropertyGroup(()=>{
                        me.ShaderProperty(_DetailWorkflow, Tips.workflowLabel);
                        me.ShaderProperty(_DetailSampleMode, Tips.samplingModeLabel);
                        if (_DetailSampleMode.floatValue == 1)
                            me.ShaderProperty(_DetailStochasticSharpness, Tips.stochasticSharpnessLabel);
                    });
                    MGUI.PropertyGroup(()=>{
                        if (_DetailMainTex.textureValue){
                            me.ShaderProperty(_DetailColor, Tips.detailTintLabel);
                            MGUI.Space4();
                        }
                        me.TexturePropertySingleLine(Tips.detailAlbedoLabel, _DetailMainTex, _DetailMainTex.textureValue ? _DetailMainTexStrength : null, _DetailMainTex.textureValue && _DetailMaskMode.floatValue != 1 ? _DetailMainTexBlend : null);
                        me.TexturePropertySingleLine(Tips.detailNormalMapLabel, _DetailNormalMap, _DetailNormalMap.textureValue ? _DetailNormalStrength : null);
                        MGUI.NormalWarning(_DetailNormalMap);
                        if (_DetailWorkflow.floatValue == 0){
                            if (usesMetallic){
                                me.TexturePropertySingleLine(Tips.detailMetallicMapLabel, _DetailMetallicMap, _DetailMetallicMap.textureValue ? _DetailMetallicStrength : null, _DetailMetallicMap.textureValue && _DetailMaskMode.floatValue != 1 ? _DetailMetallicBlend : null);
                                MGUI.sRGBWarning(_DetailMetallicMap);
                            }
                            me.TexturePropertySingleLine(_SmoothnessToggle.floatValue == 0 ? Tips.detailRoughnessMapLabel : Tips.detailSmoothnessMapLabel, _DetailRoughnessMap, _DetailRoughnessMap.textureValue ? _DetailRoughnessStrength : null, _DetailRoughnessMap.textureValue && _DetailMaskMode.floatValue != 1  ? _DetailRoughnessBlend : null);
                            MGUI.sRGBWarning(_DetailRoughnessMap);
                            me.TexturePropertySingleLine(Tips.detailAOMapLabel, _DetailOcclusionMap, _DetailOcclusionMap.textureValue ? _DetailOcclusionStrength : null, _DetailOcclusionMap.textureValue && _DetailMaskMode.floatValue != 1 ? _DetailOcclusionBlend : null);
                            MGUI.sRGBWarning(_DetailOcclusionMap);
                        }
                        else {
                            me.TexturePropertySingleLine(Tips.packedMapLabel, _DetailPackedMap);
                            MGUI.sRGBWarning(_DetailPackedMap);
                        }
                        me.TexturePropertySingleLine(Tips.detailMaskLabel, _DetailMask, _DetailMask.textureValue ? _DetailMaskChannel : null, _DetailMask.textureValue || _DetailMaskMode.floatValue == 1 ? _DetailMaskMode : null);
                    });
                    if (_DetailWorkflow.floatValue == 1){
                        MGUI.PropertyGroup(()=>{
                            if (usesMetallic)
                                me.ShaderProperty(_DetailMetallicChannel, Tips.metallicChannelLabel);
                            me.ShaderProperty(_DetailRoughnessChannel, _SmoothnessToggle.floatValue == 0 ? Tips.roughnessChannelLabel : Tips.smoothnessChannelLabel);
                            me.ShaderProperty(_DetailOcclusionChannel, Tips.occlusionChannelLabel);
                        });
                        if (_DetailMaskMode.floatValue == 0){
                            MGUI.PropertyGroup(()=>{
                                if (usesMetallic)
                                    me.ShaderProperty(_DetailMetallicBlend, Tips.metallicBlendLabel);
                                me.ShaderProperty(_DetailRoughnessBlend, Tips.roughnessBlendLabel);
                                me.ShaderProperty(_DetailOcclusionBlend, Tips.occlusionBlendLabel);
                            });
                        }
                        MGUI.PropertyGroup(()=>{
                            if (usesMetallic)
                                me.ShaderProperty(_DetailMetallicStrength, Tips.metallicPackedLabel);
                            me.ShaderProperty(_DetailRoughnessStrength, _SmoothnessToggle.floatValue == 0 ? Tips.roughnessPackedLabel : Tips.smoothnessPackedLabel);
                            me.ShaderProperty(_DetailOcclusionStrength, Tips.occlusionPackedLabel);
                        });
                    }
                    if (_DetailMainTex.textureValue || _DetailNormalMap.textureValue || (_DetailWorkflow.floatValue == 0 && (_DetailMetallicMap.textureValue || _DetailRoughnessMap.textureValue || _DetailOcclusionMap.textureValue)) || (_DetailWorkflow.floatValue == 1 && _DetailPackedMap.textureValue)){
                        MGUI.PropertyGroup(()=>{
                            if (_DetailSampleMode.floatValue != 3){
                                me.ShaderProperty(_UVDetailSet, Tips.uvSetLabel);
                                if (_UVDetailSet.floatValue >= 5){
                                    me.ShaderProperty(_UVDetailSwizzle, Tips.swizzleLabel);
                                }
                                MGUI.TextureSOScroll(me, _DetailMainTex, _UVDetailScroll);
                                me.ShaderProperty(_UVDetailRotation, Tips.rotationLabel);
                            }
                            else {
                                MGUI.TextureSO(me, _DetailMainTex);
                            }
                        });
                    }
                });
            }
            Foldouts.EndFoldout();
        }

        void DoPackPrimaryTextures(){
            Material[] mats = TexturePacker.GetUnpacked(me.targets, "_PrimaryWorkflow");
            Undo.RecordObjects(mats, "Pack Textures");
            bool allPacked = true;
            foreach (Material target in mats)
                allPacked &= PackPrimaryTextures(target);
            if (allPacked){
                foreach (Material target in mats){
                    Undo.RecordObject(target, "Pack Textures");
                    target.SetInt("_PrimaryWorkflow", 1);
                    target.SetInt("_OcclusionChannel", 0);
                    target.SetInt("_RoughnessChannel", 1);
                    target.SetInt("_MetallicChannel", 2);
                    target.SetInt("_HeightChannel", 3);
                    target.SetFloat("_PackedMetallicStrength", 1f);
                    target.SetFloat("_PackedRoughnessStrength", 1f);
                    target.SetFloat("_PackedOcclusionStrength", 1f);
                    target.SetInt("_PackedHeight", target.GetTexture("_HeightMap") ? 1 : 0);
                    SetKeywords(target);
                    SetBlendMode(target);
                }
            }
            GUIUtility.ExitGUI();
        }

        void DoPackDetailTextures(){
            Material[] mats = TexturePacker.GetUnpacked(me.targets, "_DetailWorkflow");
            Undo.RecordObjects(mats, "Pack Textures");
            bool allPacked = true;
            foreach (Material target in mats)
                allPacked &= PackDetailTextures(target);
            if (allPacked){
                foreach (Material target in mats){
                    Undo.RecordObject(target, "Pack Textures");
                    target.SetInt("_DetailWorkflow", 1);
                    target.SetInt("_DetailOcclusionChannel", 0);
                    target.SetInt("_DetailRoughnessChannel", 1);
                    target.SetInt("_DetailMetallicChannel", 2);
                    SetKeywords(target);
                    SetBlendMode(target);
                }
            }
            GUIUtility.ExitGUI();
        }

        static bool PackPrimaryTextures(Material mat){
            float metallic = mat.GetFloat("_MetallicStrength");
            float roughness = mat.GetFloat("_RoughnessStrength");
            return TexturePacker.PackTextures(mat, "_PackedMap",
                new TexturePacker.Channel(mat.GetTexture("_OcclusionMap"), 1, mat.GetFloat("_OcclusionStrength"), 1f, true),
                new TexturePacker.Channel(mat.GetTexture("_RoughnessMap"), 1, roughness, roughness),
                new TexturePacker.Channel(mat.GetTexture("_MetallicMap"), 1, metallic, metallic),
                new TexturePacker.Channel(mat.GetTexture("_HeightMap"), 1)
            ) != null;
        }

        static bool PackDetailTextures(Material mat){
            bool replace = mat.GetInt("_DetailMaskMode") == 1;
            return TexturePacker.PackTextures(mat, "_DetailPackedMap",
                GetDetailChannel(mat, "_DetailOcclusionMap", "_DetailOcclusionStrength", "_DetailOcclusionBlend", replace),
                GetDetailChannel(mat, "_DetailRoughnessMap", "_DetailRoughnessStrength", "_DetailRoughnessBlend", replace),
                GetDetailChannel(mat, "_DetailMetallicMap", "_DetailMetallicStrength", "_DetailMetallicBlend", replace),
                replace ? default : GetDetailAlphaChannel(mat)
            ) != null;
        }

        static TexturePacker.Channel GetDetailAlphaChannel(Material mat){
            Texture alphaMap = null;
            foreach (string channel in new[]{ "Occlusion", "Roughness", "Metallic" }){
                Texture map = mat.GetTexture($"_Detail{channel}Map");
                if (map == null || mat.GetInt($"_Detail{channel}Blend") != 1)
                    continue;
                if (alphaMap == null)
                    alphaMap = map;
                else if (map != alphaMap)
                    Debug.LogWarning($"[Mochie] {mat.name}: several detail maps use Alpha blending, but the packed map can only hold one alpha. Using the alpha from {alphaMap.name}, so {map.name} will blend by it too.", mat);
            }
            return new TexturePacker.Channel(alphaMap, 3);
        }

        static TexturePacker.Channel GetDetailChannel(Material mat, string mapName, string strengthName, string blendName, bool replace){
            Texture map = mat.GetTexture(mapName);
            float? neutral = replace ? null : GetNeutralBlendValue(mat.GetInt(blendName));
            if (map == null && neutral == null)
                mat.SetFloat(strengthName, 0f);
            return new TexturePacker.Channel(map, 0, 1f, neutral ?? 1f);
        }

        static float? GetNeutralBlendValue(int blendMode){
            switch (blendMode){
                case 0: return 0f;      // Add
                case 2: return 1f;      // Mul
                case 3: return QualitySettings.activeColorSpace == ColorSpace.Linear ? 1f / 4.59479380f : 0.5f; // Mulx2
                case 4: return 0.5f;    // Overlay
                case 5: return 0f;      // Screen
                default: return null;
            }
        }
        #endregion

        #region Detail Tex Mobile
        void DoDetailTexturesMobile(Material mat){
            if (Foldouts.DoFoldout(foldouts, mat, "Detail Textures", Foldouts.Style.Standard)) {
                MGUI.PropertyGroupParent(()=>{
                    MGUI.PropertyGroup(()=>{
                        if (_DetailMainTex.textureValue){
                            me.ShaderProperty(_DetailColor, Tips.detailTintLabel);
                            MGUI.Space4();
                        }
                        me.TexturePropertySingleLine(Tips.detailAlbedoLabel, _DetailMainTex, _DetailMainTex.textureValue ? _DetailMainTexStrength : null, _DetailMainTex.textureValue && _DetailMaskMode.floatValue != 1 ? _DetailMainTexBlend : null);
                        me.TexturePropertySingleLine(Tips.detailNormalMapLabel, _DetailNormalMap, _DetailNormalMap.textureValue ? _DetailNormalStrength : null);
                        me.TexturePropertySingleLine(Tips.detailMaskLabel, _DetailMask, _DetailMask.textureValue ? _DetailMaskChannel : null, _DetailMask.textureValue || _DetailMaskMode.floatValue == 1 ? _DetailMaskMode : null);
                    });
                    if (_DetailMainTex.textureValue || _DetailNormalMap.textureValue){
                        MGUI.PropertyGroup(()=>{
                            me.ShaderProperty(_UVDetailSet, Tips.uvSetLabel);
                            if (_UVDetailSet.floatValue >= 5){
                                me.ShaderProperty(_UVDetailSwizzle, Tips.swizzleLabel);
                            }
                            MGUI.TextureSOScroll(me, _DetailMainTex, _UVDetailScroll);
                            me.ShaderProperty(_UVDetailRotation, Tips.rotationLabel);
                        });
                    }
                });
            }
            Foldouts.EndFoldout();
        }
        #endregion

        #region Specularity
        void DoSpecularity(Material mat, bool isMobile){
            bool hasSSR = !isMobile && !MGUI.IsMobileBuildTarget();
            bool hasMirror = !MGUI.IsMobileBuildTarget();
            if (Foldouts.DoFoldout(foldouts, mat, "Specularity", Foldouts.Style.Standard)) {
                MGUI.PropertyGroupParent(()=>{
                    MGUI.PropertyGroup(()=>{
                        MGUI.ToggleFloat(me, Tips.specularHighlightsLabel, _SpecularHighlightsToggle, _SpecularHighlightStrength);
                        MGUI.ToggleFloat(me, Tips.cubemapReflectionsLabel, _ReflectionsToggle, _ReflectionStrength);
                        if (hasMirror)
                            MGUI.ToggleFloat(me, Tips.mirrorReflectionsLabel, _MirrorReflectionsToggle, _MirrorReflectionStrength);
                        if (hasSSR){
                            MGUI.ToggleFloat(me, Tips.ssrLabel, _SSRToggle, _SSRStrength);
                            if (_SSRToggle.floatValue == 1){
                                MGUI.PropertyGroup(()=>{
                                    me.ShaderProperty(_SSREdgeFade, Tips.ssrEdgeFadeLabel);
                                    me.ShaderProperty(_SSRSteps, Tips.ssrStepsLabel);
                                    me.ShaderProperty(_VRSSR, Tips.enableInVRLabel);
                                });
                            }
                        }
                        if (_ShadingModel.floatValue == 0)
                            MGUI.ToggleFloat(me, Tips.useFresnelLabel, _FresnelToggle, _FresnelStrength);
                        me.ShaderProperty(_ContactHardening, Tips.contactHardeningLabel);
                    });
                    MGUI.PropertyGroup(()=>{
                        MGUI.ToggleFloat(me, Tips.gsaaLabel, _GSAAToggle, _GSAAStrength);
                        MGUI.ToggleSlider(me, Tips.reflShadowsLabel, _SpecularOcclusionToggle, _SpecularOcclusionStrength);
                    });
                    if (_MirrorReflectionsToggle.floatValue == 1 && hasMirror){
                        MGUI.DisplayInfo("Mirror reflections require a VRChat mirror component with this material's shader selected in its custom shader field. They replace environment reflections and cost as much as any other VRChat mirror, use them sparingly!");
                    }
                    if (_SSRToggle.floatValue == 1 && hasSSR){
                        MGUI.DisplayInfo("Screenspace reflections can be expensive, please use them sparingly!");
                    }
                });
            }
            Foldouts.EndFoldout();
        }
        #endregion

        #region Vertex Manip
        void DoVertexManipulation(Material mat){
            if (Foldouts.DoFoldout(foldouts, mat, me, _VertexManipulationToggle, "Vertex Manipulation", Foldouts.Style.StandardToggle)){
                MGUI.ToggleGroup(_VertexManipulationToggle.floatValue == 0);
                MGUI.PropertyGroupParent(()=>{
                    MGUI.PropertyGroup(()=>{
                        me.TexturePropertySingleLine(Tips.maskLabel, _VertexMask, _VertexMask.textureValue ? _VertexMaskChannel : null);
                        MGUI.Vector3Field(_VertexRotationStatic, Tips.staticRotationLabel, false);
                        MGUI.Vector3Field(_VertexRotationAnimated, Tips.animatedRotationLabel, false);
                        MGUI.Vector3Field(_VertexOffset, Tips.offsetLabel, false);
                        MGUI.Space1();
                    });
                });

                if (Foldouts.DoFoldout(foldouts, mat, me, _WindToggle, "Wind", Foldouts.Style.ThinToggle)) {
                    MGUI.PropertyGroupParent(()=>{
                        MGUI.ToggleGroup(_WindToggle.floatValue == 0);
                        MGUI.PropertyGroup(()=>{
                            me.TexturePropertySingleLine(Tips.noiseTextureLabel, _WindNoiseTex);
                            me.ShaderProperty(_WindMaskingMode, Tips.maskingModeLabel);
                            me.ShaderProperty(_WindSymmetry, Tips.symmetryLabel);
                            me.ShaderProperty(_WindLayers, Tips.layersLabel);
                            MGUI.Vector3Field(_WindDirection, Tips.directionLabel, false);
                            me.ShaderProperty(_WindStrength, Tips.globalStrengthLabel);
                        });
                        MGUI.PropertyGroup(()=>{
                            me.ShaderProperty(_WindContribution0, Tips.strengthLabel);
                            MGUI.Vector2Field(_WindScale0, Tips.scaleLabel);
                            MGUI.Vector2Field(_WindSpeed0, Tips.speedLabel);
                            me.ShaderProperty(_WindSmoothness0, Tips.windSmoothnessLabel);
                        });

                        if (_WindLayers.floatValue > 1){
                            MGUI.PropertyGroup(()=>{
                                me.ShaderProperty(_WindContribution1, Tips.strengthLabel);
                                MGUI.Vector2Field(_WindScale1, Tips.scaleLabel);
                                MGUI.Vector2Field(_WindSpeed1, Tips.speedLabel);
                                me.ShaderProperty(_WindSmoothness1, Tips.windSmoothnessLabel);
                            });
                        }

                        if (_WindLayers.floatValue > 2){
                            MGUI.PropertyGroup(()=>{
                                me.ShaderProperty(_WindContribution2, Tips.strengthLabel);
                                MGUI.Vector2Field(_WindScale2, Tips.scaleLabel);
                                MGUI.Vector2Field(_WindSpeed2, Tips.speedLabel);
                                me.ShaderProperty(_WindSmoothness2, Tips.windSmoothnessLabel);
                            });
                        }
                        MGUI.ToggleGroupEnd();
                    });
                }
                Foldouts.EndFoldout();
                MGUI.Space6();
                MGUI.ToggleGroupEnd();
            }
            Foldouts.EndFoldout();
        }
        #endregion
        
        #region Subsurface
        void DoSubsurface(Material mat){
            if (Foldouts.DoFoldout(foldouts, mat, me, _Subsurface, "Subsurface Scattering", Foldouts.Style.StandardToggle)){
                MGUI.ToggleGroup(_Subsurface.floatValue == 0);
                MGUI.PropertyGroupParent(()=>{
                    MGUI.PropertyGroup(() => {
                        me.TexturePropertySingleLine(Tips.thicknessMapLabel, _ThicknessMap, _ThicknessMapPower);
                        me.ShaderProperty(_ScatterCol, Tips.scatterColLabel);
                        me.ShaderProperty(_ScatterBaseColorTint, Tips.baseColorTintLabel);
                    });
                    MGUI.PropertyGroup(()=>{
                        me.ShaderProperty(_ScatterIntensity, Tips.scatterDirectLabel);
                        me.ShaderProperty(_ScatterAmbient, Tips.scatterIndirectLabel);
                        me.ShaderProperty(_ScatterShadow, Tips.scatterShadowLabel);
                        me.ShaderProperty(_WrappingFactor, Tips.scatterWrapLabel);
                        me.ShaderProperty(_ScatterDirectionality, Tips.scatterDirectionalityLabel);
                        if (_ScatterDirectionality.floatValue > 0){
                            me.ShaderProperty(_ScatterPow, Tips.scatterPowLabel);
                            me.ShaderProperty(_ScatterDist, Tips.scatterDistLabel);
                        }
                    });
                });
                MGUI.ToggleGroupEnd();
            }
            Foldouts.EndFoldout();
        }
        #endregion

        #region Rain
        void DoRain(Material mat){
            if (Foldouts.DoFoldout(foldouts, mat, me, _RainToggle, "Rain", Foldouts.Style.StandardToggle)){
                MGUI.ToggleGroup(_RainToggle.floatValue == 0);
                MGUI.PropertyGroupParent(()=>{
                    MGUI.PropertyGroup(()=>{
                        me.ShaderProperty(_RainMode, Tips.modeLabel);
                    });
                    if (_RainMode.floatValue == 0)
                        RainDroplets();
                    else if (_RainMode.floatValue == 1)
                        RainRipples();
                });
                if (_RainMode.floatValue == 2){
                    if (Foldouts.DoFoldout(foldouts, mat, "Droplets", Foldouts.Style.Thin)) {
                        MGUI.PropertyGroupParent(RainDroplets);
                    }
                    Foldouts.EndFoldout();

                    if (Foldouts.DoFoldout(foldouts, mat, "Ripples", Foldouts.Style.Thin)) {
                        MGUI.PropertyGroupParent(RainRipples);
                    }
                    Foldouts.EndFoldout();

                    if (Foldouts.DoFoldout(foldouts, mat, "Both", Foldouts.Style.Thin)) {
                        MGUI.PropertyGroupParent(RainBoth);
                    }
                    Foldouts.EndFoldout();
                    MGUI.Space6();
                }
                MGUI.ToggleGroupEnd();
            }
            Foldouts.EndFoldout();
        }

        void RainDroplets(){
            MGUI.PropertyGroup(()=>{
                if (_RainMode.floatValue != 2){
                    me.TexturePropertySingleLine(Tips.maskLabel, _RainMask, _RainMask.textureValue ? _RainMaskChannel : null);
                }
                me.ShaderProperty(_RainStrength, Tips.strengthLabel);
                me.ShaderProperty(_RainSpeed, Tips.speedLabel);
                me.ShaderProperty(_DynamicDroplets, Tips.dynamicDropletsLabel);
            });
            MGUI.PropertyGroup(()=>{
                me.ShaderProperty(_UVRainSet, Tips.uvSetLabel.text);
                if (_UVRainSet.floatValue >= 5)
                    me.ShaderProperty(_UVRainSwizzle, Tips.swizzleLabel);
                MGUI.Vector2Field(_RainScale, Tips.scaleLabel);
                me.ShaderProperty(_UVRainRotation, Tips.rotationLabel);
            });
        }

        void RainRipples(){
            MGUI.PropertyGroup(()=>{
                if (_RainMode.floatValue != 2){
                    me.TexturePropertySingleLine(Tips.maskLabel, _RainMask, _RainMask.textureValue ? _RainMaskChannel : null);
                }
                me.ShaderProperty(_RippleStrength, Tips.strengthLabel);
                me.ShaderProperty(_RippleSpeed, Tips.speedLabel);
                me.ShaderProperty(_RippleDensity, Tips.densityLabel);
                me.ShaderProperty(_RippleSize, Tips.sizeLabel);
                me.ShaderProperty(_RippleHorizonAdjustment, Tips.horizonAdjustmentLabel);
                me.ShaderProperty(_RippleHorizonAdjustmentDistance, Tips.adjustmentDistanceLabel);
            });
            if (_PuddleToggle.floatValue == 1){
                MGUI.PropertyGroup(()=>{
                    me.ShaderProperty(_PuddleRippleStrength, Tips.puddleStrengthLabel);
                    me.ShaderProperty(_PuddleRippleSpeed, Tips.puddleSpeedLabel);
                    me.ShaderProperty(_PuddleRippleDensity, Tips.puddleDensityLabel);
                    me.ShaderProperty(_PuddleRippleSize, Tips.puddleSizeLabel);
                });
            }
            MGUI.PropertyGroup(()=>{
                me.ShaderProperty(_UVRippleSet, Tips.uvSetLabel.text);
                if (_UVRippleSet.floatValue >= 5)
                    me.ShaderProperty(_UVRippleSwizzle, Tips.swizzleLabel);
                MGUI.Vector2Field(_RippleScale, Tips.scaleLabel);
                me.ShaderProperty(_UVRippleRotation, Tips.rotationLabel);
            });
        }

        void RainBoth(){
            MGUI.PropertyGroup(()=>{
                me.TexturePropertySingleLine(Tips.maskLabel, _RainMask, _RainMask.textureValue ? _RainMaskChannel : null);
                me.ShaderProperty(_RainThreshold, Tips.angleThresholdLabel);
                me.ShaderProperty(_RainThresholdSize, Tips.thresholdBlendLabel);
            });
        }
        #endregion

        #region Puddles
        void DoPuddles(Material mat){
            if (Foldouts.DoFoldout(foldouts, mat, me, _PuddleToggle, "Puddles", Foldouts.Style.StandardToggle)){
                MGUI.ToggleGroup(_PuddleToggle.floatValue == 0);
                MGUI.PropertyGroupParent(()=>{
                    MGUI.PropertyGroup(()=>{
                        if (_PuddleUseHeightMap.floatValue == 1 && isHeightmapped){
                            me.ShaderProperty(_PuddleTint, Tips.colorLabel);
                        }
                        else {
                            me.TexturePropertySingleLine(Tips.puddleMapLabel, _PuddleTexture, _PuddleTint);
                        }
                        MGUI.SliderMinMax01(_PuddleThresholdMin, _PuddleThresholdMax, Tips.thresholdLabel, 0);
                        me.ShaderProperty(_PuddleStrength, Tips.strengthLabel);
                        me.ShaderProperty(_PuddleMetallic, Tips.metallicLabel);
                        if ((_PrimaryWorkflow.floatValue != 1 && _OcclusionMap.textureValue) || _PrimaryWorkflow.floatValue == 1)
                            me.ShaderProperty(_PuddleOcclusionStrength, Tips.puddleOcclusionStrengthLabel);
                        
                    });
                    if (isHeightmapped){
                        MGUI.PropertyGroup(()=>{
                            if (_PuddleUseHeightMap.floatValue == 0)
                                me.ShaderProperty(_PuddleHeightStrength, Tips.puddleHeightStrengthLabel);
                            me.ShaderProperty(_PuddleUseHeightMap, Tips.useHeightMapLabel);
                            me.ShaderProperty(_PuddleHeightBasedTint, Tips.heightBasedTintingLabel);
                        });
                    }
                    MGUI.PropertyGroup(()=>{
                        me.ShaderProperty(_UVPuddleSet, Tips.uvSetLabel.text);
                        if (_UVPuddleSet.floatValue >= 5)
                            me.ShaderProperty(_UVPuddleSwizzle, Tips.swizzleLabel);
                        MGUI.TextureSOScroll(me, _PuddleTexture, _UVPuddleScroll);
                        me.ShaderProperty(_UVPuddleRotation, Tips.rotationLabel);
                    });
                });
                MGUI.ToggleGroupEnd();
            }
            Foldouts.EndFoldout();
        }
        #endregion

        #region Wetness
        void DoWetness(Material mat, MaterialProperty[] props){
            MaterialProperty toggle = FindProperty("_WetnessToggle", props, false);
            if (toggle == null || !WetnessMap.ShowTab(mat))
                return;
            WetnessMap.ApplyToSurfaceThrottled(mat);
            if (Foldouts.DoFoldout(foldouts, mat, me, toggle, "Wetness", Foldouts.Style.StandardToggle)){
                MGUI.PropertyGroupParent(()=>{
                    MGUI.ToggleGroup(toggle.floatValue == 0);
                    MGUI.PropertyGroup(()=>{
                        WetnessMap.DrawWaterField(System.Array.ConvertAll(me.targets, t => (Material)t), Tips.wetnessWaterLabel);
                        me.ShaderProperty(FindProperty("_WetnessSheen", props), Tips.wetnessStrengthLabel);
                        me.ShaderProperty(FindProperty("_WetnessDarkening", props), Tips.wetnessDarkeningLabel);
                    });
                    MGUI.PropertyGroup(()=>{
                        MGUI.ToggleSlider(me, Tips.wetnessRoughnessLabel, FindProperty("_WetnessRoughnessToggle", props), FindProperty("_WetnessRoughness", props));
                        MGUI.ToggleSlider(me, Tips.wetnessOcclusionLabel, FindProperty("_WetnessOcclusionToggle", props), FindProperty("_WetnessOcclusion", props));
                        MGUI.ToggleSlider(me, Tips.wetnessNormalsLabel, FindProperty("_WetnessNormalsToggle", props), FindProperty("_WetnessNormals", props));
                    });
                    MGUI.ToggleGroupEnd();
                });
            }
            Foldouts.EndFoldout();
        }
        #endregion

        #region Filtering
        void DoFiltering(Material mat){
            if (Foldouts.DoFoldout(foldouts, mat, me, _Filtering, "Filtering", Foldouts.Style.StandardToggle)){
                MGUI.ToggleGroup(_Filtering.floatValue == 0);
                MGUI.PropertyGroupParent(()=>{
                    MGUI.PropertyGroup(()=>{
                        me.ShaderProperty(_HueMode, Tips.hueModeLabel);
                        me.ShaderProperty(_MonoTint, Tips.monoTintLabel);
                    });
                });

                if (Foldouts.DoFoldout(foldouts, mat, "Post Processing", Foldouts.Style.Thin)) {
                    MGUI.PropertyGroupParent(()=>{
                        MGUI.PropertyGroup(()=>{
                            // me.TexturePropertySingleLine(Tips.colorGradingLUTLabel, _ColorGradingLUT, _ColorGradingLUTStrength);
                            me.ShaderProperty(_Tonemapping, Tips.tonemappingLabel);
                            me.ShaderProperty(_HuePost, Tips.hueLabel);
                            me.ShaderProperty(_SaturationPost, Tips.saturationLabel);
                            me.ShaderProperty(_BrightnessPost, Tips.brightnessLabel);
                            me.ShaderProperty(_ContrastPost, Tips.contrastLabel);
                        });
                    });
                }
                Foldouts.EndFoldout();

                if (Foldouts.DoFoldout(foldouts, mat, "Base Color", Foldouts.Style.Thin)) {
                    MGUI.PropertyGroupParent(()=>{
                        MGUI.PropertyGroup(()=>{
                            me.ShaderProperty(_Hue, Tips.hueLabel);
                            me.ShaderProperty(_Saturation, Tips.saturationLabel);
                            me.ShaderProperty(_Brightness, Tips.brightnessLabel);
                            me.ShaderProperty(_Contrast, Tips.contrastLabel);
                        });
                    });
                }
                Foldouts.EndFoldout();

                if (Foldouts.DoFoldout(foldouts, mat, "Detail Base Color", Foldouts.Style.Thin)) {
                    MGUI.PropertyGroupParent(()=>{
                        MGUI.PropertyGroup(()=>{
                            me.ShaderProperty(_HueDet, Tips.hueLabel);
                            me.ShaderProperty(_SaturationDet, Tips.saturationLabel);
                            me.ShaderProperty(_BrightnessDet, Tips.brightnessLabel);
                            me.ShaderProperty(_ContrastDet, Tips.contrastLabel);
                        });
                    });
                }
                Foldouts.EndFoldout();

                if (emissionEnabled){
                    if (Foldouts.DoFoldout(foldouts, mat, "Filtering/Emission", Foldouts.Style.Thin)) {
                        MGUI.PropertyGroupParent(()=>{
                            MGUI.PropertyGroup(()=>{
                                me.ShaderProperty(_HueEmiss, Tips.hueLabel);
                                me.ShaderProperty(_SaturationEmiss, Tips.saturationLabel);
                                me.ShaderProperty(_BrightnessEmiss, Tips.brightnessLabel);
                                me.ShaderProperty(_ContrastEmiss, Tips.contrastLabel);
                            });
                        });
                    }
                    Foldouts.EndFoldout();
                }
                MGUI.Space6();
                MGUI.ToggleGroupEnd();
            }
            Foldouts.EndFoldout();
        }
        #endregion

        #region UVs
        void DoUVs(Material mat, bool isMobile){

            bool needsHeightMaskUV = isHeightmapped && _HeightMask.textureValue;
            bool needsDetailMaskUV = _DetailMask.textureValue;
            bool needsRainMaskUV = _RainToggle.floatValue == 1 && _RainMask.textureValue && !isMobile;
            bool needsEmissionMaskUV = emissionEnabled && _EmissionMask.textureValue && !isMobile;
            bool needsAlphaMaskUV = _AlphaMask.textureValue && _AlphaSource.floatValue == 1 && _BlendMode.floatValue > 0;
            bool needsVertexMaskUV = _VertexManipulationToggle.floatValue == 1 && _VertexMask.textureValue && !isMobile;

            if (needsHeightMaskUV || needsDetailMaskUV || needsRainMaskUV || needsEmissionMaskUV || needsAlphaMaskUV || needsVertexMaskUV){
                if (Foldouts.DoFoldout(foldouts, mat, "Extra UVs", Foldouts.Style.Standard)){
                    MGUI.Space6();
                    if (needsDetailMaskUV){
                        if (Foldouts.DoFoldout(foldouts, mat, "Detail Mask", Foldouts.Style.Thin)) {
                            MGUI.PropertyGroupParent(()=>{
                                MGUI.PropertyGroup(()=>{
                                    me.ShaderProperty(_UVDetailMaskSet, Tips.uvSetLabel.text);
                                    if (_UVDetailMaskSet.floatValue >= 5)
                                        me.ShaderProperty(_UVDetailMaskSwizzle, Tips.swizzleLabel);
                                    MGUI.TextureSOScroll(me, _DetailMask, _UVDetailMaskScroll);
                                    me.ShaderProperty(_UVDetailMaskRotation, Tips.rotationLabel);
                                });
                            });
                        }
                        Foldouts.EndFoldout();
                    }
                    if (needsHeightMaskUV){
                        if (Foldouts.DoFoldout(foldouts, mat, "Height Mask", Foldouts.Style.Thin)) {
                            MGUI.PropertyGroupParent(()=>{
                                MGUI.PropertyGroup(()=>{
                                    me.ShaderProperty(_UVHeightMaskSet, Tips.uvSetLabel.text);
                                    if (_UVHeightMaskSet.floatValue >= 5)
                                        me.ShaderProperty(_UVHeightMaskSwizzle, Tips.swizzleLabel);
                                    MGUI.TextureSOScroll(me, _HeightMask, _UVHeightMaskScroll);
                                    me.ShaderProperty(_UVHeightMaskRotation, Tips.rotationLabel);
                                });
                            });
                        }
                        Foldouts.EndFoldout();
                    }
                    if (needsEmissionMaskUV){
                        if (Foldouts.DoFoldout(foldouts, mat, "Emission Mask", Foldouts.Style.Thin)) {
                            MGUI.PropertyGroupParent(()=>{
                                MGUI.PropertyGroup(()=>{
                                    me.ShaderProperty(_UVEmissionMaskSet, Tips.uvSetLabel.text);
                                    if (_UVEmissionMaskSet.floatValue >= 5)
                                        me.ShaderProperty(_UVEmissionMaskSwizzle, Tips.swizzleLabel);
                                    MGUI.TextureSOScroll(me, _EmissionMask, _UVEmissionMaskScroll);
                                    me.ShaderProperty(_UVEmissionMaskRotation, Tips.rotationLabel);
                                });
                            });
                        }
                        Foldouts.EndFoldout();
                    }
                    if (needsRainMaskUV){
                        if (Foldouts.DoFoldout(foldouts, mat, "Rain Mask", Foldouts.Style.Thin)) {
                            MGUI.PropertyGroupParent(()=>{
                                MGUI.PropertyGroup(()=>{
                                    me.ShaderProperty(_UVRainMaskSet, Tips.uvSetLabel.text);
                                    if (_UVRainMaskSet.floatValue >= 5)
                                        me.ShaderProperty(_UVRainMaskSwizzle, Tips.swizzleLabel);
                                    MGUI.TextureSOScroll(me, _RainMask, _UVRainMaskScroll);
                                    me.ShaderProperty(_UVRainMaskRotation, Tips.rotationLabel);
                                });
                            });
                        }
                        Foldouts.EndFoldout();
                    }
                    if (needsAlphaMaskUV){
                        if (Foldouts.DoFoldout(foldouts, mat, "Alpha Mask", Foldouts.Style.Thin)) {
                            MGUI.PropertyGroupParent(()=>{
                                MGUI.PropertyGroup(()=>{
                                    me.ShaderProperty(_UVAlphaMaskSet, Tips.uvSetLabel.text);
                                    if (_UVAlphaMaskSet.floatValue >= 5)
                                        me.ShaderProperty(_UVAlphaMaskSwizzle, Tips.swizzleLabel);
                                    MGUI.TextureSOScroll(me, _AlphaMask, _UVAlphaMaskScroll);
                                    me.ShaderProperty(_UVAlphaMaskRotation, Tips.rotationLabel);
                                });
                            });
                        }
                        Foldouts.EndFoldout();
                    }
                    if (needsVertexMaskUV){
                        if (Foldouts.DoFoldout(foldouts, mat, "Vertex Manipulation Mask", Foldouts.Style.Thin)) {
                            MGUI.PropertyGroupParent(()=>{
                                MGUI.PropertyGroup(()=>{
                                    me.ShaderProperty(_UVVertexMaskSet, Tips.uvSetLabel.text);
                                    MGUI.TextureSOScroll(me, _VertexMask, _UVVertexMaskScroll);
                                    me.ShaderProperty(_UVVertexMaskRotation, Tips.rotationLabel);
                                });
                            });
                        }
                        Foldouts.EndFoldout();
                    }
                    MGUI.Space6();
                }
                Foldouts.EndFoldout();
            }
        }
        #endregion

        #region Light Volumes
        void DoLightVolumes(Material mat) {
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
        }
        #endregion

        #region LTCGI
        void DoLTCGI(Material mat){
            if (MGUI.LTCGIInstalled)
                LTCGILayout(mat);
        }

        void LTCGILayout(Material mat){
            if (Foldouts.DoFoldout(foldouts, mat, me, _LTCGI, "LTCGI", Foldouts.Style.StandardToggle)){
                MGUI.ToggleGroup(_LTCGI.floatValue == 0);
                MGUI.PropertyGroupParent(()=>{
                    MGUI.PropertyGroup(()=>{
                        me.ShaderProperty(_LTCGIStrength, Tips.strengthLabel);
                        me.ShaderProperty(_LTCGIRoughness, Tips.roughnessMultiplierLabel);
                        me.ShaderProperty(_LTCGISpecularOcclusion, Tips.specularOcclusionLabel);
                    });
                    MGUI.PropertyGroup(()=>{
                        me.ShaderProperty(_LTCGI_DiffuseColor, Tips.diffuseColorLabel);
                        me.ShaderProperty(_LTCGI_SpecularColor, Tips.specularColorLabel);
                    });
                });
                MGUI.ToggleGroupEnd();
            }
            Foldouts.EndFoldout();
        }
        #endregion

        #region AreaLit
        void DoAreaLit(Material mat){
            if (MGUI.AreaLitInstalled)
                AreaLitLayout(mat);
        }

        void AreaLitLayout(Material mat){
            if (Foldouts.DoFoldout(foldouts, mat, me, _AreaLitToggle, "AreaLit", Foldouts.Style.StandardToggle)){
                MGUI.ToggleGroup(_AreaLitToggle.floatValue == 0);
                MGUI.PropertyGroupParent(()=>{
                    MGUI.PropertyGroup(()=>{
                        me.ShaderProperty(_AreaLitStrength, Tips.strengthLabel);
                        me.ShaderProperty(_AreaLitRoughnessMultiplier, Tips.roughnessMultiplierLabel);
                        me.ShaderProperty(_AreaLitSpecularOcclusion, Tips.specularOcclusionLabel);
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
                        me.TexturePropertySingleLine(Tips.areaLitOcclusionLabel, _AreaLitOcclusion);
                        if (_AreaLitOcclusion.textureValue){
                            me.ShaderProperty(_AreaLitOcclusionUVSet, Tips.uvSetLabel);
                        }
                        MGUI.TextureSO(me, _AreaLitOcclusion, _AreaLitOcclusion.textureValue);
                    });
                    MGUI.DisplayInfo("Note that the AreaLit package files MUST be inside a folder named AreaLit (case sensitive) directly in the Assets folder (Assets/AreaLit)");
                });
                MGUI.ToggleGroupEnd();
            }
            Foldouts.EndFoldout();
        }
        #endregion

        #region Lightmap Settings
        void DoLightmapSettings(Material mat){
            if (Foldouts.DoFoldout(foldouts, mat, "Lightmap Settings", Foldouts.Style.Standard)){
                MGUI.PropertyGroupParent(()=>{
                    MGUI.PropertyGroup(()=>{
                        me.ShaderProperty(_BakeryMode, Tips.bakeryModeLabel);
                        MGUI.ToggleFloat(me, Tips.bakerySpecularHighlightsLabel, _BAKERY_LMSPEC, _BakeryLMSpecStrength);
                        if (_BAKERY_LMSPEC.floatValue == 1)
                            me.ShaderProperty(_BakeryLMSpecRoughness, Tips.roughnessModifierLabel);
                    });
                    MGUI.PropertyGroup(()=>{
                        me.ShaderProperty(_BicubicSampling, Tips.bicubicLightmapLabel);
                        if (isHeightmapped)
                            me.ShaderProperty(_ApplyHeightOffset, Tips.heightmapLightmapLabel);
                        me.ShaderProperty(_BAKERY_SHNONLINEAR, Tips.nonlinearSHToggleLabel);
                        me.DoubleSidedGIField();
                        me.ShaderProperty(_IgnoreRealtimeGI, Tips.ignoreRealtimeGILabel);
                    });
                    if (isHeightmapped){
                        if (_ApplyHeightOffset.floatValue == 1){
                            MGUI.DisplayWarning("Please note that due to lightmaps being atlased, manipulating their uvs often reveals visual artifacts, and is often not recommended. Be sure to check for artifacts if using this option.");
                        }
                    }
                });
            }
            Foldouts.EndFoldout();
        }
        #endregion

        #region Render Settings
        void DoRenderSettings(Material mat){
            if (Foldouts.DoFoldout(foldouts, mat, "Render Settings", Foldouts.Style.Standard)){
                MGUI.PropertyGroupParent(()=>{
                    MGUI.PropertyGroup(()=>{
                        if (!_QueueOffset.hasMixedValue)
                            _QueueOffset.floatValue = (int)_QueueOffset.floatValue;
                        me.ShaderProperty(_QueueOffset, Tips.queueOffsetLabel);
                        MGUI.SpaceN1();
                        MGUI.DummyProperty(Tips.renderQueueLabel, mat.renderQueue.ToString());
                        me.ShaderProperty(_Culling, Tips.cullingLabel);
                        me.ShaderProperty(_OffsetFactor, Tips.depthOffsetFactorLabel);
                        me.ShaderProperty(_OffsetUnits, Tips.depthOffsetUnitsLabel);
                        me.EnableInstancingField();
                    });
                    MGUI.PropertyGroup(()=>{
                        me.TexturePropertySingleLine(Tips.defaultSamplerLabel, _DefaultSampler);
                        me.TexturePropertySingleLine(Tips.defaultDetailSamplerLabel, _DefaultDetailSampler);
                    });
                    MGUI.PropertyGroup(()=>{
                        me.ShaderProperty(_UnityFogToggle, Tips.unityFogToggleLabel);
                        me.ShaderProperty(_VertexBaseColor, Tips.vertexBaseColorLabel);
                        me.ShaderProperty(_FlipBackfaceNormals, Tips.flipBackfaceNormalsLabel);
                        me.ShaderProperty(_MaterialDebugMode, Tips.debugModeLabel);
                    });
                });
            }
            Foldouts.EndFoldout();
        }
        #endregion

        #region Debug Menu
        void DoDebug(Material mat){
            if (_MaterialDebugMode.floatValue == 1){
                if (Foldouts.DoFoldout(foldouts, mat, "Debug", Foldouts.Style.Standard)){
                    MGUI.PropertyGroupParent(()=>{
                        MGUI.PropertyGroup(()=>{
                            MGUI.EnumDropdown<DebugFlags>(_DebugFlags, Tips.debugViewLabel);
                        });
                    });

                    if (Foldouts.DoFoldout(foldouts, mat, "Default Textures", Foldouts.Style.Thin)) {
                        MGUI.PropertyGroupParent(()=>{
                            MGUI.PropertyGroup(()=>{
                                me.TexturePropertySingleLine(Tips.lutForFilamentSMLabel, _DFG);
                                me.TexturePropertySingleLine(Tips.ssrNoiseTextureLabel, _NoiseTexSSR);
                                me.TexturePropertySingleLine(Tips.dropletMapLabel, _DropletMask);
                                me.TexturePropertySingleLine(Tips.rainTextureSheetLabel, _RainSheet);
                                me.ShaderProperty(_RainColumns, Tips.rainTextureSheetColumnsLabel);
                                me.ShaderProperty(_RainRows, Tips.rainTextureSheetRowsLabel);
                            });
                        });
                    }
                    Foldouts.EndFoldout();

                    if (Foldouts.DoFoldout(foldouts, mat, "Debug/Render Settings", Foldouts.Style.Thin)) {
                        MGUI.PropertyGroupParent(()=>{
                            MGUI.PropertyGroup(()=>{
                                // The Blending Mode sets these
                                using (new EditorGUI.DisabledScope(true)){
                                    me.ShaderProperty(_SrcBlend, Tips.sourceBlendOpLabel);
                                    me.ShaderProperty(_DstBlend, Tips.destinationBlendOpLabel);
                                    me.ShaderProperty(_ZWrite, Tips.zWriteLabel);
                                }
                                me.ShaderProperty(_ZTest, Tips.zTestLabel);
                            });
                        });
                    }
                    Foldouts.EndFoldout();
                    MGUI.Space6();
                }
                Foldouts.EndFoldout();
            }
        }
        #endregion

        #region Keywords & Other
        static int SafeGetInt(Material mat, string prop, int defaultVal = 0){
            return mat != null && mat.HasProperty(prop) ? mat.GetInt(prop) : defaultVal;
        }

        public static void SetRainTextures(Material mat){
            MGUI.SetRainTextures(mat, !MGUI.IsMobileVersion(mat) && SafeGetInt(mat, "_RainToggle") == 1 && SafeGetInt(mat, "_RainMode") != 1);
        }

        public static void SetMirrorWrap(Material mat){
            if (!mat.HasProperty("_MirrorWrap"))
                return;
            Vector4 mirror = Vector4.zero;
            Texture primary = mat.GetTexture("_DefaultSampler");
            Texture detail = mat.GetTexture("_DefaultDetailSampler");
            if (primary){
                mirror.x = primary.wrapModeU == TextureWrapMode.Mirror ? 1 : 0;
                mirror.y = primary.wrapModeV == TextureWrapMode.Mirror ? 1 : 0;
            }
            if (detail){
                mirror.z = detail.wrapModeU == TextureWrapMode.Mirror ? 1 : 0;
                mirror.w = detail.wrapModeV == TextureWrapMode.Mirror ? 1 : 0;
            }
            mat.SetVector("_MirrorWrap", mirror);
        }

        static bool SSRCanShow(Material mat){
            if (SafeGetInt(mat, "_RainToggle") == 1 && SafeGetInt(mat, "_RainMode") != 1)
                return true;
            if (SafeGetInt(mat, "_PuddleToggle") == 1 || SafeGetInt(mat, "_WetnessToggle") == 1)
                return true;
            if (SafeGetInt(mat, "_DetailWorkflow") == 1 || mat.GetTexture("_DetailRoughnessMap"))
                return true;
            int workflow = SafeGetInt(mat, "_PrimaryWorkflow");
            string strengthProp = workflow == 1 ? "_PackedRoughnessStrength" : "_RoughnessStrength";
            float strength = mat.HasProperty(strengthProp) ? mat.GetFloat(strengthProp) : 1;
            string map = workflow == 1 ? "_PackedMap" : (workflow == 2 && SafeGetInt(mat, "_SmoothnessSource") == 1 ? "_SpecGlossMap" : "_RoughnessMap");
            float lowest = SafeGetInt(mat, "_SmoothnessToggle") == 1 ? 1 - strength : (mat.GetTexture(map) ? 0 : strength);
            return lowest < 0.2f;
        }

        // Unity Standard's properties for VRChat's fallback
        static void SetFallbackProperties(Material mat){
            if (!mat.HasProperty("_Glossiness"))
                return;
            int workflow = SafeGetInt(mat, "_PrimaryWorkflow");
            bool packed = workflow == 1;
            string roughnessMap = packed ? "_PackedMap" : (workflow == 2 && SafeGetInt(mat, "_SmoothnessSource") == 1 ? "_SpecGlossMap" : "_RoughnessMap");
            Texture metallicMap = mat.GetTexture(packed ? "_PackedMap" : "_MetallicMap");
            float roughness = mat.GetFloat(packed ? "_PackedRoughnessStrength" : "_RoughnessStrength");
            float metallic = mat.GetFloat(packed ? "_PackedMetallicStrength" : "_MetallicStrength");
            mat.SetFloat("_Glossiness", mat.GetTexture(roughnessMap) ? 0.5f : 1f - Mathf.Abs(SafeGetInt(mat, "_SmoothnessToggle") - roughness));
            mat.SetFloat("_Metallic", workflow == 2 || metallicMap ? 0f : metallic);
            mat.SetTexture("_BumpMap", mat.GetTexture("_NormalMap"));
            mat.SetFloat("_BumpScale", mat.GetFloat("_NormalStrength"));
            int blendMode = SafeGetInt(mat, "_BlendMode");
            mat.SetFloat("_Mode", blendMode == 4 ? 2 : blendMode);
        }

        void SetProperties(Material mat){
            if (mat.HasProperty("_SampleNormal"))
                mat.SetInt("_SampleNormal", mat.GetTexture("_NormalMap") ? 1 : 0);
            if (mat.HasProperty("_SampleMetallic"))
                mat.SetInt("_SampleMetallic", mat.GetTexture("_MetallicMap") ? 1 : 0);
            if (mat.HasProperty("_SampleSpecular"))
                mat.SetInt("_SampleSpecular", mat.GetTexture("_SpecGlossMap") ? 1 : 0);
            if (mat.HasProperty("_SampleRoughness"))
                mat.SetInt("_SampleRoughness", mat.GetTexture("_RoughnessMap") ? 1 : 0);
            if (mat.HasProperty("_SampleOcclusion"))
                mat.SetInt("_SampleOcclusion", mat.GetTexture("_OcclusionMap") ? 1 : 0);
        }

        void SetKeywords(Material mat){
            
            MGUI.ClearKeywords(mat);
            MaterialEditor.FixupEmissiveFlag(mat);
            bool isEmissive = (mat.globalIlluminationFlags & MaterialGlobalIlluminationFlags.EmissiveIsBlack) == 0;
            bool enableParallax = (SafeGetInt(mat, "_PrimaryWorkflow") != 1 ? mat.GetTexture("_HeightMap") : SafeGetInt(mat, "_PackedHeight") == 1) && SafeGetInt(mat, "_PrimarySampleMode") != 3;

            if (mat.HasProperty("_SampleNormal"))
                mat.SetInt("_SampleNormal", mat.GetTexture("_NormalMap") ? 1 : 0);
            if (mat.HasProperty("_SampleMetallic"))
                mat.SetInt("_SampleMetallic", mat.GetTexture("_MetallicMap") ? 1 : 0);
            if (mat.HasProperty("_SampleSpecular"))
                mat.SetInt("_SampleSpecular", mat.GetTexture("_SpecGlossMap") ? 1 : 0);
            if (mat.HasProperty("_SampleRoughness"))
                mat.SetInt("_SampleRoughness", mat.GetTexture("_RoughnessMap") ? 1 : 0);
            if (mat.HasProperty("_SampleOcclusion"))
                mat.SetInt("_SampleOcclusion", mat.GetTexture("_OcclusionMap") ? 1 : 0);
            if (mat.HasProperty("_SampleCustomLUT"))
                mat.SetInt("_SampleCustomLUT", mat.GetTexture("_ColorGradingLUT") ? 1 : 0);
            SetFallbackProperties(mat);
            SetMirrorWrap(mat);

            MGUI.SetKeyword(mat, "_EMISSION_ON", isEmissive);
            MGUI.SetKeyword(mat, "_PARALLAX_ON", enableParallax);
            MGUI.SetKeyword(mat, "_PARALLAX_DEPTH_ON", enableParallax && SafeGetInt(mat, "_WriteDepth") == 1 && !MGUI.IsMobileVersion(mat));
            MGUI.SetKeyword(mat, "_WORKFLOW_PACKED_ON", SafeGetInt(mat, "_PrimaryWorkflow") == 1);
            MGUI.SetKeyword(mat, "_WORKFLOW_SPECULAR_ON", SafeGetInt(mat, "_PrimaryWorkflow") == 2);
            MGUI.SetKeyword(mat, "_WORKFLOW_DETAIL_PACKED_ON", SafeGetInt(mat, "_DetailWorkflow") == 1);
            MGUI.SetKeyword(mat, "_STOCHASTIC_ON", SafeGetInt(mat, "_PrimarySampleMode") == 1);
            MGUI.SetKeyword(mat, "_SUPERSAMPLING_ON", SafeGetInt(mat, "_PrimarySampleMode") == 2);
            MGUI.SetKeyword(mat, "_TRIPLANAR_ON", SafeGetInt(mat, "_PrimarySampleMode") == 3);
            MGUI.SetKeyword(mat, "_STOCHASTIC_DETAIL_ON", SafeGetInt(mat, "_DetailSampleMode") == 1);
            MGUI.SetKeyword(mat, "_SUPERSAMPLING_DETAIL_ON", SafeGetInt(mat, "_DetailSampleMode") == 2);
            MGUI.SetKeyword(mat, "_TRIPLANAR_DETAIL_ON", SafeGetInt(mat, "_DetailSampleMode") == 3);
            MGUI.SetKeyword(mat, "_DETAIL_MAINTEX_ON", mat.GetTexture("_DetailMainTex"));
            MGUI.SetKeyword(mat, "_DETAIL_NORMAL_ON", mat.GetTexture("_DetailNormalMap"));
            MGUI.SetKeyword(mat, "_DETAIL_METALLIC_ON", mat.GetTexture("_DetailMetallicMap"));
            MGUI.SetKeyword(mat, "_DETAIL_ROUGHNESS_ON", mat.GetTexture("_DetailRoughnessMap"));
            MGUI.SetKeyword(mat, "_DETAIL_OCCLUSION_ON", mat.GetTexture("_DetailOcclusionMap"));
            MGUI.SetKeyword(mat, "_SSR_ON", SafeGetInt(mat, "_SSRToggle") == 1 && SSRCanShow(mat));
            MGUI.SetKeyword(mat, "_SUBSURFACE_ON", SafeGetInt(mat, "_Subsurface") == 1);
            MGUI.SetKeyword(mat, "_WETNESS_ON", SafeGetInt(mat, "_WetnessToggle") == 1 && mat.HasProperty("_WetnessMap") && mat.GetTexture("_WetnessMap") != null);
            MGUI.SetKeyword(mat, "_RAIN_DROPLETS_ON", SafeGetInt(mat, "_RainToggle") == 1 && SafeGetInt(mat, "_RainMode") == 0);
            MGUI.SetKeyword(mat, "_RAIN_RIPPLES_ON", SafeGetInt(mat, "_RainToggle") == 1 && SafeGetInt(mat, "_RainMode") == 1);
            MGUI.SetKeyword(mat, "_RAIN_AUTO_ON", SafeGetInt(mat, "_RainToggle") == 1 && SafeGetInt(mat, "_RainMode") == 2);
            SetRainTextures(mat);
            MGUI.SetKeyword(mat, "BAKERY_SH", SafeGetInt(mat, "_BakeryMode") == 1);
            MGUI.SetKeyword(mat, "BAKERY_RNM", SafeGetInt(mat, "_BakeryMode") == 2);
            MGUI.SetKeyword(mat, "BAKERY_MONOSH", SafeGetInt(mat, "_BakeryMode") == 3);
            MGUI.SetKeyword(mat, "BAKERY_LMSPEC", SafeGetInt(mat, "_BAKERY_LMSPEC") == 1);
            MGUI.SetKeyword(mat, "BAKERY_SHNONLINEAR", SafeGetInt(mat, "_BAKERY_SHNONLINEAR") == 1);
            MGUI.SetKeyword(mat, "_BICUBIC_SAMPLING_ON", SafeGetInt(mat, "_BicubicSampling") == 1);
            bool areaLit = SafeGetInt(mat, "_AreaLitToggle") == 1 && MGUI.AreaLitInstalled;
            MGUI.SetKeyword(mat, "_AREALIT_ON", areaLit);
            MGUI.SetKeyword(mat, "_OPAQUELIGHTS_OFF", areaLit && SafeGetInt(mat, "_OpaqueLights") == 0);
            MGUI.SetKeyword(mat, "LTCGI", SafeGetInt(mat, "_LTCGI") == 1 && MGUI.LTCGIInstalled);
            MGUI.SetKeyword(mat, "_LIGHTVOLUMES_ON", SafeGetInt(mat, "_LightVolumesToggle") == 1);
            MGUI.SetKeyword(mat, "_LIGHTVOLUMES_PERLIGHT_ON", SafeGetInt(mat, "_LightVolumesToggle") == 1 && SafeGetInt(mat, "_LightVolumeSpecularity") == 2);
            MGUI.SetKeyword(mat, "_MATERIAL_DEBUG_ON", SafeGetInt(mat, "_MaterialDebugMode") == 1);
            MGUI.SetTimeSourceKeywords(mat);
            MGUI.SetKeyword(mat, "_REFLECTIONS_ON", SafeGetInt(mat, "_ReflectionsToggle") == 1 || SafeGetInt(mat, "_MirrorReflectionsToggle") == 1);
            MGUI.SetKeyword(mat, "_SPECULAR_HIGHLIGHTS_ON", SafeGetInt(mat, "_SpecularHighlightsToggle") == 1);
            MGUI.SetKeyword(mat, "_NORMALMAP_ON", mat.GetTexture("_NormalMap"));
            MGUI.SetKeyword(mat, "_AUDIOLINK_ON", SafeGetInt(mat, "_AudioLinkEmission") > 0 && isEmissive);
            MGUI.SetKeyword(mat, "_AUDIOLINK_META_ON", SafeGetInt(mat, "_AudioLinkEmission") > 0 && SafeGetInt(mat, "_AudioLinkEmissionMeta") > 0 && isEmissive);
            MGUI.SetKeyword(mat, "_VERTEX_MANIPULATION_ON", SafeGetInt(mat, "_VertexManipulationToggle") == 1 && !MGUI.IsMobileVersion(mat));
            MGUI.SetKeyword(mat, "_FILTERING_ON", SafeGetInt(mat, "_Filtering") == 1);
            MGUI.SetKeyword(mat, "_GSAA_ON", SafeGetInt(mat, "_GSAAToggle") == 1);
        }
        #endregion

        #region Blend Mode
        public static void SetBlendMode(Material mat){
            SetBlendMode(mat, MGUI.IsMobileBuildTarget());
        }

        static void SetBlendMode(Material mat, bool mobileTarget){
            bool ssr = SafeGetInt(mat, "_SSRToggle") == 1 && SSRCanShow(mat) && !mobileTarget;
            bool isMobile = MGUI.IsMobileVersion(mat);
            int blendMode = SafeGetInt(mat, "_BlendMode");
            int queueOffset = SafeGetInt(mat, "_QueueOffset");
            if (mat.HasProperty("_AlphaToMask"))
                mat.SetInt("_AlphaToMask", blendMode == 1 ? 1 : 0);	

            switch (blendMode){
                case 0:
                    mat.SetOverrideTag("RenderType", "Opaque");
                    mat.SetInt("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.One);
                    mat.SetInt("_DstBlend", (int)UnityEngine.Rendering.BlendMode.Zero);
                    mat.SetInt("_ZWrite", 1);
                    mat.DisableKeyword("_ALPHATEST_ON");
                    mat.DisableKeyword("_ALPHADITHER_ON");
                    mat.DisableKeyword("_ALPHABLEND_ON");
                    mat.DisableKeyword("_ALPHAPREMULTIPLY_ON");
                    if (ssr && !isMobile)
                        mat.renderQueue = (int)UnityEngine.Rendering.RenderQueue.AlphaTest+51+queueOffset;
                    else
                        mat.renderQueue = (int)UnityEngine.Rendering.RenderQueue.Geometry+queueOffset;
                    break;
                case 1:
                    mat.SetOverrideTag("RenderType", "TransparentCutout");
                    mat.SetInt("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.One);
                    mat.SetInt("_DstBlend", (int)UnityEngine.Rendering.BlendMode.Zero);
                    mat.SetInt("_ZWrite", 1);
                    mat.EnableKeyword("_ALPHATEST_ON");
                    mat.DisableKeyword("_ALPHADITHER_ON");
                    mat.DisableKeyword("_ALPHABLEND_ON");
                    mat.DisableKeyword("_ALPHAPREMULTIPLY_ON");
                    if (ssr && !isMobile)
                        mat.renderQueue = (int)UnityEngine.Rendering.RenderQueue.AlphaTest+51+queueOffset;
                    else
                        mat.renderQueue = (int)UnityEngine.Rendering.RenderQueue.AlphaTest+queueOffset;
                    break;
                case 4:
                    mat.SetOverrideTag("RenderType", "TransparentCutout");
                    mat.SetInt("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.One);
                    mat.SetInt("_DstBlend", (int)UnityEngine.Rendering.BlendMode.Zero);
                    mat.SetInt("_ZWrite", 1);
                    mat.DisableKeyword("_ALPHATEST_ON");
                    mat.EnableKeyword("_ALPHADITHER_ON");
                    mat.DisableKeyword("_ALPHABLEND_ON");
                    mat.DisableKeyword("_ALPHAPREMULTIPLY_ON");
                    if (ssr && !isMobile)
                        mat.renderQueue = (int)UnityEngine.Rendering.RenderQueue.AlphaTest+51+queueOffset;
                    else
                        mat.renderQueue = (int)UnityEngine.Rendering.RenderQueue.AlphaTest+queueOffset;
                    break;
                case 2:
                    mat.SetOverrideTag("RenderType", "Transparent");
                    mat.SetInt("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.SrcAlpha);
                    mat.SetInt("_DstBlend", (int)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
                    mat.SetInt("_ZWrite", 0);
                    mat.DisableKeyword("_ALPHATEST_ON");
                    mat.DisableKeyword("_ALPHADITHER_ON");
                    mat.EnableKeyword("_ALPHABLEND_ON");
                    mat.DisableKeyword("_ALPHAPREMULTIPLY_ON");
                    mat.renderQueue = (int)UnityEngine.Rendering.RenderQueue.Transparent+mat.GetInt("_QueueOffset");
                    break;
                case 3:
                    mat.SetOverrideTag("RenderType", "Transparent");
                    mat.SetInt("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.One);
                    mat.SetInt("_DstBlend", (int)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
                    mat.SetInt("_ZWrite", 0);
                    mat.DisableKeyword("_ALPHATEST_ON");
                    mat.DisableKeyword("_ALPHADITHER_ON");
                    mat.DisableKeyword("_ALPHABLEND_ON");
                    mat.EnableKeyword("_ALPHAPREMULTIPLY_ON");
                    mat.renderQueue = (int)UnityEngine.Rendering.RenderQueue.Transparent+mat.GetInt("_QueueOffset");
                    break;
            }
        }

        static void SetGrabPass(Material mat, bool mobileTarget){
            bool isMobile = MGUI.IsMobileVersion(mat);
            mat.SetShaderPassEnabled("GrabPass", SafeGetInt(mat, "_SSRToggle") == 1 && SSRCanShow(mat) && !isMobile && !mobileTarget);
        }

        public void SyncToBuildTarget(Material mat, bool mobile){
            SetGrabPass(mat, mobile);
            SetBlendMode(mat, mobile);
        }
        #endregion

        #region Utilities
        static Texture GetOldTexture(Material mat, Shader oldShader, string name){
            return oldShader.FindPropertyIndex(name) >= 0 ? mat.GetTexture(name) : null;
        }

        void TransferStandardTextures(Material mat, Shader oldShader){
            if (MGUI.IsUnityStandard(oldShader)){
                Texture bumpMap = GetOldTexture(mat, oldShader, "_BumpMap");
                Texture metallicGlossMap = GetOldTexture(mat, oldShader, "_MetallicGlossMap");
                Texture parallaxMap = GetOldTexture(mat, oldShader, "_ParallaxMap");
                Texture detailAlbedoMap = GetOldTexture(mat, oldShader, "_DetailAlbedoMap");
                if (bumpMap != null){
                    mat.SetTexture("_NormalMap", bumpMap);
                    if (oldShader.FindPropertyIndex("_BumpScale") >= 0)
                        mat.SetFloat("_NormalStrength", Mathf.Clamp01(mat.GetFloat("_BumpScale")));
                }
                if (metallicGlossMap != null)
                    mat.SetTexture("_MetallicMap", metallicGlossMap);
                if (parallaxMap != null)
                    mat.SetTexture("_HeightMap", parallaxMap);
                if (detailAlbedoMap != null)
                    mat.SetTexture("_DetailMainTex", detailAlbedoMap);
            }
            if (MGUI.IsUnityRoughness(oldShader)){
                Texture specGlossMap = mat.GetTexture("_SpecGlossMap");
                if (specGlossMap != null){
                    mat.SetTexture("_RoughnessMap", specGlossMap);
                    mat.SetTexture("_SpecGlossMap", null);
                }
            }
        }

        class SpecularSetup {
            Color specColor;
            float glossiness;
            float glossMapScale;
            bool albedoAlphaSmoothness;

            public static SpecularSetup Read(Material mat, Shader oldShader){
                if (!MGUI.IsUnitySpecular(oldShader))
                    return null;
                return new SpecularSetup {
                    specColor = mat.HasProperty("_SpecColor") ? mat.GetColor("_SpecColor") : new Color(0.2f, 0.2f, 0.2f, 1f),
                    glossiness = mat.HasProperty("_Glossiness") ? mat.GetFloat("_Glossiness") : 0.5f,
                    glossMapScale = mat.HasProperty("_GlossMapScale") ? mat.GetFloat("_GlossMapScale") : 1f,
                    albedoAlphaSmoothness = SafeGetInt(mat, "_SmoothnessTextureChannel") == 1
                };
            }

            public void Apply(Material mat){
                mat.SetInt("_PrimaryWorkflow", 2);
                mat.SetInt("_SmoothnessToggle", 1);
                mat.SetColor("_SpecCol", specColor);
                if (albedoAlphaSmoothness){
                    mat.SetInt("_SmoothnessSource", 0);
                    mat.SetFloat("_RoughnessStrength", glossMapScale);
                }
                else {
                    mat.SetInt("_SmoothnessSource", 1);
                    mat.SetFloat("_RoughnessStrength", mat.GetTexture("_SpecGlossMap") ? glossMapScale : glossiness);
                }
            }
        }

        // Unity's metallic map: metallic in red, smoothness in alpha
        class MetallicSetup {
            float glossMapScale;

            public static MetallicSetup Read(Material mat, Shader oldShader){
                if (!MGUI.IsUnityMetallic(oldShader))
                    return null;
                if (!mat.GetTexture("_MetallicGlossMap") || mat.GetTexture("_OcclusionMap") || mat.GetTexture("_ParallaxMap") || SafeGetInt(mat, "_SmoothnessTextureChannel") == 1)
                    return null;
                return new MetallicSetup {
                    glossMapScale = mat.HasProperty("_GlossMapScale") ? mat.GetFloat("_GlossMapScale") : 1f
                };
            }

            public void Apply(Material mat){
                mat.SetTexture("_PackedMap", mat.GetTexture("_MetallicMap"));
                mat.SetTexture("_MetallicMap", null);
                mat.SetInt("_PrimaryWorkflow", 1);
                mat.SetInt("_SmoothnessToggle", 1);
                mat.SetInt("_MetallicChannel", 0);
                mat.SetInt("_RoughnessChannel", 3);
                mat.SetInt("_PackedHeight", 0);
                mat.SetFloat("_PackedMetallicStrength", 1f);
                mat.SetFloat("_PackedRoughnessStrength", glossMapScale);
                mat.SetFloat("_PackedOcclusionStrength", 0f);
            }
        }

        // Unity's metallic and smoothness (or roughness) sliders, or its metallic map without packing
        class MetallicValues {
            float glossiness;
            float metallic;
            bool hasMetallicMap;
            bool albedoAlphaSmoothness;
            bool isRoughness;
            bool hasRoughnessMap;

            public static MetallicValues Read(Material mat, Shader oldShader){
                if (!MGUI.IsUnityMetallic(oldShader) && !MGUI.IsUnityRoughness(oldShader))
                    return null;
                return new MetallicValues {
                    isRoughness = MGUI.IsUnityRoughness(oldShader),
                    hasRoughnessMap = mat.HasProperty("_SpecGlossMap") && mat.GetTexture("_SpecGlossMap"),
                    glossiness = mat.HasProperty("_Glossiness") ? mat.GetFloat("_Glossiness") : 0.5f,
                    metallic = mat.HasProperty("_Metallic") ? mat.GetFloat("_Metallic") : 0f,
                    hasMetallicMap = mat.HasProperty("_MetallicGlossMap") && mat.GetTexture("_MetallicGlossMap"),
                    albedoAlphaSmoothness = SafeGetInt(mat, "_SmoothnessTextureChannel") == 1
                };
            }

            public void Apply(Material mat){
                mat.SetFloat("_MetallicStrength", hasMetallicMap ? 1f : metallic);
                if (isRoughness){
                    mat.SetFloat("_RoughnessStrength", hasRoughnessMap ? 1f : glossiness);
                    return;
                }
                if (!hasMetallicMap && !albedoAlphaSmoothness){
                    mat.SetInt("_SmoothnessToggle", 1);
                    mat.SetFloat("_RoughnessStrength", glossiness);
                }
            }
        }

        // What every Unity setup has under other names: the blending mode, height scale and detail maps
        class SharedValues {
            int mode;
            float parallax;
            bool hasDetailMaps;
            Vector2 detailScale;
            Vector2 detailOffset;
            float detailNormalScale;
            int uvSec;

            public static SharedValues Read(Material mat, Shader oldShader){
                if (!MGUI.IsUnityStandard(oldShader))
                    return null;
                bool hasDetailMap = mat.HasProperty("_DetailAlbedoMap");
                return new SharedValues {
                    mode = SafeGetInt(mat, "_Mode"),
                    parallax = mat.HasProperty("_Parallax") ? mat.GetFloat("_Parallax") : 0.02f,
                    hasDetailMaps = (hasDetailMap && mat.GetTexture("_DetailAlbedoMap")) || (mat.HasProperty("_DetailNormalMap") && mat.GetTexture("_DetailNormalMap")),
                    detailScale = hasDetailMap ? mat.GetTextureScale("_DetailAlbedoMap") : Vector2.one,
                    detailOffset = hasDetailMap ? mat.GetTextureOffset("_DetailAlbedoMap") : Vector2.zero,
                    detailNormalScale = mat.HasProperty("_DetailNormalMapScale") ? mat.GetFloat("_DetailNormalMapScale") : 1f,
                    uvSec = SafeGetInt(mat, "_UVSec")
                };
            }

            public void Apply(Material mat){
                mat.SetInt("_BlendMode", mode);
                if (mat.GetTexture("_HeightMap"))
                    mat.SetFloat("_HeightStrength", parallax);
                if (!hasDetailMaps)
                    return;
                // Mulx2
                mat.SetInt("_DetailMainTexBlend", 3);
                mat.SetTextureScale("_DetailMainTex", detailScale);
                mat.SetTextureOffset("_DetailMainTex", detailOffset);
                mat.SetFloat("_DetailNormalStrength", Mathf.Clamp01(detailNormalScale));
                mat.SetInt("_UVDetailSet", uvSec);
                // Unity's detail mask is an alpha that tiles with the main maps
                mat.SetInt("_DetailMaskChannel", 3);
                mat.SetTextureScale("_DetailMask", mat.GetTextureScale("_MainTex"));
                mat.SetTextureOffset("_DetailMask", mat.GetTextureOffset("_MainTex"));
            }
        }

        public override void AssignNewShaderToMaterial(Material mat, Shader oldShader, Shader newShader) {
            SpecularSetup specularSetup = SpecularSetup.Read(mat, oldShader);
            MetallicSetup metallicSetup = MetallicSetup.Read(mat, oldShader);
            MetallicValues metallicValues = metallicSetup == null ? MetallicValues.Read(mat, oldShader) : null;
            SharedValues sharedValues = SharedValues.Read(mat, oldShader);
            base.AssignNewShaderToMaterial(mat, oldShader, newShader);
            TransferStandardTextures(mat, oldShader);
            specularSetup?.Apply(mat);
            metallicSetup?.Apply(mat);
            metallicValues?.Apply(mat);
            sharedValues?.Apply(mat);
            SetKeywords(mat);
            SetBlendMode(mat);
        }

        public void OnAfterMaterialUpgraded(Material mat){
            SetProperties(mat);
            SetKeywords(mat);
            SetBlendMode(mat);
        }

        public override void ValidateMaterial(Material mat) => VariantSetup.Queue(mat, variant => {
            OnAfterMaterialUpgraded(variant);
            SetGrabPass(variant, MGUI.IsMobileBuildTarget());
        });
        #endregion
    }
}
