using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace Mochie {

    // Water's inspector (WaterGUI), plus the settings that follow from others
    public class WaterEditor : ShaderGUI, IPostMaterialUpgradeCallback, IBuildTargetSyncCallback {

        readonly WaterGUI gui = new WaterGUI();

        public override void OnGUI(MaterialEditor editor, MaterialProperty[] props){
            gui.OnGUI(editor, props);
            foreach (Object target in editor.targets){
                if (target is Material mat)
                    WaterSettings.Sync(mat);
            }
        }

        public override void OnMaterialPreviewGUI(MaterialEditor materialEditor, Rect r, GUIStyle background){
            MGUI.DoAsyncPreview(materialEditor, r, background);
        }

        public override void OnMaterialInteractivePreviewGUI(MaterialEditor materialEditor, Rect r, GUIStyle background){
            MGUI.DoAsyncPreview(materialEditor, r, background);
        }

        public override void OnClosed(Material mat){
            base.OnClosed(mat);
            mat.SetShaderPassEnabled("ShadowCaster", true);
            mat.SetShaderPassEnabled("Always", true);
        }

        public override void AssignNewShaderToMaterial(Material mat, Shader oldShader, Shader newShader){
            base.AssignNewShaderToMaterial(mat, oldShader, newShader);
            WaterGUI.Setup(mat);
            WaterSettings.Sync(mat);
        }

        // An upgraded material takes its keywords, passes and stencil from its settings
        public void OnAfterMaterialUpgraded(Material mat){
            WaterGUI.Setup(mat);
            WaterGUI.SetTextures(mat);
            WaterSettings.Sync(mat);
        }

        static void ApplySettings(Material mat){
            WaterGUI.SetBlendMode(mat, false);
            WaterGUI.SetKeywords(mat);
            WaterSettings.Sync(mat);
        }

        public override void ValidateMaterial(Material mat) => VariantSetup.Queue(mat, ApplySettings);

        public void SyncToBuildTarget(Material mat, bool mobile){
            if (WaterMobile.Swap(mat, mobile))
                ApplySettings(mat);
            else if (WaterMobile.IsMobile(mat))
                WaterGUI.SetMobileKeywords(mat);
        }

        // The 2.0-beta.18 upgrade steps: puts back the flow map that Water Pro's shoreline bake swapped in for the
        // material's own, which it kept in the bake's import settings
        internal static void RestoreShorelineFlowMap(Material mat){
            const string tag = "MochieWaterShorelineFlow:";
            Texture flowMap = mat.HasProperty("_FlowMap") ? mat.GetTexture("_FlowMap") : null;
            AssetImporter importer = flowMap != null ? AssetImporter.GetAtPath(AssetDatabase.GetAssetPath(flowMap)) : null;
            if (importer == null || !importer.userData.StartsWith(tag, System.StringComparison.Ordinal))
                return;
            string[] parts = importer.userData.Substring(tag.Length).Split('|');
            if (parts.Length < 5)
                return;
            float.TryParse(parts[2], System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out float scaleX);
            float.TryParse(parts[3], System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out float scaleY);
            mat.SetTexture("_FlowMap", parts[1] != "" ? AssetDatabase.LoadAssetAtPath<Texture>(AssetDatabase.GUIDToAssetPath(parts[1])) : null);
            mat.SetVector("_FlowMapScale", new Vector4(scaleX, scaleY, 0, 0));
            if (parts[4] != "1"){
                mat.SetInt("_FlowToggle", 0);
                mat.DisableKeyword("_FLOW_ON");
            }
        }
    }

    // Water materials use Water Mobile while the build target is Android or iOS, and go back to their own shader for
    // PC. Water Mobile picked by hand has no PC shader to go back to, so it stays
    public static class WaterMobile {

        public const string ShaderName = "Mochie/Water Mobile";
        const string PCShaderTag = "MochieWaterPCShader";

        public static bool IsMobile(Material mat) => mat != null && mat.shader != null && mat.shader.name == ShaderName;

        public static bool Swap(Material mat, bool mobile){
            if (mat.parent != null)
                return false;
            bool isMobile = IsMobile(mat);
            string pcShader = mat.GetTag(PCShaderTag, false, "");
            Shader shader;
            if (mobile && !isMobile){
                shader = Shader.Find(ShaderName);
                if (shader == null)
                    return false;
                mat.SetOverrideTag(PCShaderTag, mat.shader.name);
            }
            else if (!mobile && isMobile && pcShader != ""){
                shader = Shader.Find(pcShader);
                if (shader == null)
                    return false;
                mat.SetOverrideTag(PCShaderTag, "");
            }
            else return false;
            // Changing the shader fills empty texture slots with its default textures, so every slot goes back as it was
            var textures = new SerializedObject(mat).FindProperty("m_SavedProperties.m_TexEnvs");
            var saved = new Dictionary<string, Texture>();
            for (int t = 0; t < textures.arraySize; t++){
                var entry = textures.GetArrayElementAtIndex(t);
                saved[entry.FindPropertyRelative("first").stringValue] = entry.FindPropertyRelative("second.m_Texture").objectReferenceValue as Texture;
            }
            int zWrite = mat.GetInt("_ZWrite");
            mat.shader = shader;
            foreach (var texture in saved){
                if (mat.HasProperty(texture.Key) && mat.GetTexture(texture.Key) != texture.Value)
                    mat.SetTexture(texture.Key, texture.Value);
            }
            mat.SetInt("_ZWrite", zWrite);
            return true;
        }
    }

    public static class WaterSettings {

        // The waterline is bit 128 and bit 32 marks where the surface is nearest. The water keeps both bits of 170 for itself
        public const int WaterlineStencil = 170;
        const int WaterlineBit = 128, NearestBit = 32;
        const int SurfaceStencilMask = 255 & ~WaterlineStencil;
        const string AirlightTableGuid = "3a7a805c7ee4ba447a19dcdca19001f8";

        // With the waterline on, the surface draws its top where the near plane is above the water and its underside where it's
        // below, and keeps off the waterline bits. The underwater pass leaves the pixels where the surface is nearest to it
        public static void Sync(Material mat){
            if (!mat.HasProperty("_StencilWaterRef"))
                return;
            // Underwater is one of the depth effects
            bool underwater = mat.GetInt("_UnderwaterToggle") == 1 && (!mat.HasProperty("_DepthEffectsToggle") || mat.GetInt("_DepthEffectsToggle") == 1);
            bool waterline = underwater;
            int stencilRef = mat.GetInt("_StencilRef");
            SetInt(mat, "_StencilWaterRef", waterline ? (stencilRef & SurfaceStencilMask) | WaterlineBit : stencilRef);
            SetInt(mat, "_StencilCompFront", (int)(waterline ? CompareFunction.NotEqual : CompareFunction.Always));
            SetInt(mat, "_StencilCompBack", (int)(waterline ? CompareFunction.Equal : CompareFunction.Always));
            SetInt(mat, "_StencilWriteMask", waterline ? SurfaceStencilMask : 255);
            SetInt(mat, "_WaterlineStencilComp", (int)CompareFunction.Equal);
            SetInt(mat, "_UnderwaterStencilRef", WaterlineBit);
            SetInt(mat, "_UnderwaterStencilMask", WaterlineBit | NearestBit);
            // The depth of field's grab, a full-screen copy every frame, is the only Always pass
            bool grab = underwater && UsesUnderwaterGrab(mat);
            if (mat.GetShaderPassEnabled("Always") != grab)
                mat.SetShaderPassEnabled("Always", grab);
            // Without its water map the water reads neither its sky view nor its sun casters
            if (mat.HasProperty("_WaterMap") && mat.GetTexture("_WaterMap") == null && mat.GetVector("_WaterMapUV").x != 0){
                mat.SetVector("_WaterMapUV", Vector4.zero);
                mat.SetVector("_WaterSunMapDir", Vector4.zero);
            }
            if (mat.HasProperty("_WaterMapMoments") && mat.GetTexture("_WaterMapMoments") == null && mat.GetVector("_WaterMapMomentsInfo").x != 0)
                mat.SetVector("_WaterMapMomentsInfo", Vector4.zero);
            if (mat.HasProperty("_WaterMapShoreFix") && mat.GetTexture("_WaterMapShoreFix") == null && mat.GetVector("_WaterMapShoreFixUV").x != 0)
                mat.SetVector("_WaterMapShoreFixUV", Vector4.zero);
            if (mat.HasProperty("_WaterMapHeights") && mat.GetTexture("_WaterMapHeights") == null && mat.GetVector("_WaterMapHeightsUV").x != 0)
                mat.SetVector("_WaterMapHeightsUV", Vector4.zero);
            if (mat.HasProperty("_WaterAirlightTable") && mat.GetTexture("_WaterAirlightTable") == null)
                mat.SetTexture("_WaterAirlightTable", AssetDatabase.LoadAssetAtPath<Texture>(AssetDatabase.GUIDToAssetPath(AirlightTableGuid)));
            // The included foam textures carry their strands' cores in their alpha, so the water reads them there instead of
            // reading the texture again
            SetFoamCore(mat, "_FoamTex", "_FoamTexCore");
            SetFoamCore(mat, "_FoamTex2", "_FoamTex2Core");
            syncShore?.Invoke(mat);
            WaterAreaField.Sync(mat);
        }

        // Mochie Pro's shore waves, which follow the water's settings
        internal static System.Action<Material> syncShore;
        // Mochie Pro's passes that also read the depth of field's grab
        internal static System.Func<Material, bool> proUsesGrab;

        internal static bool UsesUnderwaterGrab(Material mat){
            return (mat.HasProperty("_DoFToggle") && mat.GetInt("_DoFToggle") == 1) || (proUsesGrab?.Invoke(mat) ?? false);
        }

        static void SetInt(Material mat, string name, int value){
            if (mat.GetInt(name) != value)
                mat.SetInt(name, value);
        }

        // In the import settings of the foam textures that carry their strands' cores
        const string FoamCoreTag = "MochieWaterFoamCore";

        static void SetFoamCore(Material mat, string slot, string flag){
            if (!mat.HasProperty(slot) || !mat.HasProperty(flag))
                return;
            Texture tex = mat.GetTexture(slot);
            AssetImporter importer = tex != null ? AssetImporter.GetAtPath(AssetDatabase.GetAssetPath(tex)) : null;
            float value = importer != null && importer.userData == FoamCoreTag ? 1 : 0;
            if (mat.GetFloat(flag) != value)
                mat.SetFloat(flag, value);
        }
    }
}
