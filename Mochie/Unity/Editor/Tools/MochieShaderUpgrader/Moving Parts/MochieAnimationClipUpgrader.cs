using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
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
        const int ClipChunkSize = 24;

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
            if(!MochieShaderUpgradeProgress.TryBegin())
                return;
            RunUpgradeClipsMenuAsync();
        }

        static async void RunUpgradeClipsMenuAsync()
        {
            var cancellation = new CancellationTokenSource();
            int progressId = -1;
            var status = Progress.Status.Failed;
            try
            {
                progressId = MochieShaderUpgradeProgress.StartProgress("Scanning animation clips...", cancellation);
                var info = GetClipRulesInfo();
                var clips = await FindClipsNeedingUpgradeAsync(info, null, progressId, 0f, 0.7f, cancellation.Token);
                if(clips.Count == 0)
                {
                    status = Progress.Status.Succeeded;
                    MochieShaderUpgradeProgress.FinishProgress(progressId, status);
                    progressId = -1;
                    EditorUtility.DisplayDialog("Mochie Shader Upgrader", "No animation clips animate properties of older Mochie shader versions.", "OK");
                    return;
                }

                status = Progress.Status.Succeeded;
                MochieShaderUpgradeProgress.FinishProgress(progressId, status);
                progressId = -1;
                if(!EditorUtility.DisplayDialog("Mochie Shader Upgrader",
                    $"Found {clips.Count} animation clip(s) animating properties that were renamed or changed in newer versions of Mochie's shaders.\n\nUpgrading adds curves for the new properties and keeps the old ones.",
                    "Upgrade", "Cancel"))
                    return;

                progressId = MochieShaderUpgradeProgress.StartProgress("Upgrading animation clips...", cancellation);
                status = Progress.Status.Failed;
                await UpgradeClipsAsync(clips, info, progressId, 0f, 1f, cancellation.Token);
                status = Progress.Status.Succeeded;
            }
            catch(OperationCanceledException)
            {
                status = Progress.Status.Canceled;
                Debug.Log("[MochieShaderUpgrader] Animation clip upgrade cancelled by user.");
            }
            catch(Exception exception)
            {
                status = Progress.Status.Failed;
                Debug.LogError("[MochieShaderUpgrader] Animation clip upgrade failed: " + exception);
            }
            finally
            {
                MochieShaderUpgradeProgress.FinishProgress(progressId, status);
                cancellation.Dispose();
                MochieShaderUpgradeProgress.End();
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
            int progressId = showProgress ? MochieShaderUpgradeProgress.StartProgress($"Scanning animation clips (0/{paths.Count})") : -1;
            var status = Progress.Status.Failed;

            try
            {
                _projectShaders = null;
                for(int i = 0; i < paths.Count; i++)
                {
                    MochieShaderUpgradeProgress.Report(progressId, 0f, 1f, (float)i / paths.Count, $"Scanning animation clips ({i + 1}/{paths.Count})");

                    if(!MightAnimate(paths[i], searchTerms))
                        continue;

                    if(UpgradeClipFile(paths[i], rules, dryRun: true))
                        result.Add(paths[i]);
                }

                status = Progress.Status.Succeeded;
            }
            finally
            {
                MochieShaderUpgradeProgress.FinishProgress(progressId, status);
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
            bool cancelled = false;
            int progressId = showProgress
                ? MochieShaderUpgradeProgress.StartProgress($"Upgrading Mochie Animation Clips (0/{paths.Count})", () => cancelled = true)
                : -1;
            var status = Progress.Status.Failed;

            try
            {
                _projectShaders = null;
                for(int i = 0; i < paths.Count; i++)
                {
                    if(cancelled)
                    {
                        status = Progress.Status.Canceled;
                        break;
                    }

                    MochieShaderUpgradeProgress.Report(progressId, 0f, 1f, (float)i / paths.Count, $"Processing {Path.GetFileName(paths[i])} ({i + 1}/{paths.Count})");

                    if(UpgradeClipFile(paths[i], rules, dryRun: false))
                        changed.Add(paths[i]);
                }

                if(status != Progress.Status.Canceled)
                    status = Progress.Status.Succeeded;
            }
            finally
            {
                MochieShaderUpgradeProgress.FinishProgress(progressId, status);
            }

            SaveChangedClips(changed, version);
            return changed.Count;
        }

        static void SaveChangedClips(List<string> changed, int version)
        {
            if(changed.Count == 0)
                return;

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

        sealed class ClipRuleInfo
        {
            internal ClipRuleInfo(List<Rule> rules, int maxVersion, string[] searchTerms)
            {
                Rules = rules;
                MaxVersion = maxVersion;
                SearchTerms = searchTerms;
            }

            internal List<Rule> Rules { get; }
            internal int MaxVersion { get; }
            internal string[] SearchTerms { get; }
        }

        static ClipRuleInfo GetClipRulesInfo()
        {
            var rules = GetRules();
            var searchTerms = new HashSet<string>(StringComparer.Ordinal);
            int maxVersion = 0;
            foreach(var rule in rules)
            {
                if(rule == null)
                    continue;
                if(rule.Version > maxVersion)
                    maxVersion = rule.Version;
                var action = rule.Action;
                if(action == null || action.AnimatedProperties == null)
                    continue;
                foreach(string property in action.AnimatedProperties)
                {
                    if(!string.IsNullOrEmpty(property))
                        searchTerms.Add("material." + property);
                }
            }

            return new ClipRuleInfo(rules, maxVersion, searchTerms.ToArray());
        }

        static List<string> ResolveClipPaths(IEnumerable<string> assetPaths)
        {
            IEnumerable<string> source;
            if(assetPaths != null)
            {
                source = assetPaths;
            }
            else
            {
                var guids = AssetDatabase.FindAssets("t:AnimationClip", new[] { "Assets" });
                source = guids.Select(AssetDatabase.GUIDToAssetPath);
            }

            return source.Where(path => !string.IsNullOrEmpty(path) && IsClipFile(path)).Distinct(StringComparer.OrdinalIgnoreCase).ToList();
        }

        static string[] ScanClipChunk(string[] paths, string[] physicalPaths, string[] searchTerms, int start, int end, CancellationToken cancellationToken)
        {
            var result = new List<string>(end - start);
            for(int i = start; i < end; i++)
            {
                cancellationToken.ThrowIfCancellationRequested();
                try
                {
                    string text = File.ReadAllText(physicalPaths[i]);
                    if(!text.StartsWith("%YAML", StringComparison.Ordinal) || searchTerms.Any(term => text.IndexOf(term, StringComparison.Ordinal) >= 0))
                        result.Add(paths[i]);
                }
                catch(Exception) {}
            }

            return result.ToArray();
        }

        static async Task<List<string>> FindClipsNeedingUpgradeAsync(ClipRuleInfo info, IEnumerable<string> assetPaths, int progressId, float start, float end, CancellationToken cancellationToken)
        {
            var result = new List<string>();
            if(info.SearchTerms.Length == 0)
                return result;
            _projectShaders = null;

            var paths = ResolveClipPaths(assetPaths);
            if(paths.Count == 0)
                return result;
            var pathArray = paths.ToArray();
            var physicalPaths = pathArray.Select(path =>
            {
                string physical = FileUtil.GetPhysicalPath(path);
                return string.IsNullOrEmpty(physical) ? path : physical;
            }).ToArray();

            var candidateList = new List<string>();
            float candidateStart = Mathf.Lerp(start, end, 0.88f);
            for(int offset = 0; offset < pathArray.Length; offset += ClipChunkSize)
            {
                cancellationToken.ThrowIfCancellationRequested();
                int chunkStart = offset;
                int chunkEnd = Mathf.Min(offset + ClipChunkSize, pathArray.Length);
                var found = await Task.Run(() => ScanClipChunk(pathArray, physicalPaths, info.SearchTerms, chunkStart, chunkEnd, cancellationToken), cancellationToken);
                candidateList.AddRange(found);
                cancellationToken.ThrowIfCancellationRequested();
                MochieShaderUpgradeProgress.Report(progressId, start, candidateStart, chunkEnd / (float)pathArray.Length, $"Scanning animation clips ({chunkEnd}/{pathArray.Length})");
            }

            var yieldedAt = System.Diagnostics.Stopwatch.StartNew();
            for(int i = 0; i < candidateList.Count; i++)
            {
                cancellationToken.ThrowIfCancellationRequested();
                if(UpgradeClipFile(candidateList[i], info.Rules, dryRun: true))
                    result.Add(candidateList[i]);
                MochieShaderUpgradeProgress.Report(progressId, candidateStart, end, candidateList.Count == 0 ? 1f : (i + 1f) / candidateList.Count, $"Checking candidate clips ({i + 1}/{candidateList.Count})");
                if(yieldedAt.ElapsedMilliseconds >= 8f)
                {
                    await Task.Yield();
                    cancellationToken.ThrowIfCancellationRequested();
                    yieldedAt.Restart();
                }
            }

            return result;
        }

        static async Task UpgradeClipsAsync(List<string> paths, ClipRuleInfo info, int progressId, float start, float end, CancellationToken cancellationToken)
        {
            if(paths.Count == 0)
                return;
            _projectShaders = null;

            var changed = new List<string>();
            var yieldedAt = System.Diagnostics.Stopwatch.StartNew();
            try
            {
                for(int i = 0; i < paths.Count; i++)
                {
                    cancellationToken.ThrowIfCancellationRequested();
                    MochieShaderUpgradeProgress.Report(progressId, start, end, i / (float)paths.Count, $"Processing {Path.GetFileName(paths[i])} ({i + 1}/{paths.Count})");
                    if(UpgradeClipFile(paths[i], info.Rules, dryRun: false))
                        changed.Add(paths[i]);
                    if(yieldedAt.ElapsedMilliseconds >= 8f)
                    {
                        await Task.Yield();
                        cancellationToken.ThrowIfCancellationRequested();
                        yieldedAt.Restart();
                    }
                }

                MochieShaderUpgradeProgress.Report(progressId, start, end, 1f, $"Upgrading Mochie Animation Clips ({paths.Count}/{paths.Count})");
            }
            finally
            {
                SaveChangedClips(changed, info.MaxVersion);
            }
        }

        internal static async Task UpgradeProjectClipsAsync(int progressId, float start, float end, CancellationToken cancellationToken)
        {
            var info = GetClipRulesInfo();
            float split = Mathf.Lerp(start, end, 0.30f / 0.45f);
            var clips = await FindClipsNeedingUpgradeAsync(info, null, progressId, start, split, cancellationToken);
            await UpgradeClipsAsync(clips, info, progressId, split, end, cancellationToken);
        }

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
