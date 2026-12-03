using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace Mochie.ShaderUpgrader
{
    /// <summary>
    /// Runs pending versioned upgrades right before a material is saved, while the old stamp is still on disk
    /// </summary>
    public class MochieMaterialSaveGuard : AssetModificationProcessor
    {
        static string[] OnWillSaveAssets(string[] paths)
        {
            List<string> upgraded = null;
            var savePaths = new List<string>(paths);
            var saving = new HashSet<string>(paths, StringComparer.OrdinalIgnoreCase);

            foreach(string path in paths)
            {
                if(!path.EndsWith(".mat", StringComparison.OrdinalIgnoreCase))
                    continue;

                if(MaterialVersionStamp.ConsumePendingSave(path))
                    continue;

                var material = AssetDatabase.LoadAssetAtPath<Material>(path);
                if(material == null)
                    continue;

                try
                {
                    var touched = new List<Material>();
                    if(!MochieShaderMaterialAutoUpgrade.UpgradeMaterial(material, versionedOnly: true, upgraded: touched))
                        continue;

                    MaterialVersionStamp.ConsumePendingSave(path);
                    if(upgraded == null)
                        upgraded = new List<string>();
                    upgraded.Add(material.name);

                    foreach(var other in touched)
                    {
                        string otherPath = AssetDatabase.GetAssetPath(other);
                        if(!string.IsNullOrEmpty(otherPath) && saving.Add(otherPath))
                            savePaths.Add(otherPath);
                    }
                }
                catch(Exception ex)
                {
                    // Never block a save
                    Debug.LogWarning($"[MochieShaderUpgrader] Couldn't upgrade '{path}' before saving: {ex.Message}");
                }
            }

            if(upgraded != null)
                Debug.Log($"[MochieShaderUpgrader] Upgraded {upgraded.Count} outdated material(s) before saving: {string.Join(", ", upgraded)}");

            return savePaths.ToArray();
        }
    }
}
