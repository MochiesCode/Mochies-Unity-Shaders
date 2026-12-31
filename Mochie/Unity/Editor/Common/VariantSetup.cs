using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace Mochie {

    // Material Variants don't inherit keywords, tags or passes, so they're set up again when their parent changes
    public static class VariantSetup {

        static readonly Dictionary<Material, Action<Material>> queue = new Dictionary<Material, Action<Material>>();
        static readonly HashSet<int> upToDate = new HashSet<int>();
        static bool running = false;

        // Unity validates variants in the middle of their parent's change, so the setup waits until it's done
        public static void Queue(Material mat, Action<Material> setup){
            if (running || mat == null || mat.parent == null || !EditorUtility.IsPersistent(mat))
                return;
            if (queue.Count == 0)
                EditorApplication.update += Run;
            queue[mat] = setup;
        }

        static void Run(){
            if (EditorApplication.isPlayingOrWillChangePlaymode)
                return;
            EditorApplication.update -= Run;
            var variants = queue.Where(entry => entry.Key != null).OrderBy(entry => MaterialBuildTargetSync.VariantDepth(entry.Key)).ToList();
            queue.Clear();
            bool changed = false;
            running = true;
            try {
                foreach (var variant in variants)
                    changed |= SetUp(variant.Key, variant.Value);
            }
            finally {
                running = false;
            }
            if (changed)
                SceneView.RepaintAll();
        }

        static bool SetUp(Material mat, Action<Material> setup){
            // Checked once, since it reads the material's file
            if (!upToDate.Contains(mat.GetInstanceID())){
                if (ShaderUpgrader.MochieShaderMaterialAutoUpgrade.NeedsUpgrade(mat))
                    return false;
                upToDate.Add(mat.GetInstanceID());
            }
            bool wasDirty = EditorUtility.IsDirty(mat);
            string before = EditorJsonUtility.ToJson(mat);
            try {
                setup(mat);
            }
            catch (Exception ex){
                Debug.LogException(ex, mat);
            }
            if (EditorJsonUtility.ToJson(mat) != before)
                return true;
            if (!wasDirty)
                EditorUtility.ClearDirty(mat);
            return false;
        }
    }
}
