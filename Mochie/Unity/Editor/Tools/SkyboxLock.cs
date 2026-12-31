using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

namespace Mochie {

    // Locked In skyboxes build with their settings baked into a copy of the shader, which draws faster. Only the built scene gets the locked materials
    public class SkyboxLock : IProcessSceneWithReport, IPreprocessBuildWithReport {

        // Before UdonSharp copies its behaviours' fields into Udon
        public int callbackOrder => -200;

        const string LockDefine = "SKYBOX_LOCKED";
        const string TempFolderParent = "Assets";
        const string TempFolderName = "_MochieSkyboxLockTemp";
        const string TempFolder = TempFolderParent + "/" + TempFolderName;
        static readonly Regex includeLine = new Regex(@"^#include\s+""([^""]+)""");
        static readonly Regex declaration = new Regex(@"^(float|half|int|uint|bool)([234]?)\s+(_\w+(?:\s*,\s*_\w+)*)\s*;");
        static readonly Regex shaderName = new Regex(@"Shader\s+""([^""]+)""");
        static readonly Dictionary<string, Shader> shaders = new Dictionary<string, Shader>();
        static readonly List<Material> made = new List<Material>();
        static bool cleaning;

        public void OnPreprocessBuild(BuildReport report) => Prepare();

        // The locked shaders are made as assets before the build, since players load a shader that only exists in memory without its properties
        public static void Prepare(){
            try {
                DeleteTempAssets();
                List<Material> found = new List<Material>{ RenderSettings.skybox };
                for (int i = 0; i < SceneManager.sceneCount; i++){
                    Scene scene = SceneManager.GetSceneAt(i);
                    if (scene.isLoaded)
                        found.AddRange(FindMaterials(scene.GetRootGameObjects()));
                }
                Dictionary<string, string> sources = new Dictionary<string, string>();
                foreach (Material mat in found.Where(IsLockedIn).Distinct()){
                    string source = MakeSource(mat);
                    string key = Hash128.Compute(source).ToString();
                    sources[GetPath(key)] = source.Replace("{key}", key.Substring(0, 8));
                }
                if (sources.Count == 0)
                    return;
                AssetDatabase.CreateFolder(TempFolderParent, TempFolderName);
                foreach (KeyValuePair<string, string> source in sources){
                    File.WriteAllText(source.Key, source.Value);
                    AssetDatabase.ImportAsset(source.Key, ImportAssetOptions.ForceSynchronousImport);
                }
            }
            catch (System.Exception e){
                Debug.LogError($"[Mochie] Couldn't lock in the skybox, so it builds as it is: {e}");
            }
        }

        static IEnumerable<Material> FindMaterials(GameObject[] roots){
            foreach (MonoBehaviour behaviour in roots.SelectMany(root => root.GetComponentsInChildren<MonoBehaviour>(true))){
                if (behaviour == null)
                    continue;
                SerializedProperty property = new SerializedObject(behaviour).GetIterator();
                while (property.Next(property.propertyType == SerializedPropertyType.Generic)){
                    if (property.propertyType == SerializedPropertyType.ObjectReference && property.objectReferenceValue is Material mat)
                        yield return mat;
                }
            }
            foreach (Renderer renderer in roots.SelectMany(root => root.GetComponentsInChildren<Renderer>(true))){
                foreach (Material mat in renderer.sharedMaterials)
                    yield return mat;
            }
        }

        static string GetPath(string key) => $"{TempFolder}/Skybox Locked {key.Substring(0, 8)}.shader";

        public void OnProcessScene(Scene scene, BuildReport report){
            if (EditorApplication.isPlayingOrWillChangePlaymode && !BuildPipeline.isBuildingPlayer)
                return;
            try {
                Lock(scene);
            }
            catch (System.Exception e){
                Debug.LogError($"[Mochie] Couldn't lock in the skybox, so it builds as it is: {e}");
            }
        }

        public static bool IsLockedIn(Material mat){
            return SkyboxMap.IsSkybox(mat) && mat.HasProperty("_BuildMode") && mat.GetFloat("_BuildMode") == 0 && !mat.IsKeywordEnabled("_MOBILE_CUBEMAP_ON")
                && !System.Array.Exists(mat.shaderKeywords, k => k.StartsWith("_DRAW_", System.StringComparison.Ordinal));
        }

        static void Lock(Scene scene){
            Material sky = RenderSettings.skybox;
            GameObject[] roots = scene.GetRootGameObjects();
            SkyboxUpdater[] updaters = roots.SelectMany(root => root.GetComponentsInChildren<SkyboxUpdater>(true)).ToArray();
            if (!IsLockedIn(sky) && !updaters.Any(updater => IsLockedIn(updater.skybox)))
                return;

            // Everything's made before anything in the scene changes
            Dictionary<Object, Object> copies = new Dictionary<Object, Object>();
            Lock(sky, copies);
            foreach (SkyboxUpdater updater in updaters)
                Lock(updater.skybox != null ? updater.skybox : sky, copies);
            List<(SerializedObject obj, string path)> references = new List<(SerializedObject, string)>();
            foreach (MonoBehaviour behaviour in roots.SelectMany(root => root.GetComponentsInChildren<MonoBehaviour>(true))){
                if (behaviour == null)
                    continue;
                SerializedObject obj = new SerializedObject(behaviour);
                SerializedProperty property = obj.GetIterator();
                while (property.Next(property.propertyType == SerializedPropertyType.Generic)){
                    if (property.propertyType != SerializedPropertyType.ObjectReference)
                        continue;
                    Object value = property.objectReferenceValue;
                    if (value is Material mat){
                        Lock(mat, copies);
                        references.Add((obj, property.propertyPath));
                    }
                }
            }
            Renderer[] renderers = roots.SelectMany(root => root.GetComponentsInChildren<Renderer>(true)).ToArray();
            foreach (Material mat in renderers.SelectMany(renderer => renderer.sharedMaterials))
                Lock(mat, copies);
            // Skybox Mobile's build leaves out the cloud textures if the clouds are off, unless the sun light's color comes from them
            foreach (KeyValuePair<Object, Object> copy in copies){
                Material original = (Material)copy.Key, locked = (Material)copy.Value;
                if (!SkyboxMap.IsMobile(original) || original.GetInt("_CloudsToggle") == 1 || updaters.Any(updater => updater.lightMap != null && (updater.skybox != null ? updater.skybox : sky) == original))
                    continue;
                foreach (string property in new[]{ "_CloudMap", "_CloudShapeTex", "_CloudDetailTex" })
                    locked.SetTexture(property, null);
            }

            foreach (SkyboxUpdater updater in updaters){
                Material target = updater.skybox != null ? updater.skybox : sky;
                if (target != null && copies.ContainsKey(target))
                    updater.lockedIn = true;
            }
            if (sky != null && copies.TryGetValue(sky, out Object skyCopy))
                RenderSettings.skybox = (Material)skyCopy;
            foreach ((SerializedObject obj, string path) in references){
                SerializedProperty property = obj.FindProperty(path);
                if (property.objectReferenceValue != null && copies.TryGetValue(property.objectReferenceValue, out Object copy))
                    property.objectReferenceValue = copy;
            }
            foreach (SerializedObject obj in references.Select(reference => reference.obj).Distinct())
                obj.ApplyModifiedPropertiesWithoutUndo();
            foreach (Renderer renderer in renderers){
                Material[] materials = renderer.sharedMaterials;
                bool changed = false;
                for (int i = 0; i < materials.Length; i++){
                    if (materials[i] != null && copies.TryGetValue(materials[i], out Object copy)){
                        materials[i] = (Material)copy;
                        changed = true;
                    }
                }
                if (changed)
                    renderer.sharedMaterials = materials;
            }
        }

        static Material Lock(Material mat, Dictionary<Object, Object> copies){
            if (!IsLockedIn(mat))
                return null;
            if (copies.TryGetValue(mat, out Object done))
                return (Material)done;
            Shader shader = GetShader(mat);
            if (shader == null)
                return null;
            // The sky map keeps the original maps: copies saved in a scene lose their materials when it loads
            Material copy = Copy(mat, shader);
            copies[mat] = copy;
            Debug.Log($"[Mochie] Locked in {mat.name} for this build");
            return copy;
        }

        static Material Copy(Material mat, Shader shader){
            Material copy = new Material(mat){ name = mat.name };
            if (copy.parent != null)
                copy.parent = null;
            string[] keywords = mat.shaderKeywords;
            int queue = copy.renderQueue;
            copy.shader = shader;
            copy.shaderKeywords = keywords;
            copy.renderQueue = queue;
            made.Add(copy);
            return copy;
        }

        // Identical skyboxes share one
        static Shader GetShader(Material mat){
            string key = Hash128.Compute(MakeSource(mat)).ToString();
            if (shaders.TryGetValue(key, out Shader shader) && shader != null)
                return shader;
            shader = AssetDatabase.LoadAssetAtPath<Shader>(GetPath(key));
            if (shader == null){
                Debug.LogWarning($"[Mochie] {mat.name} builds as it is. Skyboxes lock in only in VRChat world builds and player builds");
                return null;
            }
            if (ShaderUtil.ShaderHasError(shader)){
                Debug.LogError($"[Mochie] Couldn't lock in {mat.name}, so it builds as it is");
                return null;
            }
            shaders[key] = shader;
            if (!cleaning){
                cleaning = true;
                EditorApplication.update += CleanUp;
                AssemblyReloadEvents.beforeAssemblyReload += DestroyCopies;
            }
            return shader;
        }

        // The build has written the copies by then. Not delayCall, which waits until the editor has focus again
        static void CleanUp(){
            if (BuildPipeline.isBuildingPlayer)
                return;
            EditorApplication.update -= CleanUp;
            DestroyCopies();
            DeleteTempAssets();
        }

        // A build that stopped early leaves its shaders behind
        [InitializeOnLoadMethod]
        static void CleanUpLeftovers(){
            if (Directory.Exists(TempFolder))
                EditorApplication.update += CleanUp;
        }

        static void DestroyCopies(){
            cleaning = false;
            AssemblyReloadEvents.beforeAssemblyReload -= DestroyCopies;
            foreach (Material mat in made){
                if (mat != null)
                    Object.DestroyImmediate(mat);
            }
            made.Clear();
            shaders.Clear();
        }

        static void DeleteTempAssets(){
            if (AssetDatabase.IsValidFolder(TempFolder))
                AssetDatabase.DeleteAsset(TempFolder);
        }

        // The shader with each setting the include files leave to the lock turned into a constant
        public static string MakeSource(Material mat){
            Shader shader = mat.shader;
            string path = AssetDatabase.GetAssetPath(shader);
            string folder = Path.GetDirectoryName(path).Replace('\\', '/');
            List<(string type, string size, string name)> declarations = new List<(string, string, string)>();
            ReadDeclarations(Path.GetFullPath(path), new HashSet<string>(), declarations);
            Dictionary<string, int> properties = new Dictionary<string, int>();
            for (int i = 0; i < shader.GetPropertyCount(); i++){
                if (shader.GetPropertyType(i) != ShaderPropertyType.Texture)
                    properties[shader.GetPropertyName(i)] = i;
            }
            bool linear = PlayerSettings.colorSpace == ColorSpace.Linear;
            StringBuilder values = new StringBuilder($"\n            #define {LockDefine}\n");
            HashSet<string> written = new HashSet<string>();
            foreach ((string type, string size, string name) in declarations){
                if (!properties.TryGetValue(name, out int index) || !written.Add(name))
                    continue;
                string value = GetValue(mat, shader, index, type, size, linear);
                values.Append(value != null ? $"            static {type}{size} {name} = {value};\n" : $"            {type}{size} {name};\n");
            }

            string source = File.ReadAllText(Path.GetFullPath(path));
            // The copy has no folder of its own
            source = Regex.Replace(source, @"(#include\s+"")([^""]+"")", m => IsProjectPath(m.Groups[2].Value) ? m.Value : $"{m.Groups[1].Value}{folder}/{m.Groups[2].Value}");
            source = shaderName.Replace(source, m => $"Shader \"Hidden/{m.Groups[1].Value} Locked {{key}}\"", 1);
            source = Regex.Replace(source, @"\s*CustomEditor\s+""[^""]*""", "");
            return source.Replace("CGPROGRAM", "CGPROGRAM" + values);
        }

        static bool IsProjectPath(string path) => path.StartsWith("Assets/", System.StringComparison.Ordinal) || path.StartsWith("Packages/", System.StringComparison.Ordinal);

        static void ReadDeclarations(string file, HashSet<string> read, List<(string, string, string)> found){
            if (!read.Add(file) || !File.Exists(file))
                return;
            int depth = 0;
            foreach (string line in File.ReadAllLines(file)){
                string code = line.Split(new[]{ "//" }, System.StringSplitOptions.None)[0].Trim();
                if (depth > 0){
                    if (code.StartsWith("#if", System.StringComparison.Ordinal))
                        depth++;
                    else if (code.StartsWith("#endif", System.StringComparison.Ordinal))
                        depth--;
                    Match match = declaration.Match(code);
                    if (depth > 0 && match.Success){
                        foreach (string name in match.Groups[3].Value.Split(','))
                            found.Add((match.Groups[1].Value, match.Groups[2].Value, name.Trim()));
                    }
                }
                else if (code == $"#if !defined({LockDefine})")
                    depth = 1;
                Match include = includeLine.Match(code);
                if (include.Success){
                    string target = include.Groups[1].Value;
                    ReadDeclarations(Path.GetFullPath(IsProjectPath(target) ? target : Path.Combine(Path.GetDirectoryName(file), target)), read, found);
                }
            }
        }

        // What the shader would get, as HLSL. Null keeps it a uniform
        static string GetValue(Material mat, Shader shader, int index, string type, string size, bool linear){
            string name = shader.GetPropertyName(index);
            ShaderPropertyFlags flags = shader.GetPropertyFlags(index);
            bool gamma = linear && (flags & ShaderPropertyFlags.Gamma) != 0;
            Vector4 value;
            switch (shader.GetPropertyType(index)){
                // HDR colors reach the shader as they are
                case ShaderPropertyType.Color:
                    Color color = mat.GetColor(name);
                    value = linear && ((flags & ShaderPropertyFlags.HDR) == 0 || gamma) ? color.linear : color;
                    break;
                case ShaderPropertyType.Vector:
                    value = mat.GetVector(name);
                    break;
                case ShaderPropertyType.Int:
                    value = new Vector4(mat.GetInteger(name), 0, 0, 0);
                    break;
                default:
                    float number = mat.GetFloat(name);
                    value = new Vector4(gamma ? Mathf.GammaToLinearSpace(number) : number, 0, 0, 0);
                    break;
            }
            int count = size.Length == 0 ? 1 : size[0] - '0';
            string[] parts = new string[count];
            for (int i = 0; i < count; i++){
                float x = value[i];
                if (float.IsNaN(x) || float.IsInfinity(x))
                    return null;
                if (type == "bool")
                    parts[i] = x != 0 ? "true" : "false";
                else if (type == "int" || type == "uint")
                    parts[i] = Mathf.RoundToInt(x).ToString(CultureInfo.InvariantCulture);
                else
                    parts[i] = x.ToString("R", CultureInfo.InvariantCulture);
            }
            return count == 1 ? parts[0] : $"{type}{size}({string.Join(", ", parts)})";
        }
    }

#if VRC_SDK_VRCSDK3
    public class SkyboxLockWorldBuild : VRC.SDKBase.Editor.BuildPipeline.IVRCSDKBuildRequestedCallback {
        public int callbackOrder => 0;

        public bool OnBuildRequested(VRC.SDKBase.Editor.BuildPipeline.VRCSDKRequestedBuildType requestedBuildType){
            if (requestedBuildType == VRC.SDKBase.Editor.BuildPipeline.VRCSDKRequestedBuildType.Scene)
                SkyboxLock.Prepare();
            return true;
        }
    }
#endif
}
