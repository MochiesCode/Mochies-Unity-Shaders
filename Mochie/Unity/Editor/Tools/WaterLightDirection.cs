using System;
using System.Collections.Generic;
using System.Reflection;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

namespace Mochie {

    // The sun the lightmaps were baked with, for the water's maps and its sky
    public static class WaterLightDirection {

        static Type bakeryDirectLight;
        static FieldInfo bakeryIntensity, bakeryColor, bakeryToIndirect;
        static bool bakeryLookedUp;

        [InitializeOnLoadMethod]
        static void SyncAfterLightmapBakes(){
            Lightmapping.bakeCompleted += SyncOpenScenes;
            foreach (Type type in TypeCache.GetTypesDerivedFrom<EditorWindow>()){
                if (type.Name != "ftRenderLightmap")
                    continue;
                EventInfo finished = type.GetEvent("OnFinishedFullRender", BindingFlags.Public | BindingFlags.Static);
                if (finished != null && finished.EventHandlerType == typeof(EventHandler))
                    finished.AddEventHandler(null, new EventHandler((sender, args) => SyncOpenScenes()));
                break;
            }
        }

        public static void SyncScene(Scene scene){
            if (!scene.isLoaded)
                return;
            var waters = new HashSet<Material>();
            foreach (GameObject root in scene.GetRootGameObjects()){
                foreach (Renderer renderer in root.GetComponentsInChildren<Renderer>(true)){
                    foreach (Material mat in renderer.sharedMaterials){
                        if (UnderwaterWaterLink.IsWater(mat))
                            waters.Add(mat);
                    }
                }
            }
            SetBakedSun(waters);
        }

        // When the bake holds the sun's own light, the water takes it out of the probes' and volumes' sky, since a realtime light brings that sun too.
        // w is the sun's brightness, which lightmaps hold where it isn't shadowed, so they can shadow the realtime sun
        public static void SetBakedSun(IEnumerable<Material> waters){
            bool sunFound = TryGetBakedSun(out Vector3 toSun, out bool directBaked, out float brightness);
            Vector4 bakedSun = sunFound && directBaked && brightness > 0 ? new Vector4(toSun.x, toSun.y, toSun.z, brightness) : Vector4.zero;
            foreach (Material mat in waters){
                if (mat == null || !mat.HasProperty("_BakedSunDir") || (EditorUtility.IsPersistent(mat) && !AssetDatabase.IsOpenForEdit(mat)))
                    continue;
                if (((Vector4)mat.GetVector("_BakedSunDir") - bakedSun).sqrMagnitude >= 1e-10f)
                    mat.SetVector("_BakedSunDir", bakedSun);
            }
        }

        public static bool TryGetBakedSun(out Vector3 toSun) => TryGetBakedSun(out toSun, out _, out _);

        // directBaked: the sun's own light is baked into the lightmaps, probes and volumes, not only its bounces. brightness: the luminance
        // of its linear color x intensity, as the bake holds it
        public static bool TryGetBakedSun(out Vector3 toSun, out bool directBaked, out float brightness){
            toSun = Vector3.zero;
            directBaked = false;
            brightness = 0;
            Transform sun = null;
            float brightest = 0;
            Type bakeryType = GetBakeryDirectLightType();
            if (bakeryType != null){
                foreach (UnityEngine.Object obj in UnityEngine.Object.FindObjectsOfType(bakeryType)){
                    var light = (Behaviour)obj;
                    float intensity = bakeryIntensity != null ? (float)bakeryIntensity.GetValue(light) : 1;
                    if (light.isActiveAndEnabled && intensity > brightest){
                        sun = light.transform;
                        brightest = intensity;
                        directBaked = IsBakeryDirectBaked(light);
                        Color color = bakeryColor != null ? (Color)bakeryColor.GetValue(light) : Color.white;
                        brightness = GetLuminance(color.linear * intensity);
                    }
                }
            }
            if (sun == null){
                if (IsBakedSun(RenderSettings.sun)){
                    sun = RenderSettings.sun.transform;
                    directBaked = RenderSettings.sun.lightmapBakeType == LightmapBakeType.Baked;
                    brightness = GetBrightness(RenderSettings.sun);
                }
                else {
                    foreach (Light light in UnityEngine.Object.FindObjectsOfType<Light>()){
                        if (IsBakedSun(light) && light.intensity > brightest){
                            sun = light.transform;
                            brightest = light.intensity;
                            directBaked = light.lightmapBakeType == LightmapBakeType.Baked;
                            brightness = GetBrightness(light);
                        }
                    }
                }
            }
            if (sun == null)
                return false;
            toSun = -sun.forward;
            return true;
        }

        static bool IsTrue(FieldInfo field, object obj) => field != null && (bool)field.GetValue(obj);

        static float GetLuminance(Color color) => color.r * 0.2126f + color.g * 0.7152f + color.b * 0.0722f;

        static float GetBrightness(Light light) =>
            GetLuminance(GraphicsSettings.lightsUseLinearIntensity ? light.color.linear * light.intensity : (light.color * light.intensity).linear);

        // Bakery's render mode (ftRenderLightmap.RenderMode, kept on the scene's !ftraceLightmaps): Full Lighting (0) and Subtractive (3) bake
        // every light's direct light, Indirect (1) and Shadowmask (2) only a light set to "Direct and indirect" (bakeToIndirect)
        static bool IsBakeryDirectBaked(Behaviour light){
            int mode = GetBakeryRenderMode(light.gameObject.scene) ?? GetBakeryRenderMode(SceneManager.GetActiveScene()) ?? 0;
            return mode == 0 || mode == 3 || ((mode == 1 || mode == 2) && IsTrue(bakeryToIndirect, light));
        }

        static int? GetBakeryRenderMode(Scene scene){
            if (!scene.isLoaded)
                return null;
            foreach (GameObject root in scene.GetRootGameObjects()){
                if (root.name != "!ftraceLightmaps")
                    continue;
                foreach (MonoBehaviour storage in root.GetComponents<MonoBehaviour>()){
                    FieldInfo mode = storage != null ? storage.GetType().GetField("renderSettingsUserRenderMode") : null;
                    if (mode != null && mode.FieldType == typeof(int))
                        return (int)mode.GetValue(storage);
                }
            }
            return null;
        }

        static bool IsBakedSun(Light light) =>
            light != null && light.isActiveAndEnabled && light.type == LightType.Directional && light.lightmapBakeType != LightmapBakeType.Realtime && light.intensity > 0;

        static Type GetBakeryDirectLightType(){
            if (!bakeryLookedUp){
                bakeryLookedUp = true;
                foreach (Type type in TypeCache.GetTypesDerivedFrom<MonoBehaviour>()){
                    if (type.Name == "BakeryDirectLight"){
                        bakeryDirectLight = type;
                        FieldInfo intensity = type.GetField("intensity");
                        bakeryIntensity = intensity != null && intensity.FieldType == typeof(float) ? intensity : null;
                        FieldInfo color = type.GetField("color");
                        bakeryColor = color != null && color.FieldType == typeof(Color) ? color : null;
                        bakeryToIndirect = GetBoolField(type, "bakeToIndirect");
                        break;
                    }
                }
            }
            return bakeryDirectLight;
        }

        static FieldInfo GetBoolField(Type type, string name){
            FieldInfo field = type.GetField(name);
            return field != null && field.FieldType == typeof(bool) ? field : null;
        }

        [InitializeOnLoadMethod]
        static void SyncOnLoad(){
            EditorSceneManager.sceneOpened += (scene, mode) => {
                if (!EditorApplication.isPlayingOrWillChangePlaymode)
                    SyncScene(scene);
            };
            EditorApplication.delayCall += SyncOpenScenes;
        }

        static void SyncOpenScenes(){
            if (EditorApplication.isPlayingOrWillChangePlaymode)
                return;
            for (int s = 0; s < SceneManager.sceneCount; s++)
                SyncScene(SceneManager.GetSceneAt(s));
        }
    }
}
