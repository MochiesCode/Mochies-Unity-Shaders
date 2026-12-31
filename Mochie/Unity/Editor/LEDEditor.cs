using System.Reflection;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace Mochie {

    public class LEDEditor : ShaderGUI, IPostMaterialUpgradeCallback {

        public static FoldoutStates foldouts = new FoldoutStates();
        Toggles toggles = new Toggles(new string[] {
            "Shader Variant",
            "Image",
            "Panel",
            "Specularity",
            "Render Settings"
        }, 2, "LED-Screen-Shader");

        string versionLabel = "v1.6.1";

        // Shader Variant
        MaterialProperty _ShadingModel = null;
        MaterialProperty _TimeSource = null;
        MaterialProperty _BlendMode = null;
        MaterialProperty _FlipbookMode = null;
        MaterialProperty _IsAVProInput = null;

        // Image
        MaterialProperty _MainTex = null;
        MaterialProperty _Flipbook = null;
        MaterialProperty _FPS = null;
        MaterialProperty _Color = null;
        MaterialProperty _UVScroll = null;
        MaterialProperty _SpecGlossMap = null;
        MaterialProperty _Glossiness = null;
        MaterialProperty _MetallicGlossMap = null;
        MaterialProperty _Metallic = null;
        MaterialProperty _EmissionIntensity = null;
        MaterialProperty _LightmapEmissionScale = null;
        MaterialProperty _BoostAmount = null;
        MaterialProperty _BoostThreshold = null;

        // Panel
        MaterialProperty _RGBSubPixelTex = null;
        MaterialProperty _Backlight = null;

        // Specularity
        MaterialProperty _SpecularHighlightsToggle = null;
        MaterialProperty _SpecularHighlightStrength = null;
        MaterialProperty _ReflectionsToggle = null;
        MaterialProperty _ReflectionStrength = null;

        // Render Settings
        MaterialProperty _QueueOffset = null;
        MaterialProperty _Culling = null;
        MaterialProperty _ZWrite = null;

        BindingFlags bindingFlags = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.Static;

        public override void OnMaterialPreviewGUI(MaterialEditor materialEditor, Rect r, GUIStyle background){
            MGUI.DoAsyncPreview(materialEditor, r, background);
        }

        public override void OnMaterialInteractivePreviewGUI(MaterialEditor materialEditor, Rect r, GUIStyle background){
            MGUI.DoAsyncPreview(materialEditor, r, background);
        }

        public override void OnGUI(MaterialEditor materialEditor, MaterialProperty[] props){
            TabMaterialEditor me = new TabMaterialEditor(materialEditor);
            if (!me.isVisible)
                return;

            foreach (var property in GetType().GetFields(bindingFlags)){
                if (property.FieldType == typeof(MaterialProperty))
                    property.SetValue(this, FindProperty(property.Name, props));
            }
            Material mat = (Material)me.target;

            if (!foldouts.ContainsKey(mat))
                foldouts.Add(mat, toggles);

            MGUI.DoHeader("LED SCREEN");

            // Shader Variant
            Foldouts.DoFoldout(foldouts, mat, "Shader Variant", 1, Foldouts.Style.StandardButton);
            if (Foldouts.DoFoldoutButton(MGUI.collapseLabel, 11)) Toggles.CollapseFoldouts(mat, foldouts, 2);
            if (Foldouts.BeginFoldout(foldouts, mat, "Shader Variant")) {
                MGUI.PropertyGroupParent(()=>{
                    MGUI.PropertyGroup(()=>{
                        me.ShaderProperty(_ShadingModel, Tips.ledShadingModelLabel);
                        me.ShaderProperty(_TimeSource, Tips.timeSourceLabel);
                        EditorGUI.BeginChangeCheck();
                        me.ShaderProperty(_BlendMode, Tips.ledBlendModeLabel);
                        if (EditorGUI.EndChangeCheck())
                            _ZWrite.floatValue = _BlendMode.floatValue == 1 ? 0 : 1;
                        me.ShaderProperty(_FlipbookMode, Tips.ledFlipbookModeLabel);
                        if (_FlipbookMode.floatValue == 0)
                            me.ShaderProperty(_IsAVProInput, Tips.avproVideoLabel);
                    });
                });
            }
            Foldouts.EndFoldout();

            // Image
            if (Foldouts.DoFoldout(foldouts, mat, "Image", Foldouts.Style.Standard)) {
                MGUI.PropertyGroupParent(()=>{
                    MGUI.PropertyGroup(()=>{
                        if (_FlipbookMode.floatValue == 0){
                            me.TexturePropertySingleLine(Tips.mainTextureLabel, _MainTex, _Color);
                            if (_MainTex.textureValue){
                                MGUI.TextureSOScroll(me, _MainTex, _UVScroll);
                                MGUI.Space6();
                            }
                        }
                        else {
                            me.TexturePropertySingleLine(Tips.flipbookLabel, _Flipbook, _Color);
                            if (_Flipbook.textureValue){
                                MGUI.TextureSOScroll(me, _MainTex, _UVScroll);
                                MGUI.SpaceN2();
                                me.ShaderProperty(_FPS, Tips.fpsLabel);
                                MGUI.Space6();
                            }
                        }
                        me.TexturePropertySingleLine(Tips.roughnessLabel, _SpecGlossMap, _Glossiness);
                        MGUI.sRGBWarning(_SpecGlossMap);
                        MGUI.TextureSO(me, _SpecGlossMap, _SpecGlossMap.textureValue);
                        me.TexturePropertySingleLine(Tips.ledMetallicLabel, _MetallicGlossMap, _Metallic);
                        MGUI.sRGBWarning(_MetallicGlossMap);
                        MGUI.TextureSO(me, _MetallicGlossMap, _MetallicGlossMap.textureValue);
                    });
                    MGUI.PropertyGroup(()=>{
                        me.LightmapEmissionFlagsProperty(0, true, true);
                        me.ShaderProperty(_EmissionIntensity, Tips.emissionStrengthLabel);
                        me.ShaderProperty(_LightmapEmissionScale, Tips.lightmapEmissionStrengthLabel);
                        me.ShaderProperty(_BoostAmount, Tips.boostMultiplierLabel);
                        me.ShaderProperty(_BoostThreshold, Tips.boostThresholdLabel);
                    });
                });
            }
            Foldouts.EndFoldout();

            // Panel
            if (Foldouts.DoFoldout(foldouts, mat, "Panel", Foldouts.Style.Standard)) {
                MGUI.PropertyGroupParent(()=>{
                    MGUI.PropertyGroup(()=>{
                        me.TexturePropertySingleLine(Tips.rgbMatrixTextureLabel, _RGBSubPixelTex);
                        MGUI.TextureSO(me, _RGBSubPixelTex, _RGBSubPixelTex.textureValue);
                        me.ShaderProperty(_Backlight, Tips.backlitLabel);
                    });
                });
            }
            Foldouts.EndFoldout();

            // Specularity
            if (Foldouts.DoFoldout(foldouts, mat, "Specularity", Foldouts.Style.Standard)) {
                MGUI.PropertyGroupParent(()=>{
                    MGUI.PropertyGroup(()=>{
                        MGUI.ToggleFloat(me, Tips.specularHighlightsLabel, _SpecularHighlightsToggle, _SpecularHighlightStrength);
                        MGUI.ToggleFloat(me, Tips.cubemapReflectionsLabel, _ReflectionsToggle, _ReflectionStrength);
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
                        me.ShaderProperty(_Culling, Tips.cullingLabel);
                        me.ShaderProperty(_ZWrite, Tips.zWriteLabel);
                        me.EnableInstancingField();
                    });
                });
            }
            Foldouts.EndFoldout();

            foreach (Material m in me.targets){
                SetKeywords(m);
                SetBlendMode(m);
            }
            MGUI.Space10();
            MGUI.DoFooter(versionLabel, "LED-Screen-Shader");
        }

        static void SetKeywords(Material mat){
            MGUI.SetKeyword(mat, "_FLIPBOOK_MODE", mat.GetInt("_FlipbookMode") == 1);
            MGUI.SetKeyword(mat, "_SPECGLOSSMAP", mat.GetTexture("_SpecGlossMap"));
            MGUI.SetKeyword(mat, "_METALLICGLOSSMAP", mat.GetTexture("_MetallicGlossMap"));
            MGUI.SetTimeSourceKeywords(mat);
            MGUI.SetKeyword(mat, "_EMISSION", true);
            if (mat.HasProperty("_DFG") && mat.GetTexture("_DFG") == null)
                mat.SetTexture("_DFG", AssetDatabase.LoadAssetAtPath<Texture>(AssetDatabase.GUIDToAssetPath("a10c95bc318a7a444b0ea3229dd64b50")));
        }

        static void SetBlendMode(Material mat){
            bool transparent = mat.GetInt("_BlendMode") == 1;
            mat.SetOverrideTag("RenderType", transparent ? "Transparent" : "Opaque");
            mat.SetInt("_SrcBlend", (int)BlendMode.One);
            mat.SetInt("_DstBlend", (int)(transparent ? BlendMode.OneMinusSrcAlpha : BlendMode.Zero));
            mat.SetInt("_ColorMask", (int)(transparent ? ColorWriteMask.Red | ColorWriteMask.Green | ColorWriteMask.Blue : ColorWriteMask.All));
            MGUI.SetKeyword(mat, "_ALPHAPREMULTIPLY_ON", transparent);
            int queue = (int)(transparent ? RenderQueue.Transparent : RenderQueue.Geometry) + mat.GetInt("_QueueOffset");
            if (mat.renderQueue != queue)
                mat.renderQueue = queue;
        }

        public void OnAfterMaterialUpgraded(Material mat){
            SetKeywords(mat);
            SetBlendMode(mat);
        }

        public override void ValidateMaterial(Material mat) => VariantSetup.Queue(mat, OnAfterMaterialUpgraded);

        public override void AssignNewShaderToMaterial(Material mat, Shader oldShader, Shader newShader){
            bool fromOtherShader = oldShader == null || !oldShader.name.StartsWith("Mochie/LED Screen");
            if (fromOtherShader && mat.HasProperty("_Glossiness"))
                mat.SetFloat("_Glossiness", 1f);
            base.AssignNewShaderToMaterial(mat, oldShader, newShader);
            if (fromOtherShader){
                mat.SetInt("_BlendMode", 0);
                mat.SetInt("_ZWrite", 1);
                mat.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
                if (oldShader == null || oldShader.FindPropertyIndex("_RGBSubPixelTex") < 0)
                    mat.SetTextureScale("_RGBSubPixelTex", new Vector2(1280, 720));
            }
            SetKeywords(mat);
            SetBlendMode(mat);
        }
    }
}
