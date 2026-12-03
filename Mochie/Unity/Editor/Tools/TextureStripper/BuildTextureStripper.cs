using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEditor;
using UnityEngine.SceneManagement;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using Object = UnityEngine.Object;

namespace Mochie {
    /// <summary>
    /// Report detailing the results of an optimization / stripping pass.
    /// </summary>
    public class TextureStripperReport {
        public int TotalRenderersChecked = 0;
        public int TotalMaterialsChecked = 0;
        public int MochieMaterialsFound = 0;
        public int MaterialsModified = 0;
        public int TexturesStrippedCount = 0;
        public List<string> StrippedDetails = new List<string>();
        /// <summary>Materials whose copies had Light Volumes left out, since the world has none.</summary>
        public List<string> LightVolumeMaterials = new List<string>();
        /// <summary>Materials whose copies had Debug Mode turned off.</summary>
        public List<string> DebugModeMaterials = new List<string>();
        /// <summary>The copies that were swapped onto renderers.</summary>
        public List<Material> CreatedClones = new List<Material>();
        /// <summary>Originals that something other than a renderer also uses, so their renderers keep them as they are.</summary>
        public List<Material> KeptOriginals = new List<Material>();
        /// <summary>Uber Pro materials whose copies use its geometry shader.</summary>
        public List<string> GeometryMaterials = new List<string>();
        /// <summary>Uber Pro materials that needed the geometry shader but were kept as they are.</summary>
        public List<string> KeptGeometryMaterials = new List<string>();
        /// <summary>Uber Pro materials only animation material swaps use, which need the geometry shader but aren't on it.</summary>
        public List<string> SwappedGeometryMaterials = new List<string>();
    }

    /// <summary>
    /// A material and the texture slots it doesn't use.
    /// </summary>
    public class MaterialScanResult {
        public Material material;
        public List<UnusedTextureInfo> unusedTextures;
    }

    /// <summary>
    /// Non-destructive texture stripping engine. Swaps Mochie materials on renderers for in-memory copies, so the original assets are never touched.
    /// </summary>
    public static class BuildTextureStripper {
        const string LightVolumesKeyword = "_LIGHTVOLUMES_ON";
        const string LightVolumesToggle = "_LightVolumesToggle";
        const string DebugModeKeyword = "_MATERIAL_DEBUG_ON";
        const string DebugModeToggle = "_MaterialDebugMode";
        const string WetnessKeyword = "_WETNESS_ON";
        const string WetnessMap = "_WetnessMap";

        const string FFTKeyword = "_FFT_ON";
        static readonly string[] FFTMaps = { "_FFTDisplacementMap", "_FFTSlopeMap" };

        static bool LeavesOutWetness(Material mat) => MGUI.IsMobileBuildTarget() && mat.HasProperty(WetnessMap) && mat.GetTexture(WetnessMap) != null;

        static bool LeavesOutFFT(Material mat) => MGUI.IsMobileBuildTarget() && FFTMaps.Any(map => mat.HasProperty(map) && mat.GetTexture(map) != null);

        /// <summary>
        /// Whether any Mochie material under the given roots has a wetness map or FFT waves in a mobile build.
        /// </summary>
        public static bool HasMobileWetnessMaterials(IEnumerable<GameObject> roots) {
            return MGUI.IsMobileBuildTarget() && roots.Where(root => root != null)
                        .SelectMany(root => root.GetComponentsInChildren<Renderer>(true))
                        .SelectMany(renderer => renderer.sharedMaterials)
                        .Any(mat => mat != null && MochieShaderStripRules.IsMochieMaterial(mat) && (LeavesOutWetness(mat) || LeavesOutFFT(mat)));
        }

        /// <summary>
        /// Whether any Mochie material under the given roots has Debug Mode on.
        /// </summary>
        public static bool HasDebugModeMaterials(IEnumerable<GameObject> roots) {
            return roots.Where(root => root != null)
                        .SelectMany(root => root.GetComponentsInChildren<Renderer>(true))
                        .SelectMany(renderer => renderer.sharedMaterials)
                        .Any(mat => mat != null && MochieShaderStripRules.IsMochieMaterial(mat) && mat.IsKeywordEnabled(DebugModeKeyword));
        }

        /// <summary>
        /// Whether any material under the given roots is on Uber Pro without its geometry shader.
        /// </summary>
        public static bool HasUberProMaterials(IEnumerable<GameObject> roots) {
            return roots.Where(root => root != null)
                        .SelectMany(root => root.GetComponentsInChildren<Renderer>(true))
                        .SelectMany(renderer => renderer.sharedMaterials)
                        .Any(mat => mat != null && UberEditor.HasGeometryCopy(mat));
        }

        /// <summary>
        /// Strips unused texture references on the specified GameObject hierarchy using in-memory material copies.
        /// </summary>
        public static TextureStripperReport StripUnusedTextures(GameObject root) {
            return StripUnusedTextures(new[] { root }, root != null ? $"'{root.name}'" : "");
        }

        /// <summary>
        /// Strips unused texture references on the hierarchy, checking the animations under animationRoots instead of its own.
        /// </summary>
        public static TextureStripperReport StripUnusedTextures(GameObject root, IEnumerable<GameObject> animationRoots) {
            return ProcessMaterials(new[] { root }, root != null ? $"'{root.name}'" : "", true, false, animationRoots);
        }

        /// <summary>
        /// Strips unused texture references on every renderer under the given roots, sharing one material cache.
        /// </summary>
        public static TextureStripperReport StripUnusedTextures(IList<GameObject> roots, string label) {
            return ProcessMaterials(roots, label, true, false);
        }

        /// <summary>
        /// Swaps the Mochie materials under the given roots for in-memory copies with unused textures stripped, Light Volumes left out and Debug Mode off.
        /// </summary>
        public static TextureStripperReport ProcessMaterials(IList<GameObject> roots, string label, bool stripTextures, bool leaveOutLightVolumes, IEnumerable<GameObject> animationRoots = null) {
            var settings = BuildTextureStripperSettings.instance;
            var report = new TextureStripperReport();
            List<GameObject> validRoots = roots.Where(r => r != null).ToList();
            if (validRoots.Count == 0) return report;

            HashSet<string> animatedProperties = stripTextures && settings.CheckAnimations ? GetAnimatedPropertyNames(animationRoots ?? validRoots) : null;
            Dictionary<Material, Shader> geometryMaterials = FindGeometryMaterials(validRoots, report.SwappedGeometryMaterials);
            var noUnusedTextures = new List<UnusedTextureInfo>();

            var materialMap = new Dictionary<Material, Material>();
            var copiedMaterials = new Dictionary<Material, List<UnusedTextureInfo>>();
            var checkedMaterials = new HashSet<Material>();

            foreach (GameObject root in validRoots) {
                foreach (Renderer renderer in root.GetComponentsInChildren<Renderer>(true)) {
                    report.TotalRenderersChecked++;
                    foreach (Material mat in renderer.sharedMaterials) {
                        if (mat == null || !checkedMaterials.Add(mat)) continue;
                        if (!MochieShaderStripRules.IsMochieMaterial(mat)) continue;

                        Material target = mat;
                        List<UnusedTextureInfo> unusedList = stripTextures ? MochieShaderStripRules.GetUnusedTextures(mat, animatedProperties, settings.StripZeroValueFeatures) : noUnusedTextures;
                        bool leaveOutLightVolumesHere = leaveOutLightVolumes && mat.IsKeywordEnabled(LightVolumesKeyword);
                        bool turnOffDebugModeHere = mat.IsKeywordEnabled(DebugModeKeyword);
                        bool leaveOutWetnessHere = LeavesOutWetness(mat);
                        bool leaveOutFFTHere = LeavesOutFFT(mat);
                        bool useGeometryHere = geometryMaterials.TryGetValue(mat, out Shader geometryShader);
                        if (unusedList.Count > 0 || leaveOutLightVolumesHere || turnOffDebugModeHere || leaveOutWetnessHere || leaveOutFFTHere || useGeometryHere) {
                            target = Object.Instantiate(mat);
                            target.name = mat.name;
                            if (useGeometryHere) {
                                UseShader(target, geometryShader);
                            }
                            foreach (var unused in unusedList) {
                                target.SetTexture(unused.propertyName, null);
                            }
                            if (leaveOutLightVolumesHere) {
                                target.DisableKeyword(LightVolumesKeyword);
                                if (target.HasProperty(LightVolumesToggle)) {
                                    target.SetFloat(LightVolumesToggle, 0);
                                }
                            }
                            if (turnOffDebugModeHere) {
                                target.DisableKeyword(DebugModeKeyword);
                                if (target.HasProperty(DebugModeToggle)) {
                                    target.SetFloat(DebugModeToggle, 0);
                                }
                            }
                            if (leaveOutWetnessHere) {
                                target.SetTexture(WetnessMap, null);
                                target.DisableKeyword(WetnessKeyword);
                            }
                            if (leaveOutFFTHere) {
                                foreach (string map in FFTMaps) {
                                    if (target.HasProperty(map))
                                        target.SetTexture(map, null);
                                }
                                target.DisableKeyword(FFTKeyword);
                            }
                            copiedMaterials[mat] = unusedList;
                        }
                        materialMap[mat] = target;
                    }
                }
            }

            report.TotalMaterialsChecked = checkedMaterials.Count;
            report.MochieMaterialsFound = materialMap.Count;

            if (copiedMaterials.Count > 0) {
                RemapMaterials(validRoots, materialMap);

                report.KeptOriginals = FindStillReferencedOriginals(validRoots, materialMap);
                if (report.KeptOriginals.Count > 0) {
                    // Copy -> original
                    var restore = report.KeptOriginals.ToDictionary(mat => materialMap[mat], mat => mat);
                    RemapMaterials(validRoots, restore);
                    foreach (Material mat in report.KeptOriginals) {
                        materialMap[mat] = mat;
                        copiedMaterials.Remove(mat);
                        if (geometryMaterials.ContainsKey(mat)) {
                            report.KeptGeometryMaterials.Add(mat.name);
                        }
                    }
                    foreach (Material copy in restore.Keys) {
                        Object.DestroyImmediate(copy);
                    }
                }
            }

            foreach (KeyValuePair<Material, List<UnusedTextureInfo>> pair in copiedMaterials) {
                Material mat = pair.Key;
                foreach (var unused in pair.Value) {
                    report.TexturesStrippedCount++;
                    report.StrippedDetails.Add($"[{mat.name}] Stripped '{unused.propertyName}' ({unused.assignedTexture.name}) - Reason: {unused.reason}");
                }
                if (pair.Value.Count > 0) {
                    report.MaterialsModified++;
                }
                if (leaveOutLightVolumes && mat.IsKeywordEnabled(LightVolumesKeyword)) {
                    report.LightVolumeMaterials.Add(mat.name);
                }
                if (mat.IsKeywordEnabled(DebugModeKeyword)) {
                    report.DebugModeMaterials.Add(mat.name);
                }
                if (geometryMaterials.ContainsKey(mat)) {
                    report.GeometryMaterials.Add(mat.name);
                }
                report.CreatedClones.Add(materialMap[mat]);
            }

            LogReport(report, label, settings.LogToConsole);
            return report;
        }

        /// <summary>
        /// Finds unused texture slots on every Mochie material under the given roots without modifying anything.
        /// </summary>
        public static List<MaterialScanResult> FindUnusedTextures(IEnumerable<GameObject> roots, HashSet<string> animatedProperties) {
            bool allowValueRules = BuildTextureStripperSettings.instance.StripZeroValueFeatures;
            var results = new List<MaterialScanResult>();
            var seenMaterials = new HashSet<Material>();

            foreach (GameObject root in roots) {
                if (root == null) continue;
                foreach (Renderer renderer in root.GetComponentsInChildren<Renderer>(true)) {
                    foreach (Material mat in renderer.sharedMaterials) {
                        if (mat == null || !seenMaterials.Add(mat)) continue;
                        if (!MochieShaderStripRules.IsMochieMaterial(mat)) continue;

                        List<UnusedTextureInfo> unused = MochieShaderStripRules.GetUnusedTextures(mat, animatedProperties, allowValueRules);
                        if (unused.Count > 0) {
                            results.Add(new MaterialScanResult { material = mat, unusedTextures = unused });
                        }
                    }
                }
            }
            return results;
        }

        public static HashSet<string> GetAnimatedPropertyNames(GameObject root) {
            return GetAnimatedPropertyNames(new[] { root });
        }

        /// <summary>
        /// Collects the material property names animated by any AnimationClip reachable from the given hierarchies.
        /// </summary>
        public static HashSet<string> GetAnimatedPropertyNames(IEnumerable<GameObject> roots) {
            var animatedProps = new HashSet<string>(StringComparer.Ordinal);
            foreach (AnimationClip clip in CollectClips(roots)) {
                ExtractClipProperties(clip, animatedProps);
            }
            return animatedProps;
        }

        /// <summary>
        /// Every AnimationClip reachable from the given hierarchies.
        /// </summary>
        static HashSet<AnimationClip> CollectClips(IEnumerable<GameObject> roots) {
            var components = new List<Object>();
            var clips = new HashSet<AnimationClip>();

            foreach (GameObject root in roots) {
                if (root == null) continue;
                foreach (Component component in root.GetComponentsInChildren<Component>(true)) {
                    if (component == null) continue;
                    components.Add(component);
                    if (component is Animator animator && animator.runtimeAnimatorController != null) {
                        foreach (AnimationClip clip in animator.runtimeAnimatorController.animationClips) {
                            if (clip != null) clips.Add(clip);
                        }
                    }
                }
            }

            foreach (Object dependency in EditorUtility.CollectDependencies(components.ToArray())) {
                if (dependency is AnimationClip clip) clips.Add(clip);
            }
            return clips;
        }

        /// <summary>
        /// Uber Pro materials whose animations turn on a geometry feature, which get copies on its geometry shader.
        /// </summary>
        static Dictionary<Material, Shader> FindGeometryMaterials(List<GameObject> roots, List<string> swappedGeometryMaterials) {
            var geometryMaterials = new Dictionary<Material, Shader>();
            List<Renderer> allRenderers = roots.SelectMany(root => root.GetComponentsInChildren<Renderer>(true)).ToList();
            List<Renderer> renderers = allRenderers.Where(renderer => renderer.sharedMaterials.Any(mat => mat != null && UberEditor.HasGeometryCopy(mat))).ToList();
            HashSet<AnimationClip> clips = CollectClips(roots);

            var animated = new Dictionary<string, List<KeyValuePair<int, string>>>(StringComparer.Ordinal);
            foreach (AnimationClip clip in clips) {
                foreach (EditorCurveBinding binding in AnimationUtility.GetCurveBindings(clip)) {
                    if (binding.type == null || !typeof(Renderer).IsAssignableFrom(binding.type)) continue;
                    if (!ParseMaterialBinding(binding.propertyName, out int slot, out string property) || !UberEditor.AnimatedGeometryProperties.Contains(property)) continue;
                    AnimationCurve curve = AnimationUtility.GetEditorCurve(clip, binding);
                    if (curve == null || !curve.keys.Any(key => key.value > 0)) continue;
                    if (!animated.TryGetValue(binding.path, out var bindings)) {
                        animated[binding.path] = bindings = new List<KeyValuePair<int, string>>();
                    }
                    bindings.Add(new KeyValuePair<int, string>(slot, property));
                }
            }

            foreach (Renderer renderer in renderers) {
                var bindings = GetAnimationPaths(renderer.transform).Where(animated.ContainsKey).SelectMany(path => animated[path]).ToList();
                Material[] materials = renderer.sharedMaterials;
                for (int i = 0; i < materials.Length; i++) {
                    Material mat = materials[i];
                    if (mat == null || geometryMaterials.ContainsKey(mat) || !UberEditor.HasGeometryCopy(mat)) continue;
                    int slot = i;
                    bool needsGeometry = UberEditor.UsesGeometryShader(mat) || bindings.Any(b => (b.Key < 0 || b.Key == slot) && UberEditor.AnimatesGeometry(mat, b.Value));
                    Shader shader = needsGeometry ? UberEditor.FindGeometryShader(mat) : null;
                    if (shader != null) {
                        geometryMaterials[mat] = shader;
                    }
                }
            }

            var rendererMaterials = new HashSet<Material>(allRenderers.SelectMany(renderer => renderer.sharedMaterials).Where(mat => mat != null));
            var swapped = new HashSet<Material>();
            foreach (AnimationClip clip in clips) {
                foreach (EditorCurveBinding binding in AnimationUtility.GetObjectReferenceCurveBindings(clip)) {
                    if (binding.type == null || !typeof(Renderer).IsAssignableFrom(binding.type) || !ParseMaterialSlot(binding.propertyName, out int slot)) continue;
                    animated.TryGetValue(binding.path, out var bindings);
                    foreach (ObjectReferenceKeyframe key in AnimationUtility.GetObjectReferenceCurve(clip, binding)) {
                        if (!(key.value is Material mat) || rendererMaterials.Contains(mat) || !UberEditor.HasGeometryCopy(mat)) continue;
                        bool needsGeometry = UberEditor.UsesGeometryShader(mat) || (bindings != null && bindings.Any(b => (b.Key < 0 || b.Key == slot) && UberEditor.AnimatesGeometry(mat, b.Value)));
                        if (needsGeometry && swapped.Add(mat)) {
                            swappedGeometryMaterials.Add(mat.name);
                        }
                    }
                }
            }
            return geometryMaterials;
        }

        static bool ParseMaterialSlot(string propertyName, out int slot) {
            slot = -1;
            const string prefix = "m_Materials.Array.data[";
            return propertyName.StartsWith(prefix, StringComparison.Ordinal) && propertyName.EndsWith("]", StringComparison.Ordinal)
                && int.TryParse(propertyName.Substring(prefix.Length, propertyName.Length - prefix.Length - 1), out slot);
        }

        static IEnumerable<string> GetAnimationPaths(Transform transform) {
            for (Transform animated = transform; animated != null; animated = animated.parent) {
                if (animated.GetComponent<Animator>() != null || animated.GetComponent<Animation>() != null) {
                    yield return AnimationUtility.CalculateTransformPath(transform, animated);
                }
            }
        }

        static bool ParseMaterialBinding(string propertyName, out int slot, out string property) {
            slot = -1;
            property = null;
            if (propertyName.StartsWith("material.", StringComparison.Ordinal)) {
                property = propertyName.Substring("material.".Length);
                return true;
            }
            const string data = ".Array.data[";
            int dataIdx = propertyName.IndexOf(data, StringComparison.Ordinal);
            int closeBracket = dataIdx >= 0 ? propertyName.IndexOf(']', dataIdx) : -1;
            if (closeBracket < 0 || closeBracket + 2 >= propertyName.Length) return false;
            if (!int.TryParse(propertyName.Substring(dataIdx + data.Length, closeBracket - dataIdx - data.Length), out slot)) {
                slot = -1;
                return false;
            }
            property = propertyName.Substring(closeBracket + 2);
            return true;
        }

        static void UseShader(Material copy, Shader shader) {
#if UNITY_2022_1_OR_NEWER
            if (copy.parent != null) {
                copy.parent = null;
            }
#endif
            string[] emptyTextures = copy.GetTexturePropertyNames().Where(name => copy.HasProperty(name) && copy.GetTexture(name) == null).ToArray();
            int queue = copy.renderQueue;
            string renderType = copy.GetTag("RenderType", false);
            copy.shader = shader;
            copy.renderQueue = queue;
            copy.SetOverrideTag("RenderType", renderType);
            foreach (string name in emptyTextures) {
                copy.SetTexture(name, null);
            }
        }

        /// <summary>
        /// Swaps the materials on every renderer under the given roots and in the scene descriptor's Dynamic Materials list.
        /// </summary>
        static void RemapMaterials(List<GameObject> roots, Dictionary<Material, Material> materialMap) {
            foreach (GameObject root in roots) {
                foreach (Renderer renderer in root.GetComponentsInChildren<Renderer>(true)) {
                    Material[] sharedMaterials = renderer.sharedMaterials;
                    bool rendererModified = false;
                    for (int i = 0; i < sharedMaterials.Length; i++) {
                        Material mat = sharedMaterials[i];
                        if (mat != null && materialMap.TryGetValue(mat, out Material target) && target != mat) {
                            sharedMaterials[i] = target;
                            rendererModified = true;
                        }
                    }
                    if (rendererModified) {
                        renderer.sharedMaterials = sharedMaterials;
                    }
                }
#if VRC_SDK_VRCSDK3
                foreach (VRC.SDKBase.VRC_SceneDescriptor descriptor in root.GetComponentsInChildren<VRC.SDKBase.VRC_SceneDescriptor>(true)) {
                    List<Material> dynamicMaterials = descriptor.DynamicMaterials;
                    if (dynamicMaterials == null) continue;
                    for (int i = 0; i < dynamicMaterials.Count; i++) {
                        Material mat = dynamicMaterials[i];
                        if (mat != null && materialMap.TryGetValue(mat, out Material target)) {
                            dynamicMaterials[i] = target;
                        }
                    }
                }
#endif
            }
        }

        /// <summary>
        /// Originals that something besides the swapped renderer slots still references.
        /// </summary>
        static List<Material> FindStillReferencedOriginals(List<GameObject> roots, Dictionary<Material, Material> materialMap) {
            var originals = new HashSet<Material>(materialMap.Where(pair => pair.Value != pair.Key).Select(pair => pair.Key));
            var components = roots.SelectMany(root => root.GetComponentsInChildren<Component>(true))
                                  .Where(component => component != null)
                                  .Cast<Object>()
                                  .ToArray();
            var stillReferenced = new List<Material>();
            foreach (Object dependency in EditorUtility.CollectDependencies(components)) {
                if (dependency is Material mat && originals.Remove(mat)) {
                    stillReferenced.Add(mat);
                }
            }
            return stillReferenced;
        }

        static void LogReport(TextureStripperReport report, string label, bool logToConsole) {
            if (logToConsole && report.TexturesStrippedCount > 0) {
                Debug.Log($"<color=#66c2ff>[Mochie Texture Stripper]</color> Stripped <b>{report.TexturesStrippedCount}</b> unused texture references across <b>{report.MaterialsModified}</b> Mochie materials on {label}. Original project assets were untouched.\n{string.Join("\n", report.StrippedDetails)}");
            }
            if (logToConsole && report.LightVolumeMaterials.Count > 0) {
                Debug.Log($"<color=#66c2ff>[Mochie Shaders]</color> Left Light Volumes out of <b>{report.LightVolumeMaterials.Count}</b> Mochie materials on {label}, since it has no Light Volumes. Original project assets were untouched.\n{string.Join("\n", report.LightVolumeMaterials)}");
            }
            if (logToConsole && report.DebugModeMaterials.Count > 0) {
                Debug.Log($"<color=#66c2ff>[Mochie Shaders]</color> Turned Debug Mode off on <b>{report.DebugModeMaterials.Count}</b> Mochie materials on {label}. Original project assets were untouched.\n{string.Join("\n", report.DebugModeMaterials)}");
            }
            if (logToConsole && report.GeometryMaterials.Count > 0) {
                Debug.Log($"<color=#66c2ff>[Mochie Shaders]</color> Put <b>{report.GeometryMaterials.Count}</b> Uber Pro materials on {label} on its geometry shader, since an animation turns on a feature that needs it, or they're variants of a material without it. Original project assets were untouched.\n{string.Join("\n", report.GeometryMaterials)}");
            }
            if (report.SwappedGeometryMaterials.Count > 0) {
                Debug.LogWarning($"[Mochie Shaders] <b>{report.SwappedGeometryMaterials.Count}</b> Uber Pro materials that animations swap in on {label} need its geometry shader but aren't on it, so the features that need it won't show on them. Turn the features on in these materials (in the parent of a material variant) and animate their strength instead.\n{string.Join("\n", report.SwappedGeometryMaterials)}");
            }
            if (report.KeptGeometryMaterials.Count > 0) {
                Debug.LogWarning($"[Mochie Shaders] <b>{report.KeptGeometryMaterials.Count}</b> Uber Pro materials on {label} stay off the geometry shader their animations need, since something other than a renderer also uses them, so the features those animations turn on won't show. Turn the features on in these materials and animate their strength instead.\n{string.Join("\n", report.KeptGeometryMaterials)}");
            }
            List<string> keptDebugMode = report.KeptOriginals.Where(mat => mat.IsKeywordEnabled(DebugModeKeyword)).Select(mat => mat.name).ToList();
            if (keptDebugMode.Count > 0) {
                Debug.LogWarning($"[Mochie Shaders] <b>{keptDebugMode.Count}</b> Mochie materials on {label} still have Debug Mode on in the build, since something other than a renderer also uses them. Turn Debug Mode off on them before uploading.\n{string.Join("\n", keptDebugMode)}");
            }
            if (logToConsole && report.KeptOriginals.Count > 0) {
                Debug.Log($"<color=#66c2ff>[Mochie Texture Stripper]</color> Kept <b>{report.KeptOriginals.Count}</b> Mochie materials on {label} as they are, since something other than a renderer also uses them (for example a script, an animation material swap or a prefab). They ship either way, and whatever uses them has to see the material the renderer draws.\n{string.Join("\n", report.KeptOriginals.Select(mat => mat.name))}");
            }
        }

        private static void ExtractClipProperties(AnimationClip clip, HashSet<string> propSet) {
            if (clip == null) return;

            // Float / Color curve bindings
            foreach (var binding in AnimationUtility.GetCurveBindings(clip)) {
                ParseBindingPropertyName(binding.propertyName, propSet);
            }

            // Object reference curve bindings
            foreach (var binding in AnimationUtility.GetObjectReferenceCurveBindings(clip)) {
                ParseBindingPropertyName(binding.propertyName, propSet);
            }
        }

        private static void ParseBindingPropertyName(string propertyName, HashSet<string> propSet) {
            if (string.IsNullOrEmpty(propertyName)) return;

            // Material animation paths: material._Prop, m_Materials.Array.data[0]._Prop, materials.Array.data[0]._Prop
            string prop = null;
            if (propertyName.StartsWith("material.", StringComparison.Ordinal)) {
                prop = propertyName.Substring("material.".Length);
            }
            else {
                int dataIdx = propertyName.IndexOf(".Array.data[", StringComparison.Ordinal);
                if (dataIdx >= 0) {
                    int closeBracket = propertyName.IndexOf(']', dataIdx);
                    if (closeBracket >= 0 && closeBracket + 2 < propertyName.Length) {
                        prop = propertyName.Substring(closeBracket + 2);
                    }
                }
            }

            if (string.IsNullOrEmpty(prop)) return;

            // Add the exact raw property
            propSet.Add(prop);

            // Strip RGBA / XYZW component suffixes
            int dotIdx = prop.LastIndexOf('.');
            if (dotIdx > 0) {
                string baseProp = prop.Substring(0, dotIdx);
                propSet.Add(baseProp);
                prop = baseProp;
            }

            // A texture scale/offset animation also protects the base texture
            if (prop.EndsWith("_ST", StringComparison.Ordinal) && prop.Length > 3) {
                propSet.Add(prop.Substring(0, prop.Length - 3));
            }
        }
    }

    #region Scene Build Hook
    /// <summary>
    /// Unity / VRChat world scene build pipeline hook. Runs for every scene being built.
    /// </summary>
    public class BuildTextureStripperSceneProcess : IProcessSceneWithReport {
        public int callbackOrder => -100;

        public void OnProcessScene(Scene scene, BuildReport report) {
            if (EditorApplication.isPlayingOrWillChangePlaymode && !BuildPipeline.isBuildingPlayer) {
                return;
            }

            GameObject[] roots = scene.GetRootGameObjects();
            bool stripTextures = BuildTextureStripperSettings.instance.StripOnBuild;
            bool leaveOutLightVolumes = IsWorldWithoutLightVolumes(scene, roots);
            if (!stripTextures && !leaveOutLightVolumes && !BuildTextureStripper.HasDebugModeMaterials(roots) && !BuildTextureStripper.HasMobileWetnessMaterials(roots)
                && !BuildTextureStripper.HasUberProMaterials(roots)) {
                return;
            }

            try {
                BuildTextureStripper.ProcessMaterials(roots, $"scene '{scene.name}'", stripTextures, leaveOutLightVolumes);
            }
            catch (Exception ex) {
                Debug.LogError($"[Mochie Texture Stripper] Error during build scene preprocessing: {ex}");
            }
        }

        static bool IsWorldWithoutLightVolumes(Scene scene, GameObject[] roots) {
#if VRC_SDK_VRCSDK3
            if (!roots.Any(root => root.GetComponentInChildren<VRC.SDKBase.VRC_SceneDescriptor>(true) != null)) {
                return false;
            }
            foreach (GameObject root in roots) {
                foreach (MonoBehaviour behaviour in root.GetComponentsInChildren<MonoBehaviour>(true)) {
                    if (behaviour != null && IsLightVolumesType(behaviour.GetType())) {
                        return false;
                    }
                }
            }
            if (!string.IsNullOrEmpty(scene.path)) {
                foreach (string dependency in AssetDatabase.GetDependencies(scene.path, true)) {
                    if (dependency.EndsWith(".cs", StringComparison.OrdinalIgnoreCase) && IsLightVolumesType(AssetDatabase.LoadAssetAtPath<MonoScript>(dependency)?.GetClass())) {
                        return false;
                    }
                }
            }
            return true;
#else
            return false;
#endif
        }

        static bool IsLightVolumesType(Type type) {
            return type != null && type.Namespace != null && type.Namespace.StartsWith("VRCLightVolumes", StringComparison.Ordinal);
        }
    }
    #endregion
}
