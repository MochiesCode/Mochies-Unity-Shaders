using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading;
using UnityEditor;
using UnityEngine;

namespace Mochie.ShaderUpgrader
{
    [InitializeOnLoad]
    public class MochieMaterialImporter : AssetPostprocessor
    {
        static bool _importingPackage;
        static readonly List<string> PackageClipPaths = new List<string>();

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
            if(MochieShaderUpgradeProgress.IsRunning)
                return;
            if(!MochieShaderUpgradeProgress.TryBegin())
                return;
            EditorApplication.update -= UpgradeProject;
            SessionState.EraseBool(ProjectUpgradeKey);
            RunProjectUpgradeAsync();
        }

        static async void RunProjectUpgradeAsync()
        {
            var cancellation = new CancellationTokenSource();
            int progressId = -1;
            var status = Progress.Status.Failed;
            try
            {
                progressId = MochieShaderUpgradeProgress.StartProgress("Scanning materials...", cancellation);
                await MochieShaderMaterialAutoUpgrade.UpgradeProjectMaterialsAsync(progressId, 0f, 0.55f, cancellation.Token);
                await MochieAnimationClipUpgrader.UpgradeProjectClipsAsync(progressId, 0.55f, 1f, cancellation.Token);
                status = Progress.Status.Succeeded;
            }
            catch(OperationCanceledException)
            {
                status = Progress.Status.Canceled;
                Debug.Log("[MochieShaderUpgrader] Upgrade cancelled by user.");
            }
            catch(Exception exception)
            {
                status = Progress.Status.Failed;
                Debug.LogError("[MochieShaderUpgrader] Upgrade failed: " + exception);
            }
            finally
            {
                MochieShaderUpgradeProgress.FinishProgress(progressId, status);
                cancellation.Dispose();
                MochieShaderUpgradeProgress.End();
            }
        }

        static void OnPostprocessAllAssets(string[] importedAssets, string[] deletedAssets, string[] movedAssets, string[] movedFromAssetPaths, bool didDomainReload)
        {
            bool IsMaterial(string path) => path.EndsWith(".mat", StringComparison.OrdinalIgnoreCase);

            importedAssets = importedAssets ?? Array.Empty<string>();
            if(importedAssets.Any(IsMaterial) || (deletedAssets ?? Array.Empty<string>()).Any(IsMaterial) || (movedAssets ?? Array.Empty<string>()).Any(IsMaterial))
                MaterialVariantIndex.Invalidate();

            foreach(string path in importedAssets.Where(IsMaterial))
                MaterialVersionStamp.ConsumePendingSave(path);

            if(importedAssets.Length == 0)
                return;

            bool newShaderVersions = importedAssets.Any(IsShader) && RecordShaderVersions(importedAssets);
            if(newShaderVersions || importedAssets.Any(IsUpgradeList))
            {
                MochieShaderMaterialAutoUpgrade.ResetCache();
                UpgradeProjectLater();
                return;
            }

            if(_importingPackage)
                PackageClipPaths.AddRange(importedAssets.Where(path => path.EndsWith(".anim", StringComparison.OrdinalIgnoreCase) || path.EndsWith(".controller", StringComparison.OrdinalIgnoreCase)));

            // Otherwise try to upgrade only the imported materials
            var importedMaterials = importedAssets
                .Where(IsMaterial)
                .Select(AssetDatabase.LoadAssetAtPath<Material>)
                .Where(m => m != null)
                .ToArray();

            if(importedMaterials.Length > 0)
                MochieShaderMaterialAutoUpgrade.UpgradeMaterials(importedMaterials);
        }

        static void OnPackageImportDone(bool completed)
        {
            _importingPackage = false;
            var paths = PackageClipPaths.ToList();
            PackageClipPaths.Clear();
            if(completed && paths.Count > 0)
                MochieAnimationClipUpgrader.UpgradeClips(MochieAnimationClipUpgrader.FindClipsNeedingUpgrade(paths));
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
        /// Records the versions of the imported Mochie shaders
        /// </summary>
        static bool RecordShaderVersions(string[] importedAssets)
        {
            var versions = new Dictionary<string, int>(StringComparer.Ordinal);
            try
            {
                if(File.Exists(ShaderVersionsPath))
                {
                    foreach(string line in File.ReadAllLines(ShaderVersionsPath))
                    {
                        int space = line.IndexOf(' ');
                        if(space > 0 && int.TryParse(line.Substring(0, space), out int recorded))
                            versions[line.Substring(space + 1)] = recorded;
                    }
                }
            }
            catch(Exception) {}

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
                foreach(var info in ShaderUtil.GetAllShaderInfo())
                {
                    if(IsMochieShaderName(info.name) && !versions.ContainsKey(info.name)
                        && MaterialVersionStamp.TryGetCurrentVersion(Shader.Find(info.name), out int version))
                        versions[info.name] = version;
                }

                try
                {
                    File.WriteAllLines(ShaderVersionsPath, versions.Select(pair => $"{pair.Value} {pair.Key}"));
                }
                catch(Exception) {}
            }
            return changed;
        }
    }
}
