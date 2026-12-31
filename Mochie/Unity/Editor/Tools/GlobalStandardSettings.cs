using System.Collections.Generic;
using UnityEngine;
using UnityEditor;
using System.Linq;
using UnityEngine.SceneManagement;
using UnityEngine.Rendering;
using System.IO;

namespace Mochie {
    public class GlobalStandardSettings : EditorWindow {
        private static readonly int MaterialDebugModeID = Shader.PropertyToID("_MaterialDebugMode");
        private static readonly int DebugFlagID = Shader.PropertyToID("_DebugFlags");

        enum HueMode {HSV, Oklab}
        enum Tonemapping {None, ACES, AgX, Neutral, GT7}
        enum ToggleOffOn {Off, On}
        enum BakeryMode {None, SH, RNM, MonoSH}
        enum SpecularityShadingModel {Unity_Standard, Google_Filament}
        enum AreaLitOcclusionUVSet {UV0, UV1, UV2, UV3, UV4, LightmapUV}
        enum MaskChannel {Red, Green, Blue, Alpha}
        enum WindMaskingMode {Texture, VertexColor}
        enum WindSymmetry {X, Y, Z, Off}
        enum SrcShaderSelection {Unity_Standard, Filamented, M_Standard, M_Standard_Mobile}
        enum DestShaderSelection {M_Standard, M_Standard_Mobile}
        enum LightVolumeSpecularityMode {Off, Combined, PerLight}
        bool applyToScene = true;
        bool inactive = true;
        Scene listedScene;

        Shader standardShader;
        Shader standardMobileShader;
        Shader filamentShader;

        SrcShaderSelection srcShader = SrcShaderSelection.M_Standard;
        DestShaderSelection destShader = DestShaderSelection.M_Standard_Mobile;

        List<Material> projectMaterials = new List<Material>();
        List<Material> sceneMaterials = new List<Material>();
        List<Material> standardMaterials = new List<Material>();
        List<Material> standardMobileMaterials = new List<Material>();
        List<Material> standardUnityMaterials = new List<Material>();
        List<Material> filamentedMaterials = new List<Material>();

        // Lightmap settings
        BakeryMode dirMode = BakeryMode.None;
        ToggleOffOn bicubicSampling = ToggleOffOn.On;
        ToggleOffOn nonLinearSH = ToggleOffOn.Off;
        ToggleOffOn lightmapSpecular = ToggleOffOn.Off;

        bool applyDirMode = false;
        bool applyBicubicSampling = false;
        bool applyNonLinearSH = false;
        bool applyLightmapSpecular = false;

        // Light Volume settings
        ToggleOffOn lightVolumes = ToggleOffOn.On;
        float lightVolumeStrength = 1f;
        ToggleOffOn additiveLightVolumes = ToggleOffOn.On;
        float additiveLightVolumeStrength = 1f;
        LightVolumeSpecularityMode lightVolumeSpecularity = LightVolumeSpecularityMode.Off;
        float lightVolumeSpecularityStrength = 1f;
        float lightVolumeBias = 0f;

        bool applyLightVolumes = false;
        bool applyLightVolumeStrength = false;
        bool applyAdditiveLightVolumes = false;
        bool applyAdditiveLightVolumeStrength = false;
        bool applyLightVolumeSpecularity = false;
        bool applyLightVolumeSpecularityStrength = false;
        bool applyLightVolumeBias = false;

        // Filtering settings
        HueMode hueMode = HueMode.HSV;
        ToggleOffOn filteringToggle = ToggleOffOn.Off;
        float filteringHue = 0f;
        float filteringSat = 1f;
        float filteringBright = 1f;
        float filteringCont = 1f;
        Tonemapping filteringTonemapping = Tonemapping.None;

        bool applyFilteringToggle = false;
        bool applyHueMode = false;
        bool applyFilteringHue = false;
        bool applyFilteringSat = false;
        bool applyFilteringBright = false;
        bool applyFilteringCont = false;
        bool applyFilteringTonemapping = false;
        
        // Specularity Settings
        SpecularityShadingModel shadingModel = SpecularityShadingModel.Unity_Standard;
        ToggleOffOn reflToggle = ToggleOffOn.On;
        ToggleOffOn specToggle = ToggleOffOn.On;

        bool applyShadingModel = false;
        bool applyReflToggle = false;
        bool applySpecToggle = false;

        ToggleOffOn vertexManipulation = ToggleOffOn.Off;
        Texture vertexMask;
        MaskChannel vertexMaskChannel = MaskChannel.Red;
        Vector3 vertexRotationStatic = Vector3.zero;
        Vector3 vertexRotationAnimated = Vector3.zero;
        Vector3 vertexOffset = Vector3.zero;
        ToggleOffOn windToggle = ToggleOffOn.Off;
        Texture windNoiseTex;
        WindMaskingMode windMaskingMode = WindMaskingMode.Texture;
        WindSymmetry windSymmetry = WindSymmetry.Off;
        int windLayers = 1;
        Vector3 windDirection = Vector3.one;
        float windStrength = 2f;
        float[] windContribution = {1f, 1f, 1f};
        Vector2[] windScale = {new Vector2(0.2f, 0.2f), new Vector2(0.6f, 0.6f), new Vector2(1f, 1f)};
        Vector2[] windSpeed = {new Vector2(0f, 0.35f), new Vector2(0f, 0.7f), new Vector2(0f, 1f)};
        float[] windSmoothness = {1f, 3f, 5f};

        bool applyVertexManipulation = false;
        bool applyVertexMask = false;
        bool applyVertexMaskChannel = false;
        bool applyVertexRotationStatic = false;
        bool applyVertexRotationAnimated = false;
        bool applyVertexOffset = false;
        bool applyWindToggle = false;
        bool applyWindNoiseTex = false;
        bool applyWindMaskingMode = false;
        bool applyWindSymmetry = false;
        bool applyWindLayers = false;
        bool applyWindDirection = false;
        bool applyWindStrength = false;
        bool[] applyWindContribution = new bool[3];
        bool[] applyWindScale = new bool[3];
        bool[] applyWindSpeed = new bool[3];
        bool[] applyWindSmoothness = new bool[3];

        // AreaLit settings
        ToggleOffOn areaLitToggle = ToggleOffOn.Off;
        ToggleOffOn areaLitSpecularOcclusion = ToggleOffOn.Off;
        float areaLitStrength = 1f;
        float areaLitRoughnessMultiplier = 1f;
        Texture lightMesh;
        Texture lightTex0;
        Texture lightTex1;
        Texture lightTex2;
        Texture lightTex3;
        Texture areaLitOcclusion;
        AreaLitOcclusionUVSet areaLitOcclusionUVSet = AreaLitOcclusionUVSet.UV0;

        bool applyAreaLitToggle = false;
        bool applyAreaLitSpecularOcclusion = false;
        bool applyAreaLitStrength = false;
        bool applyAreaLitRoughnessMultiplier = false;
        bool applyLightMesh = false;
        bool applyLightTex0 = false;
        bool applyLightTex1 = false;
        bool applyLightTex2 = false;
        bool applyLightTex3 = false;
        bool applyAreaLitOcclusion = false;
        bool applyAreaLitOcclusionUVSet = false;

        // LTCGI settings
        ToggleOffOn ltcgiToggle = ToggleOffOn.Off;
        float ltcgiStrength = 1f;
        float ltcgiRoughness = 1f;
        ToggleOffOn ltcgiSpecularOcclusion = ToggleOffOn.Off;
        Color ltcgiDiffuseColor = Color.white;
        Color ltcgiSpecularColor = Color.white;

        bool applyLTCGIToggle = false;
        bool applyLTCGIStrength = false;
        bool applyLTCGIRoughness = false;
        bool applyLTCGISpecularOcclusion = false;
        bool applyLTCGIDiffuseColor = false;
        bool applyLTCGISpecularColor = false;

        DebugFlags globalDebugFlags;
        Vector2 scrollPos;

        [MenuItem("Tools/Mochie/Global Standard Settings", priority = 0)]
        static void Init(){
            GlobalStandardSettings window = (GlobalStandardSettings)EditorWindow.GetWindow(typeof(GlobalStandardSettings));
            window.titleContent = new GUIContent("Standard Shader Settings");
            window.minSize = new Vector2(300, 600);
            window.maxSize = new Vector2(300, 800);
            window.Show();
        }

        void Awake(){
            standardShader = Shader.Find("Mochie/Standard");
            standardMobileShader = Shader.Find("Mochie/Standard Mobile");
            RefreshMaterials();
        }

        void OnHierarchyChange(){
            Repaint();
        }

        bool DrawToggleProperty(bool toggleState, System.Action drawControl) {
            EditorGUILayout.BeginHorizontal();
            bool newToggleState = EditorGUILayout.Toggle(toggleState, GUILayout.Width(15));
            float oldLabelWidth = EditorGUIUtility.labelWidth;
            float currentLw = oldLabelWidth > 0 ? oldLabelWidth : (EditorGUIUtility.currentViewWidth > 0 ? EditorGUIUtility.currentViewWidth * 0.4f : 120f);
            EditorGUIUtility.labelWidth = currentLw - 20f;
            EditorGUI.BeginDisabledGroup(!newToggleState);
            drawControl();
            EditorGUI.EndDisabledGroup();
            EditorGUIUtility.labelWidth = oldLabelWidth;
            EditorGUILayout.EndHorizontal();
            return newToggleState;
        }

        Texture DrawTextureField(string label, Texture tex, TextureDimension dimension){
            Texture newTex = (Texture)EditorGUILayout.ObjectField(label, tex, typeof(Texture), true, GUILayout.Height(EditorGUIUtility.singleLineHeight));
            if (newTex != null && newTex.dimension != dimension){
                Debug.LogWarning(label + " only accepts " + (dimension == TextureDimension.Tex2DArray ? "texture arrays" : "2D textures") + ", but " + newTex.name + " is " + newTex.dimension + ".");
                return tex;
            }
            return newTex;
        }

        Vector3 DrawVector3Field(string label, Vector3 value){
            bool wideMode = EditorGUIUtility.wideMode;
            EditorGUIUtility.wideMode = true;
            value = EditorGUILayout.Vector3Field(label, value);
            EditorGUIUtility.wideMode = wideMode;
            return value;
        }

        Vector2 DrawVector2Field(string label, Vector2 value){
            bool wideMode = EditorGUIUtility.wideMode;
            EditorGUIUtility.wideMode = true;
            value = EditorGUILayout.Vector2Field(label, value);
            EditorGUIUtility.wideMode = wideMode;
            return value;
        }

        static bool HasAreaLit(){
            return Shader.Find("AreaLit/Standard") != null;
        }

        static bool HasLTCGI(){
            return Shader.Find("LTCGI/Blur Prefilter") != null;
        }

        void OnGUI(){
            float buttonWidth = MGUI.GetInspectorWidth()-6f;

            if (applyToScene && listedScene != SceneManager.GetActiveScene())
                RefreshMaterials();
            
            EditorGUI.BeginChangeCheck();
            applyToScene = EditorGUILayout.Toggle("Scene Materials Only", applyToScene);
            MGUI.ToggleGroup(!applyToScene);
            inactive = EditorGUILayout.Toggle("Inactive Objects", inactive);
            MGUI.ToggleGroupEnd();
            if (EditorGUI.EndChangeCheck()){
                RefreshMaterials();
            }
            
            string lol = applyToScene ? "material slots in scene" : "materials in project";
            MGUI.DisplayText("Found " + standardMaterials.Count + " Mochie Standard " + lol + "\nFound " + standardMobileMaterials.Count + " Mochie Standard Mobile "+ lol + "\nFound " + standardUnityMaterials.Count + " Unity Standard " + lol);

            if (MGUI.SimpleButton("Refresh Materials List", buttonWidth, 0f)){
                RefreshMaterials();
            }

            if (MGUI.SimpleButton("Restore Default Textures", buttonWidth, 0f)){
                RestoreDefaultTextures();
            }

            EditorGUI.BeginChangeCheck();
            globalDebugFlags = MGUI.EnumDropdown(globalDebugFlags, new GUIContent("Debug View"));
            if (EditorGUI.EndChangeCheck()){
                ApplyDebugView();
            }

            srcShader = (SrcShaderSelection)EditorGUILayout.EnumPopup("Change from:", srcShader);
            destShader = (DestShaderSelection)EditorGUILayout.EnumPopup("To:", destShader);
            if (MGUI.SimpleButton("Swap Shaders", buttonWidth, 0f)){
                if (srcShader == SrcShaderSelection.M_Standard && destShader == DestShaderSelection.M_Standard_Mobile)
                    MigrateFromStandardToMobile();
                else if (srcShader == SrcShaderSelection.M_Standard_Mobile && destShader == DestShaderSelection.M_Standard)
                    MigrateFromMobileToStandard();
                else if (srcShader == SrcShaderSelection.Unity_Standard && destShader == DestShaderSelection.M_Standard)
                    MigrateFromUnityStandardToStandard();
                else if (srcShader == SrcShaderSelection.Unity_Standard && destShader == DestShaderSelection.M_Standard_Mobile)
                    MigrateFromUnityStandardToMobile();
                else if (srcShader == SrcShaderSelection.Filamented && destShader == DestShaderSelection.M_Standard)
                    MigrateFromFilamentedToStandard();
                else if (srcShader == SrcShaderSelection.Filamented && destShader == DestShaderSelection.M_Standard_Mobile)
                    MigrateFromFilamentedToMobile();
            }

            scrollPos = EditorGUILayout.BeginScrollView(scrollPos);

            MGUI.Space8();
            MGUI.BoldLabel("Specularity Settings");
            MGUI.PropertyGroup(()=>{
                applyShadingModel = DrawToggleProperty(applyShadingModel, () => {
                    shadingModel = (SpecularityShadingModel)EditorGUILayout.EnumPopup("Shading Model", shadingModel);
                });
                applySpecToggle = DrawToggleProperty(applySpecToggle, () => {
                    specToggle = (ToggleOffOn)EditorGUILayout.EnumPopup("Specular Highlights", specToggle);
                });
                applyReflToggle = DrawToggleProperty(applyReflToggle, () => {
                    reflToggle = (ToggleOffOn)EditorGUILayout.EnumPopup("Reflections", reflToggle);
                });
            });

            MGUI.Space8();
            EditorGUILayout.LabelField(new GUIContent("Vertex Manipulation Settings", "These settings don't apply to Standard Mobile materials."), EditorStyles.boldLabel);
            MGUI.PropertyGroup(()=>{
                applyVertexManipulation = DrawToggleProperty(applyVertexManipulation, () => {
                    vertexManipulation = (ToggleOffOn)EditorGUILayout.EnumPopup("Enable", vertexManipulation);
                });
                applyVertexMask = DrawToggleProperty(applyVertexMask, () => {
                    vertexMask = DrawTextureField("Mask", vertexMask, TextureDimension.Tex2D);
                });
                applyVertexMaskChannel = DrawToggleProperty(applyVertexMaskChannel, () => {
                    vertexMaskChannel = (MaskChannel)EditorGUILayout.EnumPopup("Mask Channel", vertexMaskChannel);
                });
                applyVertexRotationStatic = DrawToggleProperty(applyVertexRotationStatic, () => {
                    vertexRotationStatic = DrawVector3Field("Static Rotation", vertexRotationStatic);
                });
                applyVertexRotationAnimated = DrawToggleProperty(applyVertexRotationAnimated, () => {
                    vertexRotationAnimated = DrawVector3Field("Animated Rotation", vertexRotationAnimated);
                });
                applyVertexOffset = DrawToggleProperty(applyVertexOffset, () => {
                    vertexOffset = DrawVector3Field("Offset", vertexOffset);
                });
            });
            MGUI.PropertyGroup(()=>{
                applyWindToggle = DrawToggleProperty(applyWindToggle, () => {
                    windToggle = (ToggleOffOn)EditorGUILayout.EnumPopup("Wind", windToggle);
                });
                applyWindNoiseTex = DrawToggleProperty(applyWindNoiseTex, () => {
                    windNoiseTex = DrawTextureField("Noise Texture", windNoiseTex, TextureDimension.Tex2D);
                });
                applyWindMaskingMode = DrawToggleProperty(applyWindMaskingMode, () => {
                    windMaskingMode = (WindMaskingMode)EditorGUILayout.EnumPopup("Masking Mode", windMaskingMode);
                });
                applyWindSymmetry = DrawToggleProperty(applyWindSymmetry, () => {
                    windSymmetry = (WindSymmetry)EditorGUILayout.EnumPopup("Symmetry", windSymmetry);
                });
                applyWindLayers = DrawToggleProperty(applyWindLayers, () => {
                    windLayers = EditorGUILayout.IntSlider("Layers", windLayers, 1, 3);
                });
                applyWindDirection = DrawToggleProperty(applyWindDirection, () => {
                    windDirection = DrawVector3Field("Direction", windDirection);
                });
                applyWindStrength = DrawToggleProperty(applyWindStrength, () => {
                    windStrength = EditorGUILayout.FloatField("Global Strength", windStrength);
                });
            });
            for (int i = 0; i < 3; i++){
                int layer = i;
                MGUI.PropertyGroup(()=>{
                    MGUI.BoldLabel("Wind Layer " + (layer + 1));
                    applyWindContribution[layer] = DrawToggleProperty(applyWindContribution[layer], () => {
                        windContribution[layer] = EditorGUILayout.FloatField("Strength", windContribution[layer]);
                    });
                    applyWindScale[layer] = DrawToggleProperty(applyWindScale[layer], () => {
                        windScale[layer] = DrawVector2Field("Scale", windScale[layer]);
                    });
                    applyWindSpeed[layer] = DrawToggleProperty(applyWindSpeed[layer], () => {
                        windSpeed[layer] = DrawVector2Field("Speed", windSpeed[layer]);
                    });
                    applyWindSmoothness[layer] = DrawToggleProperty(applyWindSmoothness[layer], () => {
                        windSmoothness[layer] = EditorGUILayout.Slider("Smoothness", windSmoothness[layer], 0f, 8f);
                    });
                });
            }

            MGUI.Space8();
            MGUI.BoldLabel("Filtering Settings");
            MGUI.PropertyGroup(()=>{
                applyFilteringToggle = DrawToggleProperty(applyFilteringToggle, () => {
                    filteringToggle = (ToggleOffOn)EditorGUILayout.EnumPopup("Enable", filteringToggle);
                });
                applyHueMode = DrawToggleProperty(applyHueMode, () => {
                    hueMode = (HueMode)EditorGUILayout.EnumPopup("Hue Mode", hueMode);
                });
                applyFilteringHue = DrawToggleProperty(applyFilteringHue, () => {
                    filteringHue = EditorGUILayout.Slider("Hue", filteringHue, 0f, 1f);
                });
                applyFilteringSat = DrawToggleProperty(applyFilteringSat, () => {
                    filteringSat = EditorGUILayout.FloatField("Saturation", filteringSat);
                });
                applyFilteringBright = DrawToggleProperty(applyFilteringBright, () => {
                    filteringBright = EditorGUILayout.FloatField("Brightness", filteringBright);
                });
                applyFilteringCont = DrawToggleProperty(applyFilteringCont, () => {
                    filteringCont = EditorGUILayout.FloatField("Contrast", filteringCont);
                });
                applyFilteringTonemapping = DrawToggleProperty(applyFilteringTonemapping, () => {
                    filteringTonemapping = (Tonemapping)EditorGUILayout.EnumPopup("Tonemapping", filteringTonemapping);
                });
            });

            MGUI.Space8();
            MGUI.BoldLabel("Lightmapping Settings");
            MGUI.PropertyGroup(()=>{
                applyDirMode = DrawToggleProperty(applyDirMode, () => {
                    dirMode = (BakeryMode)EditorGUILayout.EnumPopup("Directional Mode", dirMode);
                });
                applyLightmapSpecular = DrawToggleProperty(applyLightmapSpecular, () => {
                    lightmapSpecular = (ToggleOffOn)EditorGUILayout.EnumPopup("Lightmap Specular", lightmapSpecular);
                });
                applyBicubicSampling = DrawToggleProperty(applyBicubicSampling, () => {
                    bicubicSampling = (ToggleOffOn)EditorGUILayout.EnumPopup("Bicubic Sampling", bicubicSampling);
                });
                applyNonLinearSH = DrawToggleProperty(applyNonLinearSH, () => {
                    nonLinearSH = (ToggleOffOn)EditorGUILayout.EnumPopup("Nonlinear SH", nonLinearSH);
                });
            });

            MGUI.Space8();
            MGUI.BoldLabel("Light Volume Settings");
            MGUI.PropertyGroup(()=>{
                applyLightVolumes = DrawToggleProperty(applyLightVolumes, () => {
                    lightVolumes = (ToggleOffOn)EditorGUILayout.EnumPopup("Enable", lightVolumes);
                });
                applyLightVolumeStrength = DrawToggleProperty(applyLightVolumeStrength, () => {
                    lightVolumeStrength = EditorGUILayout.Slider("Strength", lightVolumeStrength, 0f, 1f);
                });
                applyAdditiveLightVolumes = DrawToggleProperty(applyAdditiveLightVolumes, () => {
                    additiveLightVolumes = (ToggleOffOn)EditorGUILayout.EnumPopup("Additive Volumes", additiveLightVolumes);
                });
                applyAdditiveLightVolumeStrength = DrawToggleProperty(applyAdditiveLightVolumeStrength, () => {
                    additiveLightVolumeStrength = EditorGUILayout.FloatField("Additive Strength", additiveLightVolumeStrength);
                });
                applyLightVolumeSpecularity = DrawToggleProperty(applyLightVolumeSpecularity, () => {
                    lightVolumeSpecularity = (LightVolumeSpecularityMode)EditorGUILayout.EnumPopup("Specular Highlights", lightVolumeSpecularity);
                });
                applyLightVolumeSpecularityStrength = DrawToggleProperty(applyLightVolumeSpecularityStrength, () => {
                    lightVolumeSpecularityStrength = EditorGUILayout.FloatField("Specular Strength", lightVolumeSpecularityStrength);
                });
                applyLightVolumeBias = DrawToggleProperty(applyLightVolumeBias, () => {
                    lightVolumeBias = EditorGUILayout.FloatField("Bias", lightVolumeBias);
                });
            });

            if (HasAreaLit()){
                MGUI.Space8();
                MGUI.BoldLabel("AreaLit Settings");
                MGUI.PropertyGroup(()=>{
                    applyAreaLitToggle = DrawToggleProperty(applyAreaLitToggle, () => {
                        areaLitToggle = (ToggleOffOn)EditorGUILayout.EnumPopup("Enable", areaLitToggle);
                    });
                    applyAreaLitStrength = DrawToggleProperty(applyAreaLitStrength, () => {
                        areaLitStrength = EditorGUILayout.FloatField("Strength", areaLitStrength);
                    });
                    applyAreaLitRoughnessMultiplier = DrawToggleProperty(applyAreaLitRoughnessMultiplier, () => {
                        areaLitRoughnessMultiplier = EditorGUILayout.FloatField("Roughness Multiplier", areaLitRoughnessMultiplier);
                    });
                    applyAreaLitSpecularOcclusion = DrawToggleProperty(applyAreaLitSpecularOcclusion, () => {
                        areaLitSpecularOcclusion = (ToggleOffOn)EditorGUILayout.EnumPopup("Specular Occlusion", areaLitSpecularOcclusion);
                    });
                    applyLightMesh = DrawToggleProperty(applyLightMesh, () => {
                        lightMesh = DrawTextureField("Light Mesh", lightMesh, TextureDimension.Tex2D);
                    });
                    applyLightTex0 = DrawToggleProperty(applyLightTex0, () => {
                        lightTex0 = DrawTextureField("Light Texture 0", lightTex0, TextureDimension.Tex2D);
                    });
                    applyLightTex1 = DrawToggleProperty(applyLightTex1, () => {
                        lightTex1 = DrawTextureField("Light Texture 1", lightTex1, TextureDimension.Tex2D);
                    });
                    applyLightTex2 = DrawToggleProperty(applyLightTex2, () => {
                        lightTex2 = DrawTextureField("Light Texture 2", lightTex2, TextureDimension.Tex2D);
                    });
                    applyLightTex3 = DrawToggleProperty(applyLightTex3, () => {
                        lightTex3 = DrawTextureField("Light Texture 3", lightTex3, TextureDimension.Tex2DArray);
                    });
                    applyAreaLitOcclusion = DrawToggleProperty(applyAreaLitOcclusion, () => {
                        areaLitOcclusion = DrawTextureField("Occlusion", areaLitOcclusion, TextureDimension.Tex2D);
                    });
                    applyAreaLitOcclusionUVSet = DrawToggleProperty(applyAreaLitOcclusionUVSet, () => {
                        areaLitOcclusionUVSet = (AreaLitOcclusionUVSet)EditorGUILayout.EnumPopup("Occlusion UV Set", areaLitOcclusionUVSet);
                    });
                });
            }

            if (HasLTCGI()){
                MGUI.Space8();
                MGUI.BoldLabel("LTCGI Settings");
                MGUI.PropertyGroup(()=>{
                    applyLTCGIToggle = DrawToggleProperty(applyLTCGIToggle, () => {
                        ltcgiToggle = (ToggleOffOn)EditorGUILayout.EnumPopup("Enable", ltcgiToggle);
                    });
                    applyLTCGIStrength = DrawToggleProperty(applyLTCGIStrength, () => {
                        ltcgiStrength = EditorGUILayout.FloatField("Strength", ltcgiStrength);
                    });
                    applyLTCGIRoughness = DrawToggleProperty(applyLTCGIRoughness, () => {
                        ltcgiRoughness = EditorGUILayout.FloatField("Roughness Multiplier", ltcgiRoughness);
                    });
                    applyLTCGISpecularOcclusion = DrawToggleProperty(applyLTCGISpecularOcclusion, () => {
                        ltcgiSpecularOcclusion = (ToggleOffOn)EditorGUILayout.EnumPopup("Specular Occlusion", ltcgiSpecularOcclusion);
                    });
                    applyLTCGIDiffuseColor = DrawToggleProperty(applyLTCGIDiffuseColor, () => {
                        ltcgiDiffuseColor = EditorGUILayout.ColorField("Diffuse Color", ltcgiDiffuseColor);
                    });
                    applyLTCGISpecularColor = DrawToggleProperty(applyLTCGISpecularColor, () => {
                        ltcgiSpecularColor = EditorGUILayout.ColorField("Specular Color", ltcgiSpecularColor);
                    });
                });
            }
            EditorGUILayout.EndScrollView();

            MGUI.Space4();
            Rect applyBtnRect = EditorGUILayout.GetControlRect(false, 36f);
            applyBtnRect.width = buttonWidth;
            if (GUI.Button(applyBtnRect, "Apply Changes")){
                ApplyAllSettings();
            }
            MGUI.Space6();
        }

        void ApplyAllSettings(){
            List<Material> materials = new List<Material>();
            materials.AddRange(standardMaterials);
            materials.AddRange(standardMobileMaterials);
            materials = materials.Where(m => m != null).Distinct().ToList();

            if (materials.Count > 0)
                Undo.RecordObjects(materials.ToArray(), "Apply Standard Shader Settings");

            bool hasAreaLit = HasAreaLit();
            bool hasLTCGI = HasLTCGI();
            foreach (Material m in materials){
                // Specular Settings
                if (applyShadingModel)
                    m.SetInt("_ShadingModel", (int)shadingModel);
                if (applySpecToggle){
                    m.SetInt("_SpecularHighlightsToggle", (int)specToggle);
                    MGUI.SetKeyword(m, "_SPECULAR_HIGHLIGHTS_ON", (int)specToggle == 1);
                }
                if (applyReflToggle){
                    m.SetInt("_ReflectionsToggle", (int)reflToggle);
                    MGUI.SetKeyword(m, "_REFLECTIONS_ON", (int)reflToggle == 1 || m.GetInt("_MirrorReflectionsToggle") == 1);
                }

                // Vertex Manipulation Settings
                if (m.shader.name == "Mochie/Standard"){
                    if (applyVertexManipulation){
                        m.SetInt("_VertexManipulationToggle", (int)vertexManipulation);
                        MGUI.SetKeyword(m, "_VERTEX_MANIPULATION_ON", (int)vertexManipulation == 1);
                    }
                    if (applyVertexMask)
                        m.SetTexture("_VertexMask", vertexMask);
                    if (applyVertexMaskChannel)
                        m.SetInt("_VertexMaskChannel", (int)vertexMaskChannel);
                    if (applyVertexRotationStatic)
                        m.SetVector("_VertexRotationStatic", vertexRotationStatic);
                    if (applyVertexRotationAnimated)
                        m.SetVector("_VertexRotationAnimated", vertexRotationAnimated);
                    if (applyVertexOffset)
                        m.SetVector("_VertexOffset", vertexOffset);
                    if (applyWindToggle)
                        m.SetInt("_WindToggle", (int)windToggle);
                    if (applyWindNoiseTex)
                        m.SetTexture("_WindNoiseTex", windNoiseTex);
                    if (applyWindMaskingMode)
                        m.SetInt("_WindMaskingMode", (int)windMaskingMode);
                    if (applyWindSymmetry)
                        m.SetInt("_WindSymmetry", (int)windSymmetry);
                    if (applyWindLayers)
                        m.SetFloat("_WindLayers", windLayers);
                    if (applyWindDirection)
                        m.SetVector("_WindDirection", windDirection);
                    if (applyWindStrength)
                        m.SetFloat("_WindStrength", windStrength);
                    for (int i = 0; i < 3; i++){
                        if (applyWindContribution[i])
                            m.SetFloat("_WindContribution" + i, windContribution[i]);
                        if (applyWindScale[i])
                            m.SetVector("_WindScale" + i, windScale[i]);
                        if (applyWindSpeed[i])
                            m.SetVector("_WindSpeed" + i, windSpeed[i]);
                        if (applyWindSmoothness[i])
                            m.SetFloat("_WindSmoothness" + i, windSmoothness[i]);
                    }
                }

                // Filtering Settings
                if (applyFilteringToggle){
                    m.SetInt("_Filtering", (int)filteringToggle);
                    MGUI.SetKeyword(m, "_FILTERING_ON", (int)filteringToggle == 1);
                }
                if (applyHueMode)
                    m.SetFloat("_HueMode", (int)hueMode);
                if (applyFilteringHue)
                    m.SetFloat("_HuePost", filteringHue);
                if (applyFilteringSat)
                    m.SetFloat("_SaturationPost", filteringSat);
                if (applyFilteringBright)
                    m.SetFloat("_BrightnessPost", filteringBright);
                if (applyFilteringCont)
                    m.SetFloat("_ContrastPost", filteringCont);
                if (applyFilteringTonemapping)
                    m.SetInt("_Tonemapping", (int)filteringTonemapping);

                // Bakery Settings
                if (applyDirMode){
                    m.SetInt("_BakeryMode", (int)dirMode);
                    MGUI.SetKeyword(m, "BAKERY_SH", dirMode == BakeryMode.SH);
                    MGUI.SetKeyword(m, "BAKERY_RNM", dirMode == BakeryMode.RNM);
                    MGUI.SetKeyword(m, "BAKERY_MONOSH", dirMode == BakeryMode.MonoSH);
                }
                if (applyLightmapSpecular){
                    m.SetInt("_BAKERY_LMSPEC", (int)lightmapSpecular);
                    MGUI.SetKeyword(m, "BAKERY_LMSPEC", (int)lightmapSpecular == 1);
                }
                if (applyBicubicSampling){
                    m.SetInt("_BicubicSampling", (int)bicubicSampling);
                    MGUI.SetKeyword(m, "_BICUBIC_SAMPLING_ON", (int)bicubicSampling == 1);
                }
                if (applyNonLinearSH){
                    m.SetInt("_BAKERY_SHNONLINEAR", (int)nonLinearSH);
                    MGUI.SetKeyword(m, "BAKERY_SHNONLINEAR", (int)nonLinearSH == 1);
                }

                // Light Volume Settings
                if (applyLightVolumes){
                    m.SetInt("_LightVolumesToggle", (int)lightVolumes);
                    MGUI.SetKeyword(m, "_LIGHTVOLUMES_ON", (int)lightVolumes == 1);
                }
                if (applyLightVolumeStrength)
                    m.SetFloat("_LightVolumeStrength", lightVolumeStrength);
                if (applyAdditiveLightVolumes)
                    m.SetInt("_AdditiveLightVolumesToggle", (int)additiveLightVolumes);
                if (applyAdditiveLightVolumeStrength)
                    m.SetFloat("_AdditiveLightVolumeStrength", additiveLightVolumeStrength);
                if (applyLightVolumeSpecularity)
                    m.SetInt("_LightVolumeSpecularity", (int)lightVolumeSpecularity);
                if (applyLightVolumeSpecularityStrength)
                    m.SetFloat("_LightVolumeSpecularityStrength", lightVolumeSpecularityStrength);
                if (applyLightVolumeBias)
                    m.SetFloat("_LightVolumeBias", lightVolumeBias);
                if (applyLightVolumes || applyLightVolumeSpecularity)
                    MGUI.SetKeyword(m, "_LIGHTVOLUMES_PERLIGHT_ON", m.GetInt("_LightVolumesToggle") == 1 && m.GetInt("_LightVolumeSpecularity") == 2);

                // AreaLit Settings
                if (hasAreaLit){
                    if (applyAreaLitToggle){
                        m.SetInt("_AreaLitToggle", (int)areaLitToggle);
                        MGUI.SetKeyword(m, "_AREALIT_ON", (int)areaLitToggle == 1);
                        MGUI.SetKeyword(m, "_OPAQUELIGHTS_OFF", (int)areaLitToggle == 1 && m.GetInt("_OpaqueLights") == 0);
                    }
                    if (applyAreaLitStrength)
                        m.SetFloat("_AreaLitStrength", areaLitStrength);
                    if (applyAreaLitRoughnessMultiplier)
                        m.SetFloat("_AreaLitRoughnessMultiplier", areaLitRoughnessMultiplier);
                    if (applyAreaLitSpecularOcclusion)
                        m.SetInt("_AreaLitSpecularOcclusion", (int)areaLitSpecularOcclusion);
                    if (applyLightMesh)
                        m.SetTexture("_LightMesh", lightMesh);
                    if (applyLightTex0)
                        m.SetTexture("_LightTex0", lightTex0);
                    if (applyLightTex1)
                        m.SetTexture("_LightTex1", lightTex1);
                    if (applyLightTex2)
                        m.SetTexture("_LightTex2", lightTex2);
                    if (applyLightTex3)
                        m.SetTexture("_LightTex3", lightTex3);
                    if (applyAreaLitOcclusion)
                        m.SetTexture("_AreaLitOcclusion", areaLitOcclusion);
                    if (applyAreaLitOcclusionUVSet)
                        m.SetInt("_AreaLitOcclusionUVSet", (int)areaLitOcclusionUVSet);
                }

                // LTCGI Settings
                if (hasLTCGI){
                    if (applyLTCGIToggle){
                        m.SetInt("_LTCGI", (int)ltcgiToggle);
                        MGUI.SetKeyword(m, "LTCGI", (int)ltcgiToggle == 1);
                    }
                    if (applyLTCGIStrength)
                        m.SetFloat("_LTCGIStrength", ltcgiStrength);
                    if (applyLTCGIRoughness)
                        m.SetFloat("_LTCGIRoughness", ltcgiRoughness);
                    if (applyLTCGISpecularOcclusion)
                        m.SetInt("_LTCGISpecularOcclusion", (int)ltcgiSpecularOcclusion);
                    if (applyLTCGIDiffuseColor)
                        m.SetColor("_LTCGI_DiffuseColor", ltcgiDiffuseColor);
                    if (applyLTCGISpecularColor)
                        m.SetColor("_LTCGI_SpecularColor", ltcgiSpecularColor);
                }
            }
        }

        void SwapShader(Material m, Shader newShader){
            if (m == null || newShader == null || m.shader == newShader)
                return;
            MaterialEditor editor = null;
            try {
                editor = Editor.CreateEditor(m) as MaterialEditor;
                if (editor != null)
                    editor.SetShader(newShader, false);
                else
                    m.shader = newShader;
            }
            finally {
                if (editor != null)
                    DestroyImmediate(editor);
            }
            EditorUtility.SetDirty(m);
        }

        void MigrateFromStandardToMobile(){
            if (standardMaterials != null && standardMaterials.Count > 0){
                Undo.RecordObjects(standardMaterials.ToArray(), "Swap Shaders");
                foreach(Material m in standardMaterials){
                    SwapShader(m, standardMobileShader);
                }
            }
            RefreshMaterials();
        }

        void MigrateFromMobileToStandard(){
            if (standardMobileMaterials != null && standardMobileMaterials.Count > 0){
                Undo.RecordObjects(standardMobileMaterials.ToArray(), "Swap Shaders");
                foreach(Material m in standardMobileMaterials){
                    SwapShader(m, standardShader);
                }
            }
            RefreshMaterials();
        }

        void MigrateFromUnityStandardToStandard(){
            if (standardUnityMaterials != null && standardUnityMaterials.Count > 0){
                Undo.RecordObjects(standardUnityMaterials.ToArray(), "Swap Shaders");
                foreach (Material m in standardUnityMaterials){
                    SwapShader(m, standardShader);
                }
            }
            RefreshMaterials();
        }

        void MigrateFromUnityStandardToMobile(){
            if (standardUnityMaterials != null && standardUnityMaterials.Count > 0){
                Undo.RecordObjects(standardUnityMaterials.ToArray(), "Swap Shaders");
                foreach (Material m in standardUnityMaterials){
                    SwapShader(m, standardMobileShader);
                }
            }
            RefreshMaterials();
        }

        void MigrateFromFilamentedToStandard(){
            if (filamentedMaterials != null && filamentedMaterials.Count > 0){
                Undo.RecordObjects(filamentedMaterials.ToArray(), "Swap Shaders");
                foreach (Material m in filamentedMaterials){
                    SwapShader(m, standardShader);
                }
            }
            RefreshMaterials();
        }

        void MigrateFromFilamentedToMobile(){
            if (filamentedMaterials != null && filamentedMaterials.Count > 0){
                Undo.RecordObjects(filamentedMaterials.ToArray(), "Swap Shaders");
                foreach (Material m in filamentedMaterials){
                    SwapShader(m, standardMobileShader);
                }
            }
            RefreshMaterials();
        }

        void ApplyDebugView(){
            List<Material> materials = new List<Material>();
            materials.AddRange(standardMaterials);
            materials.AddRange(standardMobileMaterials);
            materials = materials.Where(m => m != null).Distinct().ToList();
            if (materials.Count > 0)
                Undo.RecordObjects(materials.ToArray(), "Apply Debug View");
            foreach (Material m in materials){
                HandleDebugView(m);
            }
        }

        void RestoreDefaultTextures(){
            List<Material> materials = new List<Material>();
            materials.AddRange(standardMaterials);
            materials.AddRange(standardMobileMaterials);
            materials = materials.Where(m => m != null).Distinct().ToList();
            if (materials.Count > 0)
                Undo.RecordObjects(materials.ToArray(), "Restore Default Textures");
            string texFolder = "Packages/com.mochie.shaders/Unity/Textures/";
            Texture dfgTex = AssetDatabase.LoadAssetAtPath(texFolder + "dfg-multiscatter.exr", typeof(Texture)) as Texture;
            Texture defaultTex = AssetDatabase.LoadAssetAtPath(texFolder + "White Swatch (Primary).png", typeof(Texture)) as Texture;
            Texture defaultDetailTex = AssetDatabase.LoadAssetAtPath(texFolder + "White Swatch (Detail).png", typeof(Texture)) as Texture;
            Texture ssrNoiseTex = AssetDatabase.LoadAssetAtPath(texFolder + "SSR Noise.png", typeof(Texture)) as Texture;
            foreach (Material m in materials){
                m.SetTexture("_DefaultSampler", defaultTex);
                m.SetTexture("_DefaultDetailSampler", defaultDetailTex);
                StandardEditor.SetMirrorWrap(m);
                m.SetTexture("_DFG", dfgTex);
                m.SetTexture("_RainSheet", null);
                m.SetTexture("_DropletMask", null);
                StandardEditor.SetRainTextures(m);
                m.SetTexture("_NoiseTexSSR", ssrNoiseTex);
            }
        }

        void RefreshMaterials(){
            ClearLists();
            if (applyToScene)
                PopulateSceneMaterials();
            else
                PopulateProjectMaterials();
            FilterMaterials();
        }

        void ClearLists(){
            projectMaterials.Clear();
            sceneMaterials.Clear();
            standardMaterials.Clear();
            filamentedMaterials.Clear();
            standardMobileMaterials.Clear();
            standardUnityMaterials.Clear();
        }

        void PopulateSceneMaterials(){
            listedScene = SceneManager.GetActiveScene();
            sceneMaterials = listedScene.GetRootGameObjects()
                .SelectMany(g => g.GetComponentsInChildren<Renderer>(inactive)).ToList()
                .SelectMany(r => r.sharedMaterials).ToList();
        }

        void PopulateProjectMaterials(){
            projectMaterials = FindAssetsByType<Material>();
        }

        void FilterMaterials(){
            List<Material> matsToFilter = applyToScene ? sceneMaterials : projectMaterials;
            foreach (Material m in matsToFilter){
                if (m != null && m.shader != null && m.shader.name != null){
                    string shaderName = m.shader.name;
                    if (shaderName == "Mochie/Standard"){
                        standardMaterials.Add(m);
                    }
                    else if (shaderName == "Mochie/Standard Mobile"){
                        standardMobileMaterials.Add(m);
                    }
                    else if (shaderName == "Standard" || shaderName == "Standard (Specular setup)" || shaderName == "Autodesk Interactive"){
                        standardUnityMaterials.Add(m);
                    }
                    else if (shaderName == "Silent/Filamented"){
                        filamentedMaterials.Add(m);
                    }
                }
            }
        }

        static List<T> FindAssetsByType<T>() where T : UnityEngine.Object {
            List<T> assets = new List<T>();
            string[] guids = AssetDatabase.FindAssets(string.Format("t:{0}", typeof (T).ToString().Replace("UnityEngine.", "")));
            for (int i = 0; i < guids.Length; i++){
                string assetPath = AssetDatabase.GUIDToAssetPath(guids[i]);
                T asset = AssetDatabase.LoadAssetAtPath<T>(assetPath);
                if (asset != null){
                    assets.Add(asset);
                }
            }
            return assets;
        }

        void HandleDebugView(Material m){
            bool debugOn = globalDebugFlags != Mochie.DebugFlags.None;
            m.SetFloat(MaterialDebugModeID, debugOn ? 1 : 0);
            m.SetInteger(DebugFlagID, (int)globalDebugFlags);
            MGUI.SetKeyword(m, "_MATERIAL_DEBUG_ON", debugOn);
        }
    }
}
