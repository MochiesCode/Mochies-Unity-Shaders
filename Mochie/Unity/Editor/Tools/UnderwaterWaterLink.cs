using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

namespace Mochie {

    // Which materials are water, and the water's depth that the Swimming System shares. The Underwater shaders are stubs
    // for old scenes, since the underwater effects are part of the water
    public static class UnderwaterWaterLink {

        const string ShaderName = "Hidden/Mochie/Underwater";
        const string ProShaderName = "Hidden/Mochie/Underwater Pro";
        const string Tag = "MochieUnderwaterWater";

        public static bool IsUnderwater(Material mat) => mat != null && mat.shader != null && (mat.shader.name == ShaderName || mat.shader.name == ProShaderName);

        public static bool IsWater(Material mat) => mat != null && mat.HasProperty("_StencilWaterRef") && mat.HasProperty("_WaterMap");

        public static bool IsUnderwaterOn(Material water) =>
            IsWater(water) && water.GetInt("_UnderwaterToggle") == 1 && (!water.HasProperty("_DepthEffectsToggle") || water.GetInt("_DepthEffectsToggle") == 1);

        // The water an old Underwater material followed
        public static Material GetWater(Material underwater){
            string guid = underwater.GetTag(Tag, false, "");
            if (string.IsNullOrEmpty(guid))
                return null;
            string path = AssetDatabase.GUIDToAssetPath(guid);
            return string.IsNullOrEmpty(path) ? null : AssetDatabase.LoadAssetAtPath<Material>(path);
        }

        internal static bool WaterCausticsOff(Material water) => water.GetInt("_CausticsToggle") == 0;

        internal static bool GodRaysOn(Material underwater) => MGUI.IsProVersion(underwater) && underwater.GetInt("_GodRaysToggle") == 1;

        internal static Action<Material, float> setSwimmingDepth;
        internal static Action<Scene> fitSwimVolumes;

        public static void ShareDepth(Material water, float depth){
            if (!IsUnderwaterOn(water))
                return;
            if (water.GetFloat("_FalloffDepth") != depth){
                Undo.RecordObject(water, "Water Depth");
                water.SetFloat("_FalloffDepth", depth);
                EditorUtility.SetDirty(water);
            }
            setSwimmingDepth?.Invoke(water, depth);
        }

        public static bool TryGetDepth(Material water, out float depth){
            bool on = IsUnderwaterOn(water);
            depth = on ? water.GetFloat("_FalloffDepth") : 0;
            return on;
        }

        // Old scenes

        static readonly string[] takenFloats = {
            "_FalloffDepth", "_DoFToggle", "_BlurSamples", "_BlurStr", "_Radius", "_Fade", "_BlurDepthAware", "_FogSunGlow", "_FogShade",
            "_ParticlesToggle", "_ParticlesSize", "_ParticlesSpacing", "_ParticlesRange", "_ParticlesFlow", "_ParticlesWobble", "_ParticlesGlitter",
        };
        static readonly string[] takenVectors = { "_ParticlesColor", "_ParticlesCurrent" };
        // The water's own Caustics and Fog toggles turn them on under the water too
        static readonly string[] sharedToggles = { "_CausticsToggle", "_FogToggle" };

        [InitializeOnLoadMethod]
        static void ConvertOldScenes(){
            EditorSceneManager.sceneOpened += (scene, mode) => EditorApplication.delayCall += () => Convert(scene);
            EditorApplication.delayCall += () => {
                for (int s = 0; s < SceneManager.sceneCount; s++)
                    Convert(SceneManager.GetSceneAt(s));
            };
        }

        // An old Underwater object becomes its water's Underwater tab
        static void Convert(Scene scene){
            if (!scene.isLoaded || EditorApplication.isPlayingOrWillChangePlaymode)
                return;
            var turnedOn = new List<string>();
            var turnedOff = new List<string>();
            foreach (GameObject root in scene.GetRootGameObjects()){
                foreach (Renderer renderer in root.GetComponentsInChildren<Renderer>()){
                    Material old = renderer.sharedMaterials.FirstOrDefault(IsUnderwater);
                    if (old == null)
                        continue;
                    Material water = FindOldWater(old, renderer, scene);
                    if (water == null){
                        Debug.LogWarning($"[Mochie Water] '{renderer.name}' is an old Underwater object, which the water's Underwater tab replaces. Tick Underwater on its water's material, then delete this object.", renderer);
                        continue;
                    }
                    // Scenes convert when they open, which can be before the upgrade prompt is answered. A water that hasn't upgraded
                    // yet reads Underwater's default, which is on
                    if (ShaderUpgrader.MochieShaderMaterialAutoUpgrade.NeedsUpgrade(water))
                        ShaderUpgrader.MochieShaderMaterialAutoUpgrade.UpgradeMaterial(water);
                    if (water.GetInt("_UnderwaterToggle") != 1){
                        ShaderUpgrader.MochieShaderMaterialAutoUpgrade.UpgradeMaterial(old);
                        TakeSettings(old, water);
                        turnedOn.Add(water.name);
                        if (water.GetInt("_TransparencyMode") != 2 || (water.HasProperty("_DepthEffectsToggle") && water.GetInt("_DepthEffectsToggle") == 0))
                            Debug.LogWarning($"[Mochie Water] Turned on Underwater for '{water.name}', but it only shows in Grabpass mode with Depth Effects on.", water);
                    }
                    Undo.RecordObject(renderer.gameObject, "Turn On Underwater");
                    renderer.gameObject.SetActive(false);
                    turnedOff.Add(renderer.name);
                }
            }
            if (turnedOff.Count == 0)
                return;
            EditorSceneManager.MarkSceneDirty(scene);
            string on = turnedOn.Count > 0 ? $"Turned on the Underwater tab of {string.Join(", ", turnedOn.Distinct())} and turned" : "Turned";
            Debug.Log($"[Mochie Water] {on} off the old Underwater objects {string.Join(", ", turnedOff)} in '{scene.name}'. The water's Underwater tab replaces them, so they can be deleted.");
        }

        static void TakeSettings(Material underwater, Material water){
            Undo.RecordObject(water, "Turn On Underwater");
            foreach (string name in takenFloats){
                if (underwater.HasProperty(name) && water.HasProperty(name))
                    water.SetFloat(name, underwater.GetFloat(name));
            }
            foreach (string name in takenVectors){
                if (underwater.HasProperty(name) && water.HasProperty(name))
                    water.SetVector(name, underwater.GetVector(name));
            }
            foreach (string name in sharedToggles){
                if (underwater.HasProperty(name) && water.HasProperty(name) && underwater.GetInt(name) != 0)
                    water.SetFloat(name, 1);
            }
            water.SetFloat("_UnderwaterToggle", 1);
            WaterGUI.SetKeywords(water);
            WaterSettings.Sync(water);
            EditorUtility.SetDirty(water);
            AssetDatabase.SaveAssetIfDirty(water);
        }

        static Material FindOldWater(Material old, Renderer underwater, Scene scene){
            Material water = GetWater(old);
            if (IsWater(water))
                return water;

            // From before the link: the water whose surface lies in the object's box
            Bounds box = underwater.bounds;
            float best = 0;
            foreach (GameObject root in scene.GetRootGameObjects()){
                foreach (Renderer renderer in root.GetComponentsInChildren<Renderer>()){
                    Material mat = renderer.sharedMaterials.FirstOrDefault(IsWater);
                    if (mat == null || renderer.shadowCastingMode == ShadowCastingMode.ShadowsOnly)
                        continue;
                    Bounds surface = WaterUnderwater.GetWaterBounds(renderer);
                    if (surface.max.y < box.min.y || surface.max.y > box.max.y + 0.5f)
                        continue;
                    float overlap = Mathf.Max(0, Mathf.Min(surface.max.x, box.max.x) - Mathf.Max(surface.min.x, box.min.x))
                        * Mathf.Max(0, Mathf.Min(surface.max.z, box.max.z) - Mathf.Max(surface.min.z, box.min.z));
                    if (overlap > best){
                        best = overlap;
                        water = mat;
                    }
                }
            }
            return best > 0 ? water : null;
        }
    }

#if VRC_SDK_VRCSDK3
    public class WaterUploadHook : VRC.SDKBase.Editor.BuildPipeline.IVRCSDKBuildRequestedCallback {
        public int callbackOrder => 0;

        public bool OnBuildRequested(VRC.SDKBase.Editor.BuildPipeline.VRCSDKRequestedBuildType requestedBuildType){
            if (requestedBuildType != VRC.SDKBase.Editor.BuildPipeline.VRCSDKRequestedBuildType.Scene)
                return true;
            try {
                for (int s = 0; s < SceneManager.sceneCount; s++){
                    Scene scene = SceneManager.GetSceneAt(s);
                    if (!scene.isLoaded)
                        continue;
                    WaterLightDirection.SyncScene(scene);
                    UnderwaterWaterLink.fitSwimVolumes?.Invoke(scene);
                }
            }
            catch (Exception ex){
                Debug.LogError($"[Mochie Water] Couldn't update the water before the upload: {ex}");
            }
            return true;
        }
    }
#endif
}
