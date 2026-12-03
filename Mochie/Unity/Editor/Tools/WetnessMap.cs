using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace Mochie {

    // Links surfaces to a water's wetness map. The water makes and fits the map itself (WaterAreaField)
    public static class WetnessMap {

        const string ShaderName = "Hidden/Mochie/Wetness Map";
        const string ProShaderName = "Hidden/Mochie/Wetness Map Pro";
        const string MapTag = "MochieWetnessMap";
        const string WaterTag = "MochieWetnessWater";

        static readonly Dictionary<Material, double> lastApplied = new Dictionary<Material, double>();

        public static bool IsOn(Material water) => UnderwaterWaterLink.IsWater(water) && water.GetInt("_WetnessToggle") == 1;

        public static bool IsSurface(Material mat) => mat != null && mat.HasProperty("_WetnessMap") && mat.HasProperty("_WetnessToggle") && !UnderwaterWaterLink.IsWater(mat);

        public static CustomRenderTexture GetMap(Material water){
            string guid = water != null ? water.GetTag(MapTag, false, "") : "";
            if (guid == "")
                return null;
            string path = AssetDatabase.GUIDToAssetPath(guid);
            return path == "" ? null : AssetDatabase.LoadAssetAtPath<CustomRenderTexture>(path);
        }

        public static Material GetWater(Material surface){
            string guid = surface.GetTag(WaterTag, false, "");
            if (guid == "")
                return null;
            string path = AssetDatabase.GUIDToAssetPath(guid);
            return path == "" ? null : AssetDatabase.LoadAssetAtPath<Material>(path);
        }

        public static void SetWater(Material surface, Material water){
            surface.SetOverrideTag(WaterTag, water != null ? GetGUID(water) : "");
            ApplyToSurface(surface);
            EditorUtility.SetDirty(surface);
        }

        static string GetGUID(UnityEngine.Object asset) => AssetDatabase.AssetPathToGUID(AssetDatabase.GetAssetPath(asset));

        static List<(CustomRenderTexture map, Material water)> maps;

        [InitializeOnLoadMethod]
        static void Hooks(){
            EditorApplication.projectChanged += () => maps = null;
        }

        public static List<Material> GetWaters(){
            if (maps == null){
                maps = new List<(CustomRenderTexture, Material)>();
                var names = new List<string> { ShaderName, ProShaderName };
                var shaders = new List<string>();
                foreach (string name in names){
                    Shader shader = Shader.Find(name);
                    if (shader != null)
                        shaders.Add(AssetDatabase.GetAssetPath(shader));
                }
                foreach (string guid in AssetDatabase.FindAssets("t:CustomRenderTexture")){
                    string path = AssetDatabase.GUIDToAssetPath(guid);
                    // Loading a map starts it, so only wetness maps get loaded
                    if (!AssetDatabase.GetDependencies(path, false).Any(shaders.Contains))
                        continue;
                    var map = AssetDatabase.LoadAssetAtPath<CustomRenderTexture>(path);
                    Material mat = map != null ? map.material : null;
                    if (mat == null || !names.Contains(mat.shader.name))
                        continue;
                    string waterPath = AssetDatabase.GUIDToAssetPath(mat.GetTag(WaterTag, false, ""));
                    Material water = waterPath != "" ? AssetDatabase.LoadAssetAtPath<Material>(waterPath) : null;
                    if (water != null)
                        maps.Add((map, water));
                }
            }
            return maps.Where(m => m.map != null && IsOn(m.water) && GetMap(m.water) == m.map).Select(m => m.water).Distinct().ToList();
        }

        public static bool ShowTab(Material surface) => GetWaters().Count > 0 || surface.GetInt("_WetnessToggle") == 1 || GetWater(surface) != null;

        public static void ApplyToSurface(Material surface){
            if (!IsSurface(surface))
                return;
            Material water = GetWater(surface);
            CustomRenderTexture map = IsOn(water) ? GetMap(water) : null;
            Material mat = map != null ? map.material : null;
            if (mat == null)
                map = null;
            if (surface.GetTexture("_WetnessMap") != map)
                surface.SetTexture("_WetnessMap", map);
            if (mat != null){
                Vector4 area = mat.GetVector("_WetnessMapArea");
                Vector4 uv = new Vector4(1 / area.z, 1 / area.w, -area.x / area.z, -area.y / area.w);
                if (surface.GetVector("_WetnessMapUV") != uv)
                    surface.SetVector("_WetnessMapUV", uv);
                float origin = mat.GetFloat("_WetnessMapOrigin");
                if (surface.GetFloat("_WetnessMapOrigin") != origin)
                    surface.SetFloat("_WetnessMapOrigin", origin);
            }
            bool on = surface.GetInt("_WetnessToggle") == 1 && map != null;
            if (surface.IsKeywordEnabled("_WETNESS_ON") != on)
                MGUI.SetKeyword(surface, "_WETNESS_ON", on);
        }

        public static void ApplyToSurfaceThrottled(Material surface){
            double now = EditorApplication.timeSinceStartup;
            if (lastApplied.TryGetValue(surface, out double last) && now - last < 0.5)
                return;
            lastApplied[surface] = now;
            ApplyToSurface(surface);
        }

        public static void DrawWaterField(Material[] surfaces, GUIContent label){
            List<Material> waters = GetWaters();
            Material current = GetWater(surfaces[0]);
            var names = new List<string> { "None" };
            names.AddRange(waters.Select(w => w.name));
            EditorGUI.showMixedValue = surfaces.Any(s => GetWater(s) != current);
            EditorGUI.BeginChangeCheck();
            int picked = EditorGUILayout.Popup(label, waters.IndexOf(current) + 1, names.ToArray());
            EditorGUI.showMixedValue = false;
            if (EditorGUI.EndChangeCheck()){
                foreach (Material surface in surfaces){
                    Undo.RecordObject(surface, "Wetness Water");
                    SetWater(surface, picked > 0 ? waters[picked - 1] : null);
                }
            }
        }

        public static void PickWater(Material surface){
            if (surface.GetInt("_WetnessToggle") != 1 || GetWater(surface) != null)
                return;
            List<Material> waters = GetWaters();
            if (waters.Count > 0)
                SetWater(surface, waters[0]);
        }
    }
}
