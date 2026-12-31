using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.PackageManager;
using UnityEngine;

namespace Mochie {

    public class MaterialBuildTargetSync : IActiveBuildTargetChanged {

        // A new name when the sync does more, so projects already on a mobile target sync again (2: water materials swap to Water Mobile,
        // 3: Water Mobile's texture keywords, 4: glass materials swap to Glass Mobile, 5: skybox materials swap to Skybox Mobile)
        const string SyncedForMobileKey = "Mochie.MaterialsSyncedForMobile5";

        public int callbackOrder => 0;

        public void OnActiveBuildTargetChanged(BuildTarget previousTarget, BuildTarget newTarget){
            SyncProjectIfNeeded();
        }

        [InitializeOnLoadMethod]
        static void OnLoad(){
            EditorApplication.delayCall += SyncProjectIfNeeded;
        }

        static void SyncProjectIfNeeded(){
            if (EditorApplication.isCompiling || EditorApplication.isUpdating){
                EditorApplication.delayCall += SyncProjectIfNeeded;
                return;
            }
            bool mobile = MGUI.IsMobileBuildTarget();
            string synced = EditorUserSettings.GetConfigValue(SyncedForMobileKey);
            if (synced == (mobile ? "1" : "0") || (synced == null && !mobile)){
                EditorUserSettings.SetConfigValue(SyncedForMobileKey, mobile ? "1" : "0");
                return;
            }
            SyncMaterials(FindMochieMaterials(), mobile);
            EditorUserSettings.SetConfigValue(SyncedForMobileKey, mobile ? "1" : "0");
        }

        static List<Material> FindMochieMaterials(){
            string[] guids = AssetDatabase.FindAssets("t:Material");
            var materials = new List<Material>();
            try {
                for (int i = 0; i < guids.Length; i++){
                    string path = AssetDatabase.GUIDToAssetPath(guids[i]);
                    if (i % 50 == 0)
                        EditorUtility.DisplayProgressBar("Mochie Shaders", $"Finding materials to set up for the build target ({i + 1}/{guids.Length})", (float)i / guids.Length);
                    if (IsReadOnly(path))
                        continue;
                    Material mat = AssetDatabase.LoadAssetAtPath<Material>(path);
                    // Materials the upgrader still has to bring up sync when it saves them, like in MaterialBuildTargetSyncImporter
                    if (MochieShaderStripRules.IsMochieMaterial(mat) && !ShaderUpgrader.MochieShaderMaterialAutoUpgrade.NeedsUpgrade(mat))
                        materials.Add(mat);
                }
            }
            finally {
                EditorUtility.ClearProgressBar();
            }
            return materials;
        }

        internal static bool IsReadOnly(string path){
            if (!path.StartsWith("Packages/", StringComparison.Ordinal))
                return false;
            var package = UnityEditor.PackageManager.PackageInfo.FindForAssetPath(path);
            return package != null && package.source != PackageSource.Embedded && package.source != PackageSource.Local;
        }

        internal static readonly HashSet<string> savedPaths = new HashSet<string>();

        public static int SyncMaterials(IEnumerable<Material> materials, bool mobile, bool batchImports = true){
            OldInstallCleanup.EnsureSnapshot();
            var callbacks = new Dictionary<Shader, IBuildTargetSyncCallback>();
            var changed = new List<Material>();
            if (batchImports)
                AssetDatabase.StartAssetEditing();
            try {
                foreach (Material mat in materials.Where(m => m != null && m.shader != null).OrderBy(VariantDepth)){
                    IBuildTargetSyncCallback callback = GetCallback(mat.shader, mat, callbacks);
                    if (callback == null)
                        continue;
                    string before = GetBuildTargetState(mat);
                    callback.SyncToBuildTarget(mat, mobile);
                    if (GetBuildTargetState(mat) == before)
                        continue;
                    EditorUtility.SetDirty(mat);
                    savedPaths.Add(AssetDatabase.GetAssetPath(mat));
                    AssetDatabase.SaveAssetIfDirty(mat);
                    changed.Add(mat);
                }
            }
            finally {
                if (batchImports)
                    AssetDatabase.StopAssetEditing();
            }
            if (changed.Count > 0)
                Debug.Log($"[Mochie Shaders] Set up {changed.Count} material(s) for {(mobile ? "a mobile" : "a PC")} build target:\n{string.Join("\n", changed.Select(m => AssetDatabase.GetAssetPath(m)))}");
            return changed.Count;
        }

        static string GetBuildTargetState(Material mat){
            string Float(string name) => mat.HasProperty(name) ? mat.GetFloat(name).ToString() : "";
            return $"{mat.shader.name} {mat.GetShaderPassEnabled("GrabPass")} {mat.GetShaderPassEnabled("Always")} {mat.GetShaderPassEnabled("ForwardBase")} " +
                $"{mat.renderQueue} {Float("_SrcBlend")} {Float("_DstBlend")} {string.Join(" ", mat.shaderKeywords)}";
        }

        internal static int VariantDepth(Material mat){
            int depth = 0;
            #if UNITY_2022_1_OR_NEWER
            for (Material parent = mat.parent; parent != null; parent = parent.parent)
                depth++;
            #endif
            return depth;
        }

        static IBuildTargetSyncCallback GetCallback(Shader shader, Material mat, Dictionary<Shader, IBuildTargetSyncCallback> callbacks){
            if (callbacks.TryGetValue(shader, out IBuildTargetSyncCallback callback))
                return callback;
            MaterialEditor editor = null;
            try {
                editor = Editor.CreateEditor(mat) as MaterialEditor;
                callback = editor != null ? editor.customShaderGUI as IBuildTargetSyncCallback : null;
            }
            catch (Exception ex){
                Debug.LogWarning($"[Mochie Shaders] Couldn't get the editor of '{shader.name}' to set up its materials for the build target: {ex.Message}");
            }
            finally {
                if (editor != null)
                    UnityEngine.Object.DestroyImmediate(editor);
            }
            callbacks[shader] = callback;
            return callback;
        }
    }

    class MaterialBuildTargetSyncImporter : AssetPostprocessor {

        static void OnPostprocessAllAssets(string[] importedAssets, string[] deletedAssets, string[] movedAssets, string[] movedFromAssetPaths){
            var materials = importedAssets
                .Where(path => path.EndsWith(".mat", StringComparison.OrdinalIgnoreCase) && !MaterialBuildTargetSync.IsReadOnly(path))
                .Where(path => !MaterialBuildTargetSync.savedPaths.Remove(path))
                .Select(AssetDatabase.LoadAssetAtPath<Material>)
                .Where(MochieShaderStripRules.IsMochieMaterial)
                .Where(mat => !ShaderUpgrader.MochieShaderMaterialAutoUpgrade.NeedsUpgrade(mat))
                .ToList();
            if (materials.Count > 0)
                MaterialBuildTargetSync.SyncMaterials(materials, MGUI.IsMobileBuildTarget(), false);
        }
    }
}
