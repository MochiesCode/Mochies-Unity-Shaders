using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace Mochie.ShaderUpgrader
{
    /// <summary>
    /// Updates animation clips that animate material properties a versioned step renamed or converted
    /// </summary>
    public static class MochieAnimationClipUpgrader
    {
        const string VersionMarkerPrefix = "MochieClipVersion:";

        // Shader versions the project's clips were last upgraded to. In ProjectSettings, so a new Library doesn't upgrade them again
        const string ClipVersionsPath = "ProjectSettings/MochieClipVersions.txt";

        // Shaders added after 2.0, which clips from before them can't animate. Add new ones here
        static readonly Dictionary<string, int> AddedShaders = new Dictionary<string, int>(StringComparer.Ordinal)
        {
            { "Mochie/Glass Mobile", MaterialVersionStamp.Encode("2.1-beta.1") },
            { "Mochie/Skybox", MaterialVersionStamp.Encode("2.1-beta.1") },
            { "Mochie/Skybox Pro", MaterialVersionStamp.Encode("2.1-beta.1") },
            { "Mochie/Skybox Mobile", MaterialVersionStamp.Encode("2.1-beta.1") }
        };

        class Rule
        {
            public int Version;
            public HashSet<string> Family;
            public IAnimationUpgradeAction Action;
            // Other families' rules for the same property, which convert it the same way
            public List<Rule> Twins;
        }

        static List<Shader> _projectShaders;

        [MenuItem("Tools/Mochie/Upgrade Animation Clips", priority = 22)]
        public static void UpgradeAllClipsMenu()
        {
            var rules = GetRules(family => 0);
            var clips = FindClips(rules);
            if(clips.Count == 0)
            {
                EditorUtility.DisplayDialog("Mochie Shader Upgrader", "No animation clips animate properties of older Mochie shader versions.", "OK");
                return;
            }

            string names = string.Join("\n", clips.Take(10).Select(Path.GetFileName)) + (clips.Count > 10 ? $"\nand {clips.Count - 10} more" : "");
            if(EditorUtility.DisplayDialog("Mochie Shader Upgrader",
                $"Found {clips.Count} animation clip(s) animating properties that were renamed or changed since older versions of Mochie's shaders:\n\n{names}\n\nOnly upgrade clips made with an older version. Clips made with this version can look the same, and upgrading those changes their values.",
                "Upgrade", "Cancel"))
            {
                UpgradeClips(clips, rules);
            }
        }

        /// <summary>
        /// Upgrades the project's clips from the versions they were last upgraded to, or from <paramref name="oldestMaterial"/> the first time
        /// </summary>
        public static void UpgradeProjectClips(int oldestMaterial)
        {
            var recorded = MochieMaterialImporter.ReadShaderVersions(ClipVersionsPath);
            int GetClipVersion(HashSet<string> family) => family.Where(recorded.ContainsKey).Select(name => recorded[name]).DefaultIfEmpty(oldestMaterial).Max();
            var rules = GetRules(GetClipVersion);
            bool finished = UpgradeClips(FindClips(rules), rules);

            // Cancelled clips keep the version they're still at, so the next update picks them up
            var versions = new Dictionary<string, int>(recorded, StringComparer.Ordinal);
            foreach(var installed in MochieMaterialImporter.GetInstalledShaderVersions())
            {
                if(finished)
                    versions[installed.Key] = recorded.TryGetValue(installed.Key, out int version) ? Math.Max(version, installed.Value) : installed.Value;
                else if(!recorded.ContainsKey(installed.Key))
                    versions[installed.Key] = Math.Min(installed.Value, GetClipVersion(VersionedShaderUpgradeInfo.GetFamily(installed.Key)));
            }
            MochieMaterialImporter.WriteShaderVersions(ClipVersionsPath, versions);
        }

        /// <summary>
        /// Upgrades clips that came with materials, the oldest of them made with <paramref name="oldestMaterial"/>
        /// </summary>
        public static void UpgradeImportedClips(IEnumerable<string> assetPaths, int oldestMaterial)
        {
            var rules = GetRules(family => oldestMaterial);
            UpgradeClips(FindClips(rules, assetPaths), rules);
        }

        /// <summary>
        /// Clip files with curves an upgrade would add or change
        /// </summary>
        static List<string> FindClips(List<Rule> rules, IEnumerable<string> assetPaths = null)
        {
            var result = new List<string>();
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
        /// Upgrades the clips in the given files and saves them, false if cancelled
        /// </summary>
        static bool UpgradeClips(List<string> paths, List<Rule> rules)
        {
            if(paths.Count == 0)
                return true;

            int version = rules.Max(rule => rule.Version);
            var changed = new List<string>();
            bool showProgress = paths.Count > 10;
            bool cancelled = false;

            try
            {
                _projectShaders = null;
                for(int i = 0; i < paths.Count; i++)
                {
                    if(showProgress && EditorUtility.DisplayCancelableProgressBar("Upgrading Mochie Animation Clips", $"Processing {Path.GetFileName(paths[i])} ({i + 1}/{paths.Count})", (float)i / paths.Count))
                    {
                        cancelled = true;
                        break;
                    }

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
                return !cancelled;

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
            return !cancelled;
        }

        /// <summary>
        /// Does a shader outside <paramref name="family"/> declare both properties, as numbers or as colors and vectors
        /// </summary>
        public static bool IsDeclaredElsewhere(string sourceProperty, string targetProperty, IReadOnlyCollection<string> family, out string shaderName, bool isNumber = true)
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
                if(Declares(shader, sourceProperty, isNumber) && Declares(shader, targetProperty, isNumber))
                {
                    shaderName = shader.name;
                    return true;
                }
            }
            return false;
        }

        static bool Declares(Shader shader, string property, bool isNumber)
        {
            int index = shader.FindPropertyIndex(property);
            if(index >= 0)
                return isNumber == (shader.GetPropertyType(index) is ShaderPropertyType.Float or ShaderPropertyType.Range or ShaderPropertyType.Int);
            return property.EndsWith("_ST", StringComparison.Ordinal) && shader.FindPropertyIndex(property.Substring(0, property.Length - 3)) >= 0;
        }

        /// <summary>
        /// Rules newer than the version that clips without a marker are at, per shader family
        /// </summary>
        static List<Rule> GetRules(Func<HashSet<string>, int> unmarkedVersion)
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

                int fromVersion = unmarkedVersion(family);
                foreach(var step in info.Steps)
                {
                    if(step.ToVersion > currentVersion || step.ToVersion <= fromVersion)
                        continue;
                    foreach(var action in step.Upgrade.PropertyActions.OfType<IAnimationUpgradeAction>())
                        rules.Add(new Rule { Version = step.ToVersion, Family = family, Action = action });
                }
            }

            foreach(var rule in rules)
                rule.Twins = rules.Where(other => !other.Family.Overlaps(rule.Family) && other.Action.AnimatedProperties.Intersect(rule.Action.AnimatedProperties).Any()).ToList();
            return rules.OrderBy(rule => rule.Version).ToList();
        }

        /// <summary>
        /// Shaders that don't make a rule ambiguous: the ones it's for, and the ones a clip that still needs it can't animate
        /// </summary>
        static HashSet<string> GetRuleShaders(Rule rule, List<Rule> pending)
        {
            var shaders = new HashSet<string>(rule.Family, StringComparer.Ordinal);
            foreach(var twin in rule.Twins.Where(pending.Contains))
                shaders.UnionWith(twin.Family);
            shaders.UnionWith(AddedShaders.Where(added => added.Value >= rule.Version).Select(added => added.Key));
            return shaders;
        }

        static bool UpgradeClipFile(string path, List<Rule> rules, bool dryRun)
        {
            var importer = AssetImporter.GetAtPath(path);
            bool canTrack = importer != null && CanTrackVersion(importer);
            int clipVersion = canTrack ? ReadVersion(importer) : 0;
            var pending = rules.Where(rule => rule.Version > clipVersion).ToList();
            if(pending.Count == 0)
                return false;

            bool anyChanged = false;
            foreach(var clip in AssetDatabase.LoadAllAssetsAtPath(path).OfType<AnimationClip>())
            {
                if(!dryRun)
                    Undo.RegisterCompleteObjectUndo(clip, "Upgrade Mochie Animation Clip");

                var context = new AnimationClipContext(clip, canTrack, dryRun);
                var ran = new HashSet<Rule>();
                foreach(var rule in pending)
                {
                    if(rule.Twins.Any(ran.Contains))
                        continue;
                    ran.Add(rule);
                    context.ShaderFamily = GetRuleShaders(rule, pending);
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
