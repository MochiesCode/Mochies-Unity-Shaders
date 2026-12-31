using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using Object = UnityEngine.Object;

namespace Mochie {

    // Gives the scene's lights what the skybox's sun shines on the ground, or its moon at night
    public static class SkyboxLight {

        static Type bakeryDirect, bakerySky;

        [InitializeOnLoadMethod]
        static void FindBakery(){
            bakeryDirect = TypeCache.GetTypesDerivedFrom<MonoBehaviour>().FirstOrDefault(type => type.Name == "BakeryDirectLight");
            bakerySky = TypeCache.GetTypesDerivedFrom<MonoBehaviour>().FirstOrDefault(type => type.Name == "BakerySkyLight");
        }

        public static bool CanMatch(Material mat, Light light) => light != null || GetBakeryLights(bakeryDirect).Count > 0 || GetBakeryLights(bakerySky).Count > 0;

        // The light is the sun, so it isn't turned. It lights the scene by day and the moon light at night
        public static void Match(Material mat, Light light){
            Material copy = new Material(mat);
            if (light != null)
                SkyboxSimple.FollowLight(copy, -light.transform.forward);
            try {
                Read(copy, out Vector3 dir, out bool night, out Color color, out float shadows);
                Undo.SetCurrentGroupName("Match Scene Lights");
                Light moon = Link(mat, light);
                if (light != null){
                    Undo.RecordObjects(moon != null ? new Object[]{ light, moon, moon.transform } : new Object[]{ light }, "Match Scene Lights");
                    SetLights(copy, light, moon, night, color, shadows, GetSunlightLimit(mat));
                    EditorUtility.SetDirty(light);
                    if (moon != null)
                        EditorUtility.SetDirty(moon);
                }
                float discSize = mat.GetFloat(night ? "_MoonSize" : "_SunDiscSize");
                foreach (Behaviour bakery in GetBakeryLights(bakeryDirect)){
                    if (!night || light == null || bakery.transform != light.transform)
                        MatchDirect(bakery, dir, color, shadows, discSize);
                }
                List<Behaviour> skies = GetBakeryLights(bakerySky);
                if (skies.Count > 0 && SkyboxMap.CanMake(mat)){
                    Cubemap cubemap = SkyboxMap.BakeSkylight(mat, copy);
                    foreach (Behaviour bakery in skies)
                        MatchSky(bakery, cubemap);
                }
            }
            finally {
                Object.DestroyImmediate(copy);
            }
        }

        // The sun light lights the scene by day and the moon light at night, like SkyboxUpdater does in-game
        // Cap is the most the sun light's intensity can be, infinite without Sunlight Cap
        static void SetLights(Material mat, Light sun, Light moon, bool night, Color color, float shadows, float cap){
            Light lit = night && moon != null ? moon : sun;
            if (moon != null)
                Turn(moon.transform, SkyboxSimple.GetMoonDirection(mat));
            lit.shadowStrength = Round(shadows);
            SetColor(lit, night && moon == null ? Color.black : color, lit == sun ? cap : float.PositiveInfinity);
            if (moon != null)
                (lit == moon ? sun : moon).intensity = 0;
        }

        const string CapTag = "MochieSunlightCap", CapValueTag = "MochieSunlightCapValue";

        // Sunlight Cap only changes the sun light, not the sky, so the material keeps it in tags. It's on unless the tag says Off, and 1 unless the other tag has a value
        public static bool CapsSunlight(Material mat) => mat.GetTag(CapTag, false, "") != "Off";

        public static float GetSunlightCap(Material mat){
            return float.TryParse(mat.GetTag(CapValueTag, false, ""), NumberStyles.Float, CultureInfo.InvariantCulture, out float cap) ? Mathf.Max(cap, 0) : 1;
        }

        static float GetSunlightLimit(Material mat) => CapsSunlight(mat) ? GetSunlightCap(mat) : float.PositiveInfinity;

        // The linked SkyboxUpdater caps the sun light in-game, so it gets the setting too
        public static void SetSunlightCap(Material mat, bool on, float cap){
            cap = Mathf.Max(cap, 0);
            mat.SetOverrideTag(CapTag, on ? "" : "Off");
            mat.SetOverrideTag(CapValueTag, cap == 1 ? "" : cap.ToString("R", CultureInfo.InvariantCulture));
            EditorUtility.SetDirty(mat);
            SkyboxUpdater updater = FindUpdater(mat, null);
            if (updater == null || (updater.capSunlight == on && updater.sunlightCap == cap))
                return;
            Undo.RecordObject(updater, "Sunlight Cap");
            updater.capSunlight = on;
            updater.sunlightCap = cap;
            EditorUtility.SetDirty(updater);
            if (PrefabUtility.IsPartOfPrefabInstance(updater))
                PrefabUtility.RecordPrefabInstancePropertyModifications(updater);
        }

        static string liveState;
        static double nextLive;

        // In edit mode the linked lights follow the sky too. They aren't undo steps, since they come from the sky
        public static void UpdateLinked(Material mat){
            if (AnimationMode.InAnimationMode() || EditorApplication.timeSinceStartup < nextLive)
                return;
            SkyboxUpdater updater = FindUpdater(mat, null);
            if (updater == null || updater.sun == null || updater.lightMap == null)
                return;
            Light sun = updater.sun, moon = updater.moon;
            bool caps = CapsSunlight(mat);
            float cap = GetSunlightCap(mat);
            string state = $"{mat.ComputeCRC()} {caps} {cap} {sun.transform.rotation} {(moon != null ? moon.GetInstanceID() : 0)}";
            if (state == liveState)
                return;
            liveState = state;
            nextLive = EditorApplication.timeSinceStartup + 0.2;
            string before = Describe(sun) + Describe(moon);
            Read(mat, out _, out bool night, out Color color, out float shadows);
            SetLights(mat, sun, moon, night, color, shadows, caps ? cap : float.PositiveInfinity);
            List<Object> changes = new List<Object>();
            if (Describe(sun) + Describe(moon) != before)
                changes.AddRange(moon != null ? new Object[]{ sun, moon, moon.transform } : new Object[]{ sun });
            // Undo and the material's own changes can leave the updater with other settings
            if (updater.capSunlight != caps || updater.sunlightCap != cap){
                updater.capSunlight = caps;
                updater.sunlightCap = cap;
                changes.Add(updater);
            }
            if (changes.Count == 0)
                return;
            foreach (Object changed in changes){
                EditorUtility.SetDirty(changed);
                if (PrefabUtility.IsPartOfPrefabInstance(changed))
                    PrefabUtility.RecordPrefabInstancePropertyModifications(changed);
            }
            UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(sun.gameObject.scene);
        }

        static string Describe(Light light) => light == null ? "" : $"{light.color} {light.intensity} {light.shadowStrength} {light.transform.rotation} ";

        // Keeps the lights matched in-game: the skybox shader works the sky's light out into a small map, and the scene's SkyboxUpdater reads it. Gives back the moon light
        static Light Link(Material mat, Light light){
            if (light == null || !SkyboxMap.CanMake(mat))
                return null;
            CustomRenderTexture map = GetLightMap(mat);
            SkyboxUpdater updater = FindUpdater(mat, light);
            if (updater == null)
                updater = AddUpdater(light.gameObject);
            if (updater == null)
                return null;
            Undo.RecordObject(updater, "Match Scene Lights");
            updater.sun = light;
            if (updater.moon == null || updater.moon == light)
                updater.moon = MakeMoon(light);
            updater.lightMap = map;
            updater.linearIntensity = GraphicsSettings.lightsUseLinearIntensity;
            updater.capSunlight = CapsSunlight(mat);
            updater.sunlightCap = GetSunlightCap(mat);
            if (RenderSettings.skybox != mat)
                updater.skybox = mat;
            EditorUtility.SetDirty(updater);
            // Their colors have to be plain colors to change in-game
            foreach (Light linked in new[]{ light, updater.moon }){
                if (!linked.useColorTemperature)
                    continue;
                Undo.RecordObject(linked, "Match Scene Lights");
                linked.useColorTemperature = false;
            }
            return updater.moon;
        }

        // Next to the sun light and set up like it, so it lights and shadows the same things
        static Light MakeMoon(Light sun){
            GameObject obj = new GameObject("Moon Light");
            obj.layer = sun.gameObject.layer;
            obj.transform.SetParent(sun.transform.parent, false);
            obj.transform.SetSiblingIndex(sun.transform.GetSiblingIndex() + 1);
            Light moon = obj.AddComponent<Light>();
            moon.type = LightType.Directional;
            moon.lightmapBakeType = LightmapBakeType.Realtime;
            moon.shadows = sun.shadows;
            moon.shadowResolution = sun.shadowResolution;
            moon.shadowBias = sun.shadowBias;
            moon.shadowNormalBias = sun.shadowNormalBias;
            moon.shadowNearPlane = sun.shadowNearPlane;
            moon.cullingMask = sun.cullingMask;
            moon.renderMode = sun.renderMode;
            moon.intensity = 0;
            Undo.RegisterCreatedObjectUndo(obj, "Match Scene Lights");
            return moon;
        }

        public static SkyboxUpdater FindUpdater(Material mat, Light light){
            SkyboxUpdater found = null;
            foreach (SkyboxUpdater updater in Object.FindObjectsOfType<SkyboxUpdater>()){
                if ((updater.skybox != null ? updater.skybox : RenderSettings.skybox) != mat)
                    continue;
                if (found == null || (light != null && (updater.sun == light || updater.gameObject == light.gameObject)))
                    found = updater;
            }
            return found;
        }

        // The linked updater's sun light, else Unity's Sun Source or the brightest directional light that isn't a moon light
        public static Light GetSun(Material mat){
            SkyboxUpdater updater = FindUpdater(mat, null);
            if (updater != null && updater.sun != null)
                return updater.sun;
            Light sun = SkyboxMap.GetSceneSun();
            if (sun != null && updater != null && sun == updater.moon)
                return null;
            return sun;
        }

        // The time settings and presets turn the scene's light, since it's the sun
        public static void TurnSun(Material mat){
            if (RenderSettings.skybox != mat)
                return;
            Light sun = GetSun(mat);
            if (sun == null)
                return;
            Vector3 toSun = SkyboxSimple.GetSunDirection(mat);
            if ((-sun.transform.forward - toSun).sqrMagnitude < 1e-10f)
                return;
            Undo.RecordObject(sun.transform, "Turn Sun");
            sun.transform.rotation = Quaternion.LookRotation(-toSun, Mathf.Abs(toSun.y) > 0.999f ? Vector3.forward : Vector3.up);
        }

        static SkyboxUpdater AddUpdater(GameObject target){
            Type undo = AppDomain.CurrentDomain.GetAssemblies().Select(assembly => assembly.GetType("UdonSharpEditor.UdonSharpUndo")).FirstOrDefault(type => type != null);
            if (undo != null)
                return undo.GetMethod("AddComponent", new[]{ typeof(GameObject), typeof(Type) }).Invoke(null, new object[]{ target, typeof(SkyboxUpdater) }) as SkyboxUpdater;
            return Undo.AddComponent<SkyboxUpdater>(target);
        }

        // Next to the material, drawn a few times a second
        static CustomRenderTexture GetLightMap(Material mat){
            string path = $"{Path.GetDirectoryName(AssetDatabase.GetAssetPath(mat)).Replace('\\', '/')}/{mat.name} Light Map.asset";
            CustomRenderTexture map = AssetDatabase.LoadAssetAtPath<CustomRenderTexture>(path);
            if (map == null){
                Material material = new Material(mat.shader){ name = $"{mat.name} Light" };
                map = new CustomRenderTexture(2, 1, RenderTextureFormat.ARGBFloat, RenderTextureReadWrite.Linear){
                    name = $"{mat.name} Light Map",
                    material = material,
                    shaderPass = 0,
                    updateMode = CustomRenderTextureUpdateMode.Realtime,
                    updatePeriod = 0.2f,
                    initializationMode = CustomRenderTextureUpdateMode.OnLoad,
                    initializationColor = Color.clear,
                    useMipMap = false,
                    filterMode = FilterMode.Point,
                    wrapMode = TextureWrapMode.Clamp
                };
                AssetDatabase.CreateAsset(map, path);
                AssetDatabase.AddObjectToAsset(material, map);
                map.material = material;
            }
            Material light = map.material;
            if (light == null){
                light = AssetDatabase.LoadAllAssetsAtPath(path).OfType<Material>().FirstOrDefault();
                if (light == null){
                    light = new Material(mat.shader){ name = $"{mat.name} Light" };
                    AssetDatabase.AddObjectToAsset(light, map);
                }
                map.material = light;
            }
            // Skybox Mobile has no light pass, so the map keeps the PC skybox
            light.shader = SkyboxMap.GetPCShader(mat);
            light.CopyPropertiesFromMaterial(mat);
            light.shaderKeywords = new[]{ "_DRAW_LIGHT" };
            EditorUtility.SetDirty(light);
            EditorUtility.SetDirty(map);
            AssetDatabase.SaveAssetIfDirty(map);
            return map;
        }

        // The brightest one for every bit of the bitmask, so the others that light the same things don't add up
        static List<Behaviour> GetBakeryLights(Type type){
            List<Behaviour> lights = new List<Behaviour>();
            if (type == null)
                return lights;
            int taken = 0;
            foreach (Behaviour light in Object.FindObjectsOfType(type).OfType<Behaviour>().Where(light => light.isActiveAndEnabled).OrderByDescending(light => GetFloat(light, "intensity"))){
                SerializedProperty bitmask = new SerializedObject(light).FindProperty("bitmask");
                int mask = bitmask != null ? bitmask.intValue : 1;
                if ((mask & taken) != 0)
                    continue;
                taken |= mask;
                lights.Add(light);
            }
            return lights;
        }

        static float GetFloat(Object obj, string name){
            SerializedProperty property = new SerializedObject(obj).FindProperty(name);
            return property != null ? property.floatValue : 0;
        }

        static void Turn(Transform transform, Vector3 dir){
            if (dir.y > -0.02f)
                transform.rotation = Quaternion.LookRotation(-dir, Mathf.Abs(dir.y) > 0.999f ? Vector3.forward : Vector3.up);
        }

        static void MatchDirect(Behaviour bakery, Vector3 dir, Color color, float shadows, float discSize){
            Undo.RecordObject(bakery.transform, "Match Scene Lights");
            Turn(bakery.transform, dir);
            SerializedObject light = new SerializedObject(bakery);
            float max = color.maxColorComponent;
            Set(light, "intensity", property => property.floatValue = Round(max));
            if (max >= 0.0001f)
                Set(light, "color", property => property.colorValue = Normalize(color).gamma);
            // Clouds blur the shadows as much as they fade the realtime light's
            Set(light, "shadowSpread", property => property.floatValue = Round(Mathf.Lerp(0.3f, 0.01f * discSize, Mathf.InverseLerp(0.4f, 1, shadows))));
            light.ApplyModifiedProperties();
        }

        static void MatchSky(Behaviour bakery, Cubemap cubemap){
            Undo.RecordObject(bakery.transform, "Match Scene Lights");
            bakery.transform.rotation = Quaternion.identity;
            SerializedObject light = new SerializedObject(bakery);
            Set(light, "cubemap", property => property.objectReferenceValue = cubemap);
            Set(light, "color", property => property.colorValue = Color.white);
            Set(light, "intensity", property => property.floatValue = 1);
            light.ApplyModifiedProperties();
        }

        static void Set(SerializedObject obj, string name, Action<SerializedProperty> set){
            SerializedProperty property = obj.FindProperty(name);
            if (property != null)
                set(property);
        }

        static void Read(Material mat, out Vector3 dir, out bool night, out Color color, out float shadows){
            Material copy = new Material(mat);
            copy.shader = SkyboxMap.GetPCShader(mat);
            copy.shaderKeywords = new[]{ "_DRAW_LIGHT" };
            RenderTexture old = RenderTexture.active;
            RenderTexture target = RenderTexture.GetTemporary(2, 1, 0, RenderTextureFormat.ARGBFloat, RenderTextureReadWrite.Linear);
            Texture2D pixels = new Texture2D(2, 1, TextureFormat.RGBAFloat, false, true);
            try {
                ShaderUtil.CompilePass(copy, 0, true);
                copy.SetPass(0);
                Graphics.SetRenderTarget(target);
                Graphics.DrawProceduralNow(MeshTopology.Triangles, 3);
                pixels.ReadPixels(new Rect(0, 0, 2, 1), 0, 0);
                Color from = pixels.GetPixel(0, 0);
                dir = new Vector3(from.r, from.g, from.b);
                night = from.a > 0.5f;
                color = pixels.GetPixel(1, 0);
                shadows = color.a;
            }
            finally {
                RenderTexture.active = old;
                RenderTexture.ReleaseTemporary(target);
                Object.DestroyImmediate(pixels);
                Object.DestroyImmediate(copy);
            }
        }

        static void SetColor(Light light, Color color, float cap){
            // Like SkyboxUpdater, since without a shadowed directional light there's no camera depth texture
            if (color.maxColorComponent < 0.0001f){
                light.intensity = 0.002f;
                return;
            }
            if (GraphicsSettings.lightsUseLinearIntensity){
                if (light.useColorTemperature && GraphicsSettings.lightsUseColorTemperature){
                    light.colorTemperature = GetTemperature(color);
                    Color temperature = Mathf.CorrelatedColorTemperatureToRGB(light.colorTemperature);
                    color = new Color(color.r / Mathf.Max(temperature.r, 0.05f), color.g / Mathf.Max(temperature.g, 0.05f), color.b / Mathf.Max(temperature.b, 0.05f));
                }
                light.color = Normalize(color).gamma;
            }
            else {
                color = new Color(Mathf.LinearToGammaSpace(color.r), Mathf.LinearToGammaSpace(color.g), Mathf.LinearToGammaSpace(color.b));
                light.color = Normalize(color);
            }
            light.intensity = Round(SkyboxSimple.CapSunlight(color.maxColorComponent, cap));
        }

        static Color Normalize(Color color) => new Color(color.r / color.maxColorComponent, color.g / color.maxColorComponent, color.b / color.maxColorComponent);

        static float GetTemperature(Color color){
            Vector4 wanted = Normalize(color);
            float best = float.MaxValue, nearest = 6500;
            for (float kelvin = 2000; kelvin <= 20000; kelvin += 50){
                float error = ((Vector4)Normalize(Mathf.CorrelatedColorTemperatureToRGB(kelvin)) - wanted).sqrMagnitude;
                if (error >= best)
                    continue;
                best = error;
                nearest = kelvin;
            }
            return nearest;
        }

        static float Round(float value) => Mathf.Round(value * 1000) / 1000;
    }
}
