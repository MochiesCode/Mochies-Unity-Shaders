using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace Mochie {

    [InitializeOnLoad]
    public static class SkyboxMap {

        const string ShaderName = "Mochie/Skybox", ProShaderName = "Mochie/Skybox Pro";
        public const string MobileShaderName = "Mochie/Skybox Mobile";
        const string MapProperty = "_SkyMap";
        const string StateProperty = "_SkyMapState";
        const string RawDepthProperty = "_SkyMapRawDepth";
        const string DepthProperty = "_SkyMapDepth";
        const string GuideProperty = "_SkyMapGuide";
        const string AltoProperty = "_AltoMap";
        const string AuroraProperty = "_AuroraMap";
        const string CubemapProperty = "_MobileCubemap";
        const string Tag = "MochieSkyMap";
        const string AssetTag = "MochieSkyMapAsset";
        const string CubemapTag = "MochieMobileCubemap";
        const int Pictures = 3, StateWidth = 32, DepthSize = 512, GuideWidth = 1792, AuroraSize = 768;

        // All of them are drawn by the skybox's only pass, each with its own keyword
        // A map only has the ones from earlier steps, since they can't read each other in a circle
        static readonly (string property, string keyword, string name, int step)[] maps = {
            (MapProperty, "_DRAW_SKY", "Sky Map", 1),
            (StateProperty, "_DRAW_STATE", "Sky Map State", 0),
            (RawDepthProperty, "_DRAW_RAW_DEPTH", "Sky Map Raw Depth", 1),
            (DepthProperty, "_DRAW_DEPTH", "Sky Map Depth", 2),
            (GuideProperty, "_DRAW_GUIDE", "Sky Map Guide", 3),
            (AltoProperty, "_DRAW_ALTO", "Altocumulus Map", 1),
            (AuroraProperty, "_DRAW_AURORA", "Aurora Map", 1)
        };
        static readonly HashSet<string> pending = new HashSet<string>();
        static readonly HashSet<string> failed = new HashSet<string>();
        static double nextUpdate, nextRedraw;

        // Redrawing the map for every change is slow, so the sky draws every pixel until they stop
        class Change {
            public string content;
            public double time;
            public bool redrawn;
        }

        const double ChangeTime = 0.25, RedrawTime = 0.1;
        const string PreviewName = "Sky Map Preview";
        static readonly Dictionary<Material, Change> changes = new Dictionary<Material, Change>();
        static Material everyPixel;
        static int rendering;
        static bool previewing;

        static SkyboxMap(){
            EditorApplication.update += UpdateSceneSkybox;
            EditorApplication.update += UpdateChanges;
            EditorApplication.playModeStateChanged += OnPlayModeChanged;
            AssemblyReloadEvents.beforeAssemblyReload += FinishChanges;
            Camera.onPreCull += cam => SetRendering(rendering + 1);
            Camera.onPostRender += cam => SetRendering(Mathf.Max(rendering - 1, 0));
            UpdatePreview();
        }

        // Only while a camera renders, so a save never stores it. Mirrors render inside of other cameras
        static void SetRendering(int count){
            bool changed = (count > 0) != (rendering > 0);
            rendering = count;
            if (!changed)
                return;
            foreach (Material mat in changes.Keys){
                if (mat != null)
                    MGUI.SetKeyword(mat, "_CACHED_ON", rendering == 0);
            }
        }

        public static bool IsSkybox(Material mat) => mat != null && mat.shader != null && (mat.shader.name == ShaderName || mat.shader.name == ProShaderName || mat.shader.name == MobileShaderName);

        public static bool IsMobile(Material mat) => mat != null && mat.shader != null && mat.shader.name == MobileShaderName;

        // The PC skybox a Skybox Mobile material came from, which draws its light map and bakes
        public static Shader GetPCShader(Material mat){
            if (!IsMobile(mat))
                return mat.shader;
            Shader shader = MobileShaderSwap.GetPCShader(mat);
            return shader != null ? shader : Shader.Find(ShaderName);
        }

        static bool Wants(Material mat) => !IsMobile(mat) && mat.GetInt("_RenderMode") == 1 && !MGUI.IsMobileBuildTarget();

        // The maps' and the light's own materials, which never get maps of their own
        static bool IsCopy(Material mat) => System.Array.Exists(mat.shaderKeywords, k => k.StartsWith("_DRAW_", System.StringComparison.Ordinal));

        static bool Wants(Material mat, string property){
            switch (property){
                case AltoProperty: return MGUI.IsProVersion(mat) && (mat.GetInt("_AltoToggle") == 1 || ChangesInGame(mat));
                case AuroraProperty: return MGUI.IsProVersion(mat);
                default: return true;
            }
        }

        static readonly HashSet<Material> updated = new HashSet<Material>();
        static double nextUpdated;

        // SkyboxUpdater works out the settings from the Simple ones in-game, and High Clouds can turn on the altocumulus
        public static bool ChangesInGame(Material mat){
            if (EditorApplication.timeSinceStartup > nextUpdated){
                nextUpdated = EditorApplication.timeSinceStartup + 1;
                updated.Clear();
                foreach (SkyboxUpdater updater in Object.FindObjectsOfType<SkyboxUpdater>())
                    updated.Add(updater.skybox != null ? updater.skybox : RenderSettings.skybox);
            }
            return mat.GetFloat("_SettingsMode") == 0 && updated.Contains(mat);
        }

        public static bool CanMake(Material mat) => AssetDatabase.GetAssetPath(mat).StartsWith("Assets/", System.StringComparison.Ordinal);

        static string GetOwner(Material mat) => $"{Tag}:{AssetDatabase.AssetPathToGUID(AssetDatabase.GetAssetPath(mat))}";

        public static bool TryGetMap(Material mat, out CustomRenderTexture map, out CustomRenderTexture state){
            map = mat.GetTexture(MapProperty) as CustomRenderTexture;
            state = mat.GetTexture(StateProperty) as CustomRenderTexture;
            foreach ((string property, string keyword, _, _) in maps){
                if (Wants(mat, property) && (!(mat.GetTexture(property) is CustomRenderTexture texture) || texture.shaderPass != 0 || texture.material == null || texture.material.shader != mat.shader || !texture.material.IsKeywordEnabled(keyword)))
                    return false;
            }
            AssetImporter importer = AssetImporter.GetAtPath(AssetDatabase.GetAssetPath(map));
            return importer != null && importer.userData == GetOwner(mat);
        }

        static void OnPlayModeChanged(PlayModeStateChange change){
            FinishChanges();
            // SkyboxUpdater changes the maps' materials
            Material mat = RenderSettings.skybox;
            if (change == PlayModeStateChange.EnteredEditMode && IsSkybox(mat) && TryGetMap(mat, out CustomRenderTexture map, out _))
                map.material.SetOverrideTag(Tag, "");
        }

        static void UpdateChanges(){
            SetRendering(0);
            if (changes.Count == 0 && !previewing)
                return;
            foreach (Material mat in new List<Material>(changes.Keys)){
                if (mat == null)
                    changes.Remove(mat);
                else
                    Sync(mat);
            }
            UpdatePreview();
            SceneView.RepaintAll();
        }

        static void FinishChanges(){
            foreach (Material mat in new List<Material>(changes.Keys)){
                changes.Remove(mat);
                if (mat != null)
                    Sync(mat, true);
            }
            UpdatePreview();
        }

        // The scene view's sky ignores keywords changed while it renders, so it draws a copy that draws every pixel
        static void UpdatePreview(){
            Material sky = RenderSettings.skybox;
            previewing = sky != null && everyPixel != null && everyPixel.shader == sky.shader && changes.ContainsKey(sky);
            if (previewing){
                everyPixel.CopyPropertiesFromMaterial(sky);
                everyPixel.DisableKeyword("_CACHED_ON");
            }
            foreach (SceneView view in SceneView.sceneViews){
                Camera cam = view != null ? view.camera : null;
                if (cam == null)
                    continue;
                Skybox skybox = cam.GetComponent<Skybox>();
                if (previewing){
                    if (skybox == null){
                        skybox = cam.gameObject.AddComponent<Skybox>();
                        skybox.hideFlags = HideFlags.HideAndDontSave;
                    }
                    skybox.material = everyPixel;
                }
                // Or one left by a reload
                else if (skybox != null && (skybox.material == null || skybox.material.name == PreviewName))
                    Object.DestroyImmediate(skybox);
            }
        }

        // Compiles it in the background the first time
        static bool CanDrawEveryPixel(Material mat){
            if (everyPixel == null || everyPixel.shader != mat.shader)
                everyPixel = new Material(mat.shader){ name = PreviewName, hideFlags = HideFlags.HideAndDontSave };
            everyPixel.shaderKeywords = mat.shaderKeywords;
            everyPixel.DisableKeyword("_CACHED_ON");
            if (ShaderUtil.IsPassCompiled(everyPixel, 0))
                return true;
            if (!ShaderUtil.anythingCompiling){
                bool allowed = ShaderUtil.allowAsyncCompilation;
                ShaderUtil.allowAsyncCompilation = true;
                ShaderUtil.CompilePass(everyPixel, 0);
                ShaderUtil.allowAsyncCompilation = allowed;
            }
            return false;
        }

        // Whether to redraw the map for a change now
        static bool CanRedraw(Material mat, string content){
            double now = EditorApplication.timeSinceStartup;
            if (EditorApplication.isPlaying || !CanDrawEveryPixel(mat)){
                if (now < nextRedraw)
                    return false;
                nextRedraw = now + 0.1;
                return true;
            }
            if (!changes.TryGetValue(mat, out Change change))
                changes[mat] = change = new Change();
            if (change.content != content){
                change.content = content;
                change.time = now;
                change.redrawn = false;
                UpdatePreview();
            }
            return now - change.time > ChangeTime;
        }

        // Keeps the map's own material the same as the skybox's
        public static void Sync(Material mat) => Sync(mat, false);

        static void Sync(Material mat, bool finish){
            if (IsCopy(mat))
                return;
            SkyboxEditor.SetTextures(mat);
            SyncMobileCubemap(mat);
            bool wants = Wants(mat);
            bool made = TryGetMap(mat, out CustomRenderTexture map, out CustomRenderTexture state);
            if (wants && !made)
                made = Link(mat) && TryGetMap(mat, out map, out state);
            MGUI.SetKeyword(mat, "_CACHED_ON", wants && made);
            foreach ((string property, _, _, _) in maps){
                if (!wants || !Wants(mat, property))
                    Unlink(mat, property);
            }
            if (!wants || !made)
                changes.Remove(mat);
            if (!wants)
                return;
            if (!made){
                if (!SkyboxEditor.IsPreset(mat) || RenderSettings.skybox == mat)
                    Queue(mat);
                return;
            }
            string content = mat.ComputeCRC().ToString();
            if (map.material.GetTag(Tag, false, "") != content){
                if (finish || CanRedraw(mat, content)){
                    Redraw(mat, map, state, content);
                    if (changes.TryGetValue(mat, out Change drawn)){
                        drawn.time = EditorApplication.timeSinceStartup;
                        drawn.redrawn = true;
                    }
                }
            }
            else if (changes.TryGetValue(mat, out Change done) && (!done.redrawn || EditorApplication.timeSinceStartup - done.time > RedrawTime))
                changes.Remove(mat);
        }

        static void Redraw(Material mat, CustomRenderTexture map, CustomRenderTexture state, string content){
            float restart = (state.material.GetFloat("_SkyMapRestart") + 1) % 1000;
            foreach ((string property, _, _, _) in maps){
                if (!Wants(mat, property) || !(mat.GetTexture(property) is CustomRenderTexture texture))
                    continue;
                Copy(mat, texture.material, property, read => Wants(mat, read) ? mat.GetTexture(read) : null);
                (int width, int height) = GetSize(mat, property);
                if (texture.width == width && texture.height == height && texture.format == GetFormat(property))
                    continue;
                texture.Release();
                texture.width = width;
                texture.height = height;
                texture.format = GetFormat(property);
                EditorUtility.SetDirty(texture);
            }
            map.material.SetOverrideTag(Tag, content);
            // Initializing the state leaves it empty for a frame, so the tile drawn then is black
            state.material.SetFloat("_SkyMapRestart", restart);
        }

        // Builds leave out a map the material doesn't reference
        static void Unlink(Material mat, string property){
            if (!mat.HasProperty(property) || mat.GetTexture(property) == null)
                return;
            mat.SetTexture(property, null);
            EditorUtility.SetDirty(mat);
        }

        static bool Link(Material mat){
            string path = AssetDatabase.GUIDToAssetPath(mat.GetTag(AssetTag, false, ""));
            AssetImporter importer = string.IsNullOrEmpty(path) ? null : AssetImporter.GetAtPath(path);
            if (importer == null || importer.userData != GetOwner(mat))
                return false;
            foreach (Object asset in AssetDatabase.LoadAllAssetsAtPath(path)){
                if (!(asset is CustomRenderTexture texture) || texture.material == null)
                    continue;
                foreach ((string property, string keyword, _, _) in maps){
                    if (Wants(mat, property) && texture.material.IsKeywordEnabled(keyword))
                        mat.SetTexture(property, texture);
                }
            }
            EditorUtility.SetDirty(mat);
            return true;
        }

        static void Copy(Material mat, Material copy, string map, System.Func<string, Texture> getMap){
            (_, string keyword, _, int step) = System.Array.Find(maps, m => m.property == map);
            copy.CopyPropertiesFromMaterial(mat);
            foreach ((string property, _, _, int earlier) in maps){
                if (copy.HasProperty(property))
                    copy.SetTexture(property, earlier < step ? getMap(property) : null);
            }
            copy.SetTexture(CubemapProperty, null);
            copy.DisableKeyword("_CACHED_ON");
            copy.EnableKeyword(keyword);
            EditorUtility.SetDirty(copy);
        }

        static (int, int) GetSize(Material mat, string property){
            int size = Mathf.Clamp(mat.GetInt("_SkyMapSize"), 256, 4096);
            switch (property){
                case StateProperty: return (StateWidth, 1);
                case RawDepthProperty: return (DepthSize, DepthSize);
                case DepthProperty: return (DepthSize * Pictures, DepthSize * 2);
                case GuideProperty: return (GuideWidth, DepthSize);
                case AuroraProperty: return (AuroraSize, AuroraSize);
                default: return (size * Pictures, size);
            }
        }

        static void Queue(Material mat){
            string path = AssetDatabase.GetAssetPath(mat);
            if (!CanMake(mat) || failed.Contains(path) || pending.Contains(path))
                return;
            if (pending.Count == 0)
                EditorApplication.delayCall += MakePending;
            pending.Add(path);
        }

        static void MakePending(){
            List<string> paths = new List<string>(pending);
            pending.Clear();
            foreach (string path in paths){
                Material mat = AssetDatabase.LoadAssetAtPath<Material>(path);
                if (!IsSkybox(mat) || !Wants(mat) || TryGetMap(mat, out _, out _))
                    continue;
                try {
                    Make(mat);
                    AssetDatabase.SaveAssetIfDirty(mat);
                }
                catch (System.Exception e){
                    failed.Add(path);
                    Debug.LogError($"[Mochie] Couldn't make the sky map of {path}: {e.Message}", mat);
                }
            }
        }

        static string GetSavePath(Material mat){
            // Replaces the one it has
            if (Link(mat))
                return AssetDatabase.GUIDToAssetPath(mat.GetTag(AssetTag, false, ""));
            string path = $"{Path.GetDirectoryName(AssetDatabase.GetAssetPath(mat)).Replace('\\', '/')}/{mat.name} Sky Map.asset";
            AssetImporter importer = AssetImporter.GetAtPath(path);
            if (importer != null && importer.userData != GetOwner(mat))
                path = AssetDatabase.GenerateUniqueAssetPath(path);
            return path;
        }

        public static void Make(Material mat){
            if (!CanMake(mat))
                return;
            string path = GetSavePath(mat);
            List<(CustomRenderTexture texture, Material material, string property)> made = new List<(CustomRenderTexture, Material, string)>();
            foreach ((string property, _, string name, _) in maps){
                if (!Wants(mat, property))
                    continue;
                Material material = new Material(mat.shader){ name = $"{name} Material" };
                made.Add((MakeTexture(mat, property, name, material), material, property));
            }
            foreach ((_, Material material, string property) in made)
                Copy(mat, material, property, read => made.Find(m => m.property == read).texture);

            CustomRenderTexture main = made[0].texture;
            AssetDatabase.DeleteAsset(path);
            AssetDatabase.CreateAsset(main, path);
            foreach ((CustomRenderTexture texture, Material material, _) in made){
                if (texture != main)
                    AssetDatabase.AddObjectToAsset(texture, main);
                AssetDatabase.AddObjectToAsset(material, main);
            }
            foreach ((CustomRenderTexture texture, Material material, _) in made){
                texture.material = material;
                EditorUtility.SetDirty(texture);
            }
            AssetDatabase.SaveAssetIfDirty(main);
            AssetImporter importer = AssetImporter.GetAtPath(path);
            importer.userData = GetOwner(mat);
            importer.SaveAndReimport();

            Undo.RecordObject(mat, "Make Sky Map");
            mat.SetOverrideTag(AssetTag, AssetDatabase.AssetPathToGUID(path));
            Link(mat);
            Sync(mat);
        }

        // The depth maps hold two layers' distances and how much the nearer one hides, so they aren't RHalf
        static RenderTextureFormat GetFormat(string property) => property == StateProperty ? RenderTextureFormat.ARGBFloat : RenderTextureFormat.ARGBHalf;

        static CustomRenderTexture MakeTexture(Material mat, string property, string name, Material material){
            (int width, int height) = GetSize(mat, property);
            return new CustomRenderTexture(width, height, GetFormat(property), RenderTextureReadWrite.Linear){
                name = name,
                material = material,
                shaderPass = 0,
                doubleBuffered = property == StateProperty,
                updateMode = CustomRenderTextureUpdateMode.Realtime,
                updatePeriod = 0,
                initializationMode = CustomRenderTextureUpdateMode.OnLoad,
                initializationSource = CustomRenderTextureInitializationSource.TextureAndColor,
                initializationColor = property == AltoProperty ? Color.black : Color.clear,
                useMipMap = false,
                filterMode = property == StateProperty ? FilterMode.Point : FilterMode.Bilinear,
                wrapMode = TextureWrapMode.Clamp
            };
        }

        public static Texture GetMobileCubemap(Material mat){
            Texture cubemap = mat.GetTexture(CubemapProperty);
            string path = AssetDatabase.GUIDToAssetPath(mat.GetTag(CubemapTag, false, ""));
            return cubemap != null || string.IsNullOrEmpty(path) ? cubemap : AssetDatabase.LoadAssetAtPath<Texture>(path);
        }

        public static void SetMobileCubemap(Material mat, Texture cubemap){
            mat.SetOverrideTag(CubemapTag, AssetDatabase.AssetPathToGUID(AssetDatabase.GetAssetPath(cubemap)));
            mat.SetTexture(CubemapProperty, null);
            EditorUtility.SetDirty(mat);
            SyncMobileCubemap(mat);
        }

        // Only Skybox Mobile links it, so PC uploads never have it
        static void SyncMobileCubemap(Material mat){
            if (!IsMobile(mat)){
                UnlinkMobileCubemap(mat);
                return;
            }
            Texture linked = mat.GetTexture(CubemapProperty);
            Texture wanted = mat.GetInt("_MobileMode") == 0 ? GetMobileCubemap(mat) : null;
            string guid = AssetDatabase.AssetPathToGUID(AssetDatabase.GetAssetPath(linked));
            if (linked != null && mat.GetTag(CubemapTag, false, "") != guid)
                mat.SetOverrideTag(CubemapTag, guid);
            MGUI.SetKeyword(mat, "_MOBILE_CUBEMAP_ON", wanted != null);
            if (linked == wanted)
                return;
            mat.SetTexture(CubemapProperty, wanted);
            EditorUtility.SetDirty(mat);
        }

        // The PC skyboxes have no slot for it, but a swap back from Skybox Mobile keeps the one it filled
        static void UnlinkMobileCubemap(Material mat){
            MGUI.SetKeyword(mat, "_MOBILE_CUBEMAP_ON", false);
            SerializedProperty textures = new SerializedObject(mat).FindProperty("m_SavedProperties.m_TexEnvs");
            for (int i = 0; i < textures.arraySize; i++){
                SerializedProperty entry = textures.GetArrayElementAtIndex(i);
                if (entry.FindPropertyRelative("first").stringValue != CubemapProperty || entry.FindPropertyRelative("second.m_Texture").objectReferenceValue == null)
                    continue;
                mat.SetTexture(CubemapProperty, null);
                EditorUtility.SetDirty(mat);
                return;
            }
        }

        // Phones and Quest can show a picture of the sky, which is cheaper than drawing it
        public static void BakeCubemap(Material mat){
            if (!CanMake(mat))
                return;
            const int size = 1024;
            string path = GetCubemapPath(mat, AssetDatabase.GetAssetPath(GetMobileCubemap(mat)), " Mobile.png");
            Material copy = new Material(mat);
            copy.SetFloat("_CloudSteps", 384);
            SaveCubemap(copy, size, false, path, importer => {
                importer.userData = GetOwner(mat);
                foreach (string platform in new[]{ "Android", "iPhone" })
                    importer.SetPlatformTextureSettings(new TextureImporterPlatformSettings { name = platform, overridden = true, maxTextureSize = size, format = TextureImporterFormat.ASTC_6x6, compressionQuality = 100 });
            });
            Undo.RecordObject(mat, "Bake Mobile Cubemap");
            SetMobileCubemap(mat, AssetDatabase.LoadAssetAtPath<Cubemap>(path));
        }

        // The sky without its sun, which lights and highlights already have, for skylights and reflections. Look has the same settings with the sun where it is
        public static Cubemap BakeSkylight(Material mat, Material look){
            string path = GetCubemapPath(mat, null, " Skylight.exr");
            Material copy = new Material(look);
            copy.SetFloat("_CloudSteps", 384);
            copy.SetFloat("_Tonemapping", 0);
            copy.SetFloat("_SunDiscStrength", 0);
            SaveCubemap(copy, 512, true, path, importer => {
                importer.userData = GetOwner(mat);
                importer.textureCompression = TextureImporterCompression.CompressedHQ;
                importer.filterMode = FilterMode.Trilinear;
                // Rough reflections use the mips
                TextureImporterSettings settings = new TextureImporterSettings();
                importer.ReadTextureSettings(settings);
                settings.cubemapConvolution = TextureImporterCubemapConvolution.Specular;
                importer.SetTextureSettings(settings);
            });
            return AssetDatabase.LoadAssetAtPath<Cubemap>(path);
        }

        // Where the material's cubemap already is, else next to it. A copied material still has the original's, which stays as it is
        static string GetCubemapPath(Material mat, string current, string ending){
            string named = $"{Path.GetDirectoryName(AssetDatabase.GetAssetPath(mat)).Replace('\\', '/')}/{mat.name}{ending}";
            AssetImporter importer = AssetImporter.GetAtPath(current ?? named);
            // Ones without an owner are from older versions
            if (importer != null && (importer.userData == GetOwner(mat) || (importer.userData == "" && importer.assetPath == named)))
                return importer.assetPath;
            string path = named;
            for (int i = 1; (importer = AssetImporter.GetAtPath(path)) != null && importer.userData != GetOwner(mat); i++)
                path = $"{Path.ChangeExtension(named, null)} {i}{Path.GetExtension(named)}";
            return path;
        }

        // Destroys the material
        static void SaveCubemap(Material copy, int size, bool hdr, string path, System.Action<TextureImporter> setup){
            // Skybox Mobile bakes with the PC skybox it came from, clouds and all
            if (IsMobile(copy)){
                copy.shader = GetPCShader(copy);
                SkyboxEditor.SetTextures(copy);
            }
            copy.DisableKeyword("_CACHED_ON");
            // Or a flash could be in the picture
            if (copy.HasProperty("_LightningToggle"))
                copy.SetFloat("_LightningToggle", 0);
            GameObject obj = EditorUtility.CreateGameObjectWithHideFlags("Skybox Bake", HideFlags.HideAndDontSave, typeof(Camera), typeof(Skybox));
            RenderTexture old = RenderTexture.active;
            RenderTexture target = new RenderTexture(size, size, 24, hdr ? RenderTextureFormat.ARGBHalf : RenderTextureFormat.ARGB32, hdr ? RenderTextureReadWrite.Linear : RenderTextureReadWrite.sRGB){ dimension = TextureDimension.Cube };
            Texture2D faces = new Texture2D(size * 6, size, hdr ? TextureFormat.RGBAHalf : TextureFormat.RGB24, false, hdr);
            try {
                Camera cam = obj.GetComponent<Camera>();
                cam.enabled = false;
                cam.allowHDR = hdr;
                cam.clearFlags = CameraClearFlags.Skybox;
                cam.cullingMask = 0;
                obj.GetComponent<Skybox>().material = copy;
                cam.RenderToCubemap(target);
                for (int face = 0; face < 6; face++){
                    Graphics.SetRenderTarget(target, 0, (CubemapFace)face);
                    faces.ReadPixels(new Rect(0, 0, size, size), size * face, 0);
                }
                // They're upside down
                for (int y = 0; y < size / 2; y++){
                    Color[] low = faces.GetPixels(0, y, size * 6, 1), high = faces.GetPixels(0, size - 1 - y, size * 6, 1);
                    faces.SetPixels(0, y, size * 6, 1, high);
                    faces.SetPixels(0, size - 1 - y, size * 6, 1, low);
                }
                File.WriteAllBytes(path, hdr ? faces.EncodeToEXR(Texture2D.EXRFlags.CompressZIP) : faces.EncodeToPNG());
            }
            finally {
                RenderTexture.active = old;
                target.Release();
                Object.DestroyImmediate(obj);
                Object.DestroyImmediate(copy);
                Object.DestroyImmediate(target);
                Object.DestroyImmediate(faces);
            }
            AssetDatabase.ImportAsset(path);
            TextureImporter importer = (TextureImporter)AssetImporter.GetAtPath(path);
            importer.textureShape = TextureImporterShape.TextureCube;
            importer.generateCubemap = TextureImporterGenerateCubemap.FullCubemap;
            importer.wrapMode = TextureWrapMode.Clamp;
            TextureImporterSettings settings = new TextureImporterSettings();
            importer.ReadTextureSettings(settings);
            settings.seamlessCubemap = true;
            importer.SetTextureSettings(settings);
            importer.maxTextureSize = size;
            importer.ClearPlatformTextureSettings("Standalone");
            setup(importer);
            importer.SaveAndReimport();
        }

        // Like Unity: the Sun Source, else the brightest directional light (one at 0 still counts)
        public static Light GetSceneSun(){
            Light sun = RenderSettings.sun;
            if (sun != null && sun.type == LightType.Directional && sun.isActiveAndEnabled)
                return sun;
            sun = null;
            float brightest = 0;
            foreach (Light light in Object.FindObjectsOfType<Light>()){
                float brightness = light.intensity * light.color.maxColorComponent;
                if (light.type == LightType.Directional && light.isActiveAndEnabled && (sun == null || brightness > brightest)){
                    sun = light;
                    brightest = brightness;
                }
            }
            return sun;
        }

        // The scene's light is the sun, and render textures can't read it, so the material keeps its direction. Presets keep their own
        static void SyncSun(Material mat){
            Light sun = SkyboxEditor.IsPreset(mat) ? null : SkyboxLight.GetSun(mat);
            if (sun == null)
                return;
            Vector3 toSun = -sun.transform.forward;
            if ((SkyboxSimple.GetSunDirection(mat) - toSun).sqrMagnitude < 1e-10f)
                return;
            SkyboxSimple.FollowLight(mat, toSun);
        }

        static void UpdateSceneSkybox(){
            // Right after Stop only isPlaying still says so
            if (EditorApplication.timeSinceStartup < nextUpdate || EditorApplication.isPlaying || EditorApplication.isPlayingOrWillChangePlaymode)
                return;
            nextUpdate = EditorApplication.timeSinceStartup + 0.1;
            Material mat = RenderSettings.skybox;
            if (!IsSkybox(mat) || !EditorUtility.IsPersistent(mat) || !AssetDatabase.IsOpenForEdit(mat))
                return;
            SyncSun(mat);
            SkyboxLight.UpdateLinked(mat);
            Sync(mat);
        }
    }
}
