using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace Mochie.ShaderUpgrader
{
    /// <summary>
    /// Updates animation clips that animate material properties a versioned step renamed or converted
    /// </summary>
    public static class MochieAnimationClipUpgrader
    {
        const string VersionMarkerPrefix = "MochieClipVersion:";

        class Rule
        {
            public int Version;
            public HashSet<string> Family;
            public IAnimationUpgradeAction Action;
        }

        static List<Shader> _projectShaders;

        [MenuItem("Tools/Mochie/Upgrade Animation Clips", priority = 22)]
        public static void UpgradeAllClipsMenu()
        {
            var clips = FindClipsNeedingUpgrade();
            if(clips.Count == 0)
            {
                EditorUtility.DisplayDialog("Mochie Shader Upgrader", "No animation clips animate properties of older Mochie shader versions.", "OK");
                return;
            }

            if(EditorUtility.DisplayDialog("Mochie Shader Upgrader",
                $"Found {clips.Count} animation clip(s) animating properties that were renamed or changed in newer versions of Mochie's shaders.\n\nUpgrading adds curves for the new properties and keeps the old ones.",
                "Upgrade", "Cancel"))
            {
                UpgradeClips(clips);
            }
        }

        /// <summary>
        /// Clip files with curves an upgrade would add or change
        /// </summary>
        public static List<string> FindClipsNeedingUpgrade(IEnumerable<string> assetPaths = null)
        {
            var result = new List<string>();
            var rules = GetRules();
            if(rules.Count == 0)
                return result;

            var paths = (assetPaths ?? AssetDatabase.FindAssets("t:AnimationClip", new[] { "Assets" }).Select(AssetDatabase.GUIDToAssetPath))
                .Where(IsClipFile).Distinct(StringComparer.OrdinalIgnoreCase).ToList();
            var searchTerms = rules.SelectMany(rule => rule.Action.AnimatedProperties).Distinct().Select(property => "material." + property).ToArray();
            bool showProgress = paths.Count > 50;

            try
            {
                _projectShaders = null;
                for(int i = 0; i < paths.Count; i++)
                {
                    if(showProgress)
                        EditorUtility.DisplayProgressBar("Mochie Shader Upgrader", $"Scanning animation clips ({i + 1}/{paths.Count})", (float)i / paths.Count);

                    if(!MightAnimate(paths[i], searchTerms))
                        continue;

                    if(UpgradeClipFile(paths[i], rules, dryRun: true))
                        result.Add(paths[i]);
                }
            }
            finally
            {
                if(showProgress)
                    EditorUtility.ClearProgressBar();
            }

            return result;
        }

        /// <summary>
        /// Upgrades the clips in the given files and saves them
        /// </summary>
        public static int UpgradeClips(IEnumerable<string> assetPaths)
        {
            var rules = GetRules();
            var paths = assetPaths?.Where(IsClipFile).Distinct(StringComparer.OrdinalIgnoreCase).ToList();
            if(rules.Count == 0 || paths == null || paths.Count == 0)
                return 0;

            int version = rules.Max(rule => rule.Version);
            var changed = new List<string>();
            bool showProgress = paths.Count > 10;

            try
            {
                _projectShaders = null;
                for(int i = 0; i < paths.Count; i++)
                {
                    if(showProgress && EditorUtility.DisplayCancelableProgressBar("Upgrading Mochie Animation Clips", $"Processing {Path.GetFileName(paths[i])} ({i + 1}/{paths.Count})", (float)i / paths.Count))
                        break;

                    if(UpgradeClipFile(paths[i], rules, dryRun: false))
                        changed.Add(paths[i]);
                }
            }
            finally
            {
                if(showProgress)
                    EditorUtility.ClearProgressBar();
            }

            if(changed.Count == 0)
                return 0;

            foreach(string path in changed)
                AssetDatabase.SaveAssetIfDirty(AssetDatabase.GUIDFromAssetPath(path));

            // Stamp after saving, writing import settings reimports the file
            AssetDatabase.StartAssetEditing();
            try
            {
                foreach(string path in changed)
                {
                    var importer = AssetImporter.GetAtPath(path);
                    if(importer != null && CanTrackVersion(importer))
                    {
                        importer.userData = VersionMarkerPrefix + version;
                        importer.SaveAndReimport();
                    }
                }
            }
            finally
            {
                AssetDatabase.StopAssetEditing();
            }

            Debug.Log($"[MochieShaderUpgrader] Upgraded {changed.Count} animation clip file(s): {string.Join(", ", changed.Select(Path.GetFileName))}");
            return changed.Count;
        }

        /// <summary>
        /// Does a shader outside <paramref name="family"/> declare both properties
        /// </summary>
        public static bool IsDeclaredElsewhere(string sourceProperty, string targetProperty, IReadOnlyCollection<string> family, out string shaderName)
        {
            shaderName = null;
            if(_projectShaders == null)
            {
                _projectShaders = ShaderUtil.GetAllShaderInfo()
                    .Select(info => Shader.Find(info.name))
                    .Where(shader => shader != null)
                    .ToList();
            }

            foreach(var shader in _projectShaders)
            {
                if(family != null && family.Contains(shader.name))
                    continue;
                // Mochie's hidden shaders are copies in a family, stubs that draw nothing or bake shaders, so no clip animates them on their own
                if(shader.name.StartsWith("Hidden/Mochie/", StringComparison.Ordinal))
                    continue;
                if(Declares(shader, sourceProperty) && Declares(shader, targetProperty))
                {
                    shaderName = shader.name;
                    return true;
                }
            }
            return false;
        }

        static bool Declares(Shader shader, string property)
        {
            if(shader.FindPropertyIndex(property) >= 0)
                return true;
            return property.EndsWith("_ST", StringComparison.Ordinal) && shader.FindPropertyIndex(property.Substring(0, property.Length - 3)) >= 0;
        }

        static List<Rule> GetRules()
        {
            var rules = new List<Rule>();
            foreach(var info in MochieShaderMaterialAutoUpgrade.ShaderUpgrades.OfType<VersionedShaderUpgradeInfo>())
            {
                var family = new HashSet<string>(StringComparer.Ordinal);
                foreach(string shaderName in info.ShaderNames)
                    family.UnionWith(VersionedShaderUpgradeInfo.GetFamily(shaderName));

                int currentVersion = -1;
                foreach(string shaderName in family)
                {
                    if(MaterialVersionStamp.TryGetCurrentVersion(Shader.Find(shaderName), out int version))
                        currentVersion = Math.Max(currentVersion, version);
                }

                foreach(var step in info.Steps)
                {
                    if(step.ToVersion > currentVersion)
                        continue;
                    foreach(var action in step.Upgrade.PropertyActions.OfType<IAnimationUpgradeAction>())
                        rules.Add(new Rule { Version = step.ToVersion, Family = family, Action = action });
                }
            }
            return rules.OrderBy(rule => rule.Version).ToList();
        }

        static bool UpgradeClipFile(string path, List<Rule> rules, bool dryRun)
        {
            var importer = AssetImporter.GetAtPath(path);
            bool canTrack = importer != null && CanTrackVersion(importer);
            int clipVersion = canTrack ? ReadVersion(importer) : 0;
            if(rules.All(rule => rule.Version <= clipVersion))
                return false;

            bool anyChanged = false;
            foreach(var clip in AssetDatabase.LoadAllAssetsAtPath(path).OfType<AnimationClip>())
            {
                if(!dryRun)
                    Undo.RegisterCompleteObjectUndo(clip, "Upgrade Mochie Animation Clip");

                var context = new AnimationClipContext(clip, canTrack, dryRun);
                foreach(var rule in rules)
                {
                    if(rule.Version <= clipVersion)
                        continue;
                    context.ShaderFamily = rule.Family;
                    rule.Action.UpgradeClip(context);
                }

                if(!context.Changed)
                    continue;

                anyChanged = true;
                if(dryRun)
                    break;
                EditorUtility.SetDirty(clip);
            }
            return anyChanged;
        }

        static bool CanTrackVersion(AssetImporter importer) => string.IsNullOrEmpty(importer.userData) || importer.userData.StartsWith(VersionMarkerPrefix, StringComparison.Ordinal);

        static int ReadVersion(AssetImporter importer)
        {
            string data = importer.userData;
            if(string.IsNullOrEmpty(data) || !int.TryParse(data.Substring(VersionMarkerPrefix.Length), out int version))
                return 0;
            return version;
        }

        static bool IsClipFile(string path) =>
            path.StartsWith("Assets/", StringComparison.OrdinalIgnoreCase) &&
            (path.EndsWith(".anim", StringComparison.OrdinalIgnoreCase) || path.EndsWith(".controller", StringComparison.OrdinalIgnoreCase));

        static bool MightAnimate(string path, string[] searchTerms)
        {
            try
            {
                string text = File.ReadAllText(FileUtil.GetPhysicalPath(path));
                if(!text.StartsWith("%YAML", StringComparison.Ordinal))
                    return true;
                return searchTerms.Any(term => text.IndexOf(term, StringComparison.Ordinal) >= 0);
            }
            catch(Exception)
            {
                return false;
            }
        }
    }
}
