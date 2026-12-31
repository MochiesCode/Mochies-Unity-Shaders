using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace Mochie.ShaderUpgrader
{
    [InitializeOnLoad]
    public class MochieMaterialImporter : AssetPostprocessor
    {
        static bool _importingPackage;
        static readonly List<string> PackageClipPaths = new List<string>();
        static int _oldestPackageMaterial = int.MaxValue;

        const string ProjectUpgradeKey = "Mochie.ShaderUpgrader.ProjectUpgradePending";

        static MochieMaterialImporter()
        {
            AssetDatabase.importPackageStarted += _ => _importingPackage = true;
            AssetDatabase.importPackageCompleted += _ => OnPackageImportDone(true);
            AssetDatabase.importPackageCancelled += _ => OnPackageImportDone(false);
            AssetDatabase.importPackageFailed += (_, __) => OnPackageImportDone(false);

            if(SessionState.GetBool(ProjectUpgradeKey, false))
                EditorApplication.update += UpgradeProject;
        }

        static void UpgradeProjectLater()
        {
            SessionState.SetBool(ProjectUpgradeKey, true);
            EditorApplication.update -= UpgradeProject;
            EditorApplication.update += UpgradeProject;
        }

        static void UpgradeProject()
        {
            if(EditorApplication.isCompiling || EditorApplication.isUpdating || EditorApplication.isPlayingOrWillChangePlaymode)
                return;
            EditorApplication.update -= UpgradeProject;
            SessionState.EraseBool(ProjectUpgradeKey);
            var materials = MochieShaderMaterialAutoUpgrade.FindMaterialsNeedingUpgrade();
            int oldest = GetOldestVersion(materials);
            MochieShaderMaterialAutoUpgrade.UpgradeMaterials(materials);
            MochieAnimationClipUpgrader.UpgradeProjectClips(oldest);
        }

        /// <summary>
        /// Oldest version among outdated materials, which their clips can be from too
        /// </summary>
        static int GetOldestVersion(IEnumerable<Material> materials)
        {
            int oldest = int.MaxValue;
            foreach(var material in materials)
            {
                if(AssetDatabase.GetAssetPath(material).StartsWith("Assets/", StringComparison.OrdinalIgnoreCase) && MaterialVersionStamp.TryGetVersion(material, out int version))
                    oldest = Math.Min(oldest, version);
            }
            return oldest;
        }

        static void OnPostprocessAllAssets(string[] importedAssets, string[] deletedAssets, string[] movedAssets, string[] movedFromAssetPaths, bool didDomainReload)
        {
            bool IsMaterial(string path) => path.EndsWith(".mat", StringComparison.OrdinalIgnoreCase);
            Material[] LoadImportedMaterials() => importedAssets.Where(IsMaterial).Select(AssetDatabase.LoadAssetAtPath<Material>).Where(m => m != null).ToArray();

            importedAssets = importedAssets ?? Array.Empty<string>();
            if(importedAssets.Any(IsMaterial) || (deletedAssets ?? Array.Empty<string>()).Any(IsMaterial) || (movedAssets ?? Array.Empty<string>()).Any(IsMaterial))
                MaterialVariantIndex.Invalidate();

            foreach(string path in importedAssets.Where(IsMaterial))
                MaterialVersionStamp.ConsumePendingSave(path);

            if(importedAssets.Length == 0)
                return;

            if(_importingPackage)
            {
                PackageClipPaths.AddRange(importedAssets.Where(path => path.EndsWith(".anim", StringComparison.OrdinalIgnoreCase) || path.EndsWith(".controller", StringComparison.OrdinalIgnoreCase)));
                _oldestPackageMaterial = Math.Min(_oldestPackageMaterial, GetOldestVersion(LoadImportedMaterials().Where(m => MochieShaderMaterialAutoUpgrade.NeedsUpgrade(m))));
            }

            bool newShaderVersions = importedAssets.Any(IsShader) && RecordShaderVersions(importedAssets);
            if(newShaderVersions || importedAssets.Any(IsUpgradeList))
            {
                UpgradeProjectLater();
                return;
            }

            // Otherwise try to upgrade only the imported materials
            var importedMaterials = LoadImportedMaterials();
            if(importedMaterials.Length > 0)
                MochieShaderMaterialAutoUpgrade.UpgradeMaterials(importedMaterials);
        }

        static void OnPackageImportDone(bool completed)
        {
            _importingPackage = false;
            var paths = PackageClipPaths.ToList();
            int oldest = _oldestPackageMaterial;
            PackageClipPaths.Clear();
            _oldestPackageMaterial = int.MaxValue;
            if(completed && paths.Count > 0)
                MochieAnimationClipUpgrader.UpgradeImportedClips(paths, oldest);
        }

        static bool IsShader(string path) => path.EndsWith(".shader", StringComparison.OrdinalIgnoreCase);

        static bool IsUpgradeList(string path)
        {
            string name = Path.GetFileName(path);
            return name.StartsWith(nameof(MochieShaderMaterialAutoUpgrade) + ".", StringComparison.OrdinalIgnoreCase) && name.EndsWith(".cs", StringComparison.OrdinalIgnoreCase);
        }

        const string ShaderVersionsPath = "Library/MochieShaderVersions.txt";

        static bool IsMochieShaderName(string name) => name.StartsWith("Mochie/", StringComparison.Ordinal) || name.StartsWith("Hidden/Mochie/", StringComparison.Ordinal);

        /// <summary>
        /// Shader versions saved by <see cref="WriteShaderVersions"/>
        /// </summary>
        internal static Dictionary<string, int> ReadShaderVersions(string path)
        {
            var versions = new Dictionary<string, int>(StringComparer.Ordinal);
            try
            {
                if(File.Exists(path))
                {
                    foreach(string line in File.ReadAllLines(path))
                    {
                        int space = line.IndexOf(' ');
                        if(space > 0 && int.TryParse(line.Substring(0, space), out int recorded))
                            versions[line.Substring(space + 1)] = recorded;
                    }
                }
            }
            catch(Exception) {}
            return versions;
        }

        internal static void WriteShaderVersions(string path, Dictionary<string, int> versions)
        {
            try
            {
                File.WriteAllLines(path, versions.OrderBy(pair => pair.Key, StringComparer.Ordinal).Select(pair => $"{pair.Value} {pair.Key}"));
            }
            catch(Exception) {}
        }

        /// <summary>
        /// Versions of the Mochie shaders in the project
        /// </summary>
        internal static Dictionary<string, int> GetInstalledShaderVersions()
        {
            var versions = new Dictionary<string, int>(StringComparer.Ordinal);
            foreach(var info in ShaderUtil.GetAllShaderInfo())
            {
                if(IsMochieShaderName(info.name) && MaterialVersionStamp.TryGetCurrentVersion(Shader.Find(info.name), out int version))
                    versions[info.name] = version;
            }
            return versions;
        }

        /// <summary>
        /// Records the versions of the imported Mochie shaders
        /// </summary>
        static bool RecordShaderVersions(string[] importedAssets)
        {
            var versions = ReadShaderVersions(ShaderVersionsPath);
            bool changed = false;
            foreach(string path in importedAssets.Where(IsShader))
            {
                var shader = AssetDatabase.LoadAssetAtPath<Shader>(path);
                if(shader == null || !IsMochieShaderName(shader.name) || !MaterialVersionStamp.TryGetCurrentVersion(shader, out int version))
                    continue;

                if(!versions.TryGetValue(shader.name, out int recorded) || recorded != version)
                {
                    versions[shader.name] = version;
                    changed = true;
                }
            }

            if(changed)
            {
                foreach(var installed in GetInstalledShaderVersions())
                {
                    if(!versions.ContainsKey(installed.Key))
                        versions[installed.Key] = installed.Value;
                }
                WriteShaderVersions(ShaderVersionsPath, versions);
            }
            return changed;
        }
    }
}
