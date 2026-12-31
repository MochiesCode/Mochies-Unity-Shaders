using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

namespace Mochie {

    // The area field's CRTs, which the water updates every frame from its surface function. The wetness history has the wetness
    // map's layout and tags, so the wetness tool links Standard and Splat to it like to any wetness map
    public static class WaterAreaField {

        public const string WetnessShaderName = "Hidden/Mochie/Wetness Map";
        public const string WetnessProShaderName = "Hidden/Mochie/Wetness Map Pro";
        const string MapTag = "MochieWetnessMap";
        const string WaterTag = "MochieWetnessWater";
        const int Parts = 4;

        public static List<Scene> GetScenes(Renderer renderer){
            Scene own = renderer.gameObject.scene;
            if (EditorSceneManager.IsPreviewScene(own))
                return new List<Scene> { own };
            var scenes = new List<Scene>();
            for (int s = 0; s < SceneManager.sceneCount; s++){
                Scene scene = SceneManager.GetSceneAt(s);
                if (scene.isLoaded)
                    scenes.Add(scene);
            }
            return scenes;
        }

        // What a CRT's shader takes from the water, its keywords too
        public static void CopyFromWater(Material water, Material crt){
            Shader shader = crt.shader;
            for (int p = 0; p < shader.GetPropertyCount(); p++){
                string name = shader.GetPropertyName(p);
                if (!water.HasProperty(name))
                    continue;
                switch (shader.GetPropertyType(p)){
                    case ShaderPropertyType.Float:
                    case ShaderPropertyType.Range:
                        if (crt.GetFloat(name) != water.GetFloat(name))
                            crt.SetFloat(name, water.GetFloat(name));
                        break;
                    case ShaderPropertyType.Int:
                        if (crt.GetInteger(name) != water.GetInteger(name))
                            crt.SetInteger(name, water.GetInteger(name));
                        break;
                    case ShaderPropertyType.Vector:
                    case ShaderPropertyType.Color:
                        if (crt.GetVector(name) != water.GetVector(name))
                            crt.SetVector(name, water.GetVector(name));
                        break;
                    case ShaderPropertyType.Texture:
                        if (crt.GetTexture(name) != water.GetTexture(name))
                            crt.SetTexture(name, water.GetTexture(name));
                        if ((shader.GetPropertyFlags(p) & ShaderPropertyFlags.NoScaleOffset) == 0){
                            if (crt.GetTextureScale(name) != water.GetTextureScale(name))
                                crt.SetTextureScale(name, water.GetTextureScale(name));
                            if (crt.GetTextureOffset(name) != water.GetTextureOffset(name))
                                crt.SetTextureOffset(name, water.GetTextureOffset(name));
                        }
                        break;
                }
            }
            foreach (string keyword in new[] { "_FFT_ON", "_VERT_FLIPBOOK_ON", "_TIME_VRCHAT_ON", "_TIME_AUDIOLINK_ON" }){
                bool on = water.IsKeywordEnabled(keyword);
                if (crt.IsKeywordEnabled(keyword) != on){
                    if (on)
                        crt.EnableKeyword(keyword);
                    else
                        crt.DisableKeyword(keyword);
                }
            }
        }

        // Only a map made for this water. Materials copied from another water carry that water's tag
        public static CustomRenderTexture GetWetnessMap(Material water){
            string guid = water.GetTag(MapTag, false, "");
            string path = guid != "" ? AssetDatabase.GUIDToAssetPath(guid) : "";
            var map = path != "" ? AssetDatabase.LoadAssetAtPath<CustomRenderTexture>(path) : null;
            string owner = map != null && map.material != null ? map.material.GetTag(WaterTag, false, "") : "";
            return owner != "" && owner == AssetDatabase.AssetPathToGUID(AssetDatabase.GetAssetPath(water)) ? map : null;
        }

        static bool IsPro(Material water) => water.HasProperty("_WaterShoreMap");

        // The water's area: the shore map's with one, else the water's bounds, cut to the surfaces that picked the water
        static Rect GetArea(MeshRenderer water, Material mat, List<Scene> scenes){
            Bounds bounds = water.bounds;
            Rect area = Rect.MinMaxRect(bounds.min.x, bounds.min.z, bounds.max.x, bounds.max.z);
            if (IsPro(mat) && mat.GetVector("_WaterShoreInfo").x > 0){
                Vector4 st = mat.GetVector("_WaterShoreMapUV");
                if (st.x > 0 && st.y > 0)
                    area = new Rect(-st.z / st.x, -st.w / st.y, 1 / st.x, 1 / st.y);
            }
            string guid = AssetDatabase.AssetPathToGUID(AssetDatabase.GetAssetPath(mat));
            bool any = false;
            Bounds surfaces = default;
            foreach (Scene scene in scenes){
                foreach (GameObject root in scene.GetRootGameObjects()){
                    foreach (Renderer renderer in root.GetComponentsInChildren<Renderer>(true)){
                        foreach (Material m in renderer.sharedMaterials){
                            if (m == null || !m.HasProperty("_WetnessMap") || m.HasProperty("_WaterMap") || m.GetTag(WaterTag, false, "") != guid)
                                continue;
                            if (any)
                                surfaces.Encapsulate(renderer.bounds);
                            else
                                surfaces = renderer.bounds;
                            any = true;
                        }
                    }
                }
            }
            if (!any)
                return area;
            Rect over = Rect.MinMaxRect(Mathf.Max(area.xMin, surfaces.min.x), Mathf.Max(area.yMin, surfaces.min.z), Mathf.Min(area.xMax, surfaces.max.x), Mathf.Min(area.yMax, surfaces.max.z));
            return over.width > 0 && over.height > 0 ? over : area;
        }

        // Whether a surface takes its wetness from one of these waters
        internal static bool IsSurface(Renderer renderer, List<Material> waters){
            foreach (Material mat in renderer.sharedMaterials){
                string guid = mat != null ? mat.GetTag(WaterTag, false, "") : "";
                if (guid != "" && waters.Exists(m => m.HasProperty("_WetnessToggle") && m.GetInt("_WetnessToggle") == 1 && AssetDatabase.AssetPathToGUID(AssetDatabase.GetAssetPath(m)) == guid))
                    return true;
            }
            return false;
        }

        static void FitMap(Rect area, int size, out int width, out int height, out Rect fitted){
            float texel = Mathf.Max(area.width, area.height, 0.01f) / size;
            width = Mathf.Max(16, Mathf.CeilToInt(area.width / texel - 0.001f));
            height = Mathf.Max(16, Mathf.CeilToInt(area.height / texel - 0.001f));
            fitted = new Rect(area.center - new Vector2(width, height) * texel * 0.5f, new Vector2(width, height) * texel);
        }

        // The wetness history for each water material with Wetness on. It starts dry, and only a new layout restarts it
        public static void MakeWetness(MeshRenderer water, List<Material> mats, string folder){
            List<Scene> scenes = GetScenes(water);
            var filter = water.GetComponent<MeshFilter>();
            float origin = water.transform.TransformPoint(filter.sharedMesh.bounds.center).y;
            foreach (Material mat in mats){
                if (!mat.HasProperty("_WetnessToggle") || mat.GetInt("_WetnessToggle") != 1)
                    continue;
                FitMap(GetArea(water, mat, scenes), Mathf.Clamp(Mathf.ClosestPowerOfTwo(mat.GetInt("_WetnessMapSize")), 256, 1024), out int width, out int height, out Rect area);
                CustomRenderTexture map = GetWetnessMap(mat);
                bool restart = map == null || map.width != width * Parts + 1 || map.height != height;
                string shaderName = IsPro(mat) ? WetnessProShaderName : WetnessShaderName;
                if (map == null){
                    string path = AssetDatabase.GenerateUniqueAssetPath($"{folder}/{water.name} Wetness Map.asset");
                    map = new CustomRenderTexture(width * Parts + 1, height, RenderTextureFormat.ARGBHalf, RenderTextureReadWrite.Linear);
                    AssetDatabase.CreateAsset(map, path);
                    var made = new Material(Shader.Find(shaderName)) { name = map.name };
                    AssetDatabase.AddObjectToAsset(made, map);
                    map.material = made;
                    Undo.RecordObject(mat, "Bake Water Map");
                    mat.SetOverrideTag(MapTag, AssetDatabase.AssetPathToGUID(path));
                    EditorUtility.SetDirty(mat);
                }
                else if (restart){
                    map.Release();
                    map.width = width * Parts + 1;
                    map.height = height;
                }
                map.name = Path.GetFileNameWithoutExtension(AssetDatabase.GetAssetPath(map));
                if (!map.IsCreated()){
                    map.format = RenderTextureFormat.ARGBHalf;
                    map.useMipMap = false;
                }
                map.wrapMode = TextureWrapMode.Clamp;
                map.filterMode = FilterMode.Bilinear;
                map.doubleBuffered = true;
                map.updateMode = CustomRenderTextureUpdateMode.Realtime;
                map.updatePeriod = 0;
                map.initializationMode = CustomRenderTextureUpdateMode.OnLoad;
                map.initializationSource = CustomRenderTextureInitializationSource.TextureAndColor;
                map.initializationTexture = null;
                Material crt = map.material;
                if (crt.shader.name != shaderName)
                    crt.shader = Shader.Find(shaderName);
                crt.SetOverrideTag(WaterTag, AssetDatabase.AssetPathToGUID(AssetDatabase.GetAssetPath(mat)));
                crt.SetVector("_WetnessMapArea", new Vector4(area.xMin, area.yMin, area.width, area.height));
                crt.SetFloat("_WetnessMapOrigin", origin);
                Matrix4x4 toObject = water.worldToLocalMatrix;
                crt.SetVector("_WaterWorldToObject0", toObject.GetRow(0));
                crt.SetVector("_WaterWorldToObject2", toObject.GetRow(2));
                crt.SetFloat("_WaterHeightScale", water.localToWorldMatrix.m11);
                crt.SetFloat("_WaterHeightOffset", 0);
                CopyFromWater(mat, crt);
                EditorUtility.SetDirty(crt);
                EditorUtility.SetDirty(map);
                if (restart){
                    map.initializationColor = Color.clear;
                    map.Initialize();
                }
                AssetDatabase.SaveAssetIfDirty(map);
                AssetDatabase.SaveAssetIfDirty(mat);
                ApplyToSurfaces(mat, scenes);
            }
        }

        // Surfaces that picked the water through the wetness tool take its map
        internal static void ApplyToSurfaces(Material water, List<Scene> scenes){
            string guid = AssetDatabase.AssetPathToGUID(AssetDatabase.GetAssetPath(water));
            var done = new HashSet<Material>();
            foreach (Material mat in Resources.FindObjectsOfTypeAll<Material>()){
                // Tag first, HasProperty loads every texture of the material
                if (EditorUtility.IsPersistent(mat) && mat.GetTag(WaterTag, false, "") == guid && WetnessMap.IsSurface(mat) && done.Add(mat))
                    WetnessMap.ApplyToSurface(mat);
            }
        }

        static readonly Dictionary<Material, bool> wetnessShown = new Dictionary<Material, bool>();

        // Keeps the wetness history's waves following the water's, and its shader, which older packages switch to their own.
        // The surfaces linked to the water follow its Wetness toggle too, since otherwise only their own inspectors update them
        public static void Sync(Material water){
            if (!water.HasProperty("_WetnessToggle"))
                return;
            bool on = water.GetInt("_WetnessToggle") == 1;
            if (!wetnessShown.TryGetValue(water, out bool shown) || shown != on){
                wetnessShown[water] = on;
                ApplyToSurfaces(water, null);
            }
            if (!on)
                return;
            CustomRenderTexture map = GetWetnessMap(water);
            if (map == null)
                return;
            string shaderName = IsPro(water) ? WetnessProShaderName : WetnessShaderName;
            if (map.material.shader.name != shaderName && Shader.Find(shaderName) != null)
                map.material.shader = Shader.Find(shaderName);
            CopyFromWater(water, map.material);
        }
    }
}
