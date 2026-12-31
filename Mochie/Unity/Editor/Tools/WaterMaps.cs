using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Reflection;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Experimental.Rendering;
using UnityEngine.SceneManagement;

namespace Mochie {

    // The water map's state, and its automatic bake through WaterMapBaker.Bake. A map bakes before uploads, when a scene loads and
    // when a water is added to the scene, and with Auto Bake on as soon as a change to the water, its settings, the sun or the
    // static objects around it is done, never in play mode. The material's MochieWaterMap tag records what it was baked from, and a map baked some other way counts as baked
    // from what's there now
    [InitializeOnLoad]
    static class WaterMaps {

        public enum State { NotInScene, SceneNotSaved, NotBaked, OutOfDate, Baked }

        internal class Map {
            public string name;
            public string state;
            public Texture texture;
            public string details;
        }

        const string RecordTag = "MochieWaterMap";
        // ChangeDelay keeps a stream of edits from rehashing the scenes every frame
        const double CheckInterval = 0.5, ListInterval = 5, ChangeDelay = 0.1;
        // Terrain is sculpted in many short strokes, so it waits for a pause
        const double TerrainDelay = 2;
        // LandReach is how far over the surface an object can start and still count as land
        const float Margin = 1, SkyReach = 2, LandReach = 0.05f;

        // Mochie Pro's part of the bake: the shore settings it reads, its maps for the info popup, and the files Clear deletes
        internal static Func<Material, string> proInputs;
        internal static Action<Material, List<Map>> addProMaps;
        internal static Action<Material, List<string>> addProMapFiles;

        class Water {
            public MeshRenderer renderer;
            public List<Material> mats;
            public State state = State.NotInScene;
            public string key, bakedKey, stamp;
            // casterSum is every caster, land what always bakes again: the shore's land and the surfaces with its wetness
            public ulong casterSum, land, settings;
            public List<Caster> casters = new List<Caster>();
            public Baked baked;
            public bool hashed;
            // Added to the scene since the waters were first listed, so it bakes whatever Auto Bake says
            public bool added;
            public Rect area;
            public float level;
            public Vector3 toSun;
        }

        struct Caster {
            public int id;
            public ulong hash;
            public Bounds bounds;
        }

        // What was there when the map was baked, so later changes add up instead of each being too small to matter
        class Baked {
            public string stamp;
            public ulong settings;
            public List<Caster> casters;
        }

        static List<Water> waters = new List<Water>();
        static readonly Dictionary<Material, double> bakeTimes = new Dictionary<Material, double>();
        static double nextCheck, nextList, terrainEdited = -TerrainDelay;
        static bool listDirty = true, sceneDirty = true, editing;
        // Set when a scene loads, so every stale map bakes whatever Auto Bake says. The editor's start counts as one, since it opens
        // the last scene without a sceneOpened event
        static bool loaded;
        // False until the waters are listed after a script reload, a scene load or play mode, so the waters already there don't count
        // as added
        static bool listed;
        const string StartedKey = "MochieWaterMapsStarted";

        const string AutoRebakeProp = "_AutoRebake";
        static GUIContent autoRebakeLabel = new GUIContent("Auto Bake", "Rebakes the maps when something that affects them changes.");
        static GUIContent bakeLabel = new GUIContent("Bake", "Bakes this water's maps.");
        static GUIContent clearLabel = new GUIContent("Clear", "Deletes this water's baked maps.");

        static WaterMaps(){
            EditorApplication.update += Update;
            EditorApplication.hierarchyChanged += () => listDirty = true;
            ObjectChangeEvents.changesPublished += OnChangesPublished;
            TerrainCallbacks.heightmapChanged += (terrain, region, synched) => {
                heightHashes.Remove(terrain.terrainData);
                terrainEdited = EditorApplication.timeSinceStartup;
                sceneDirty = true;
            };
            Undo.undoRedoPerformed += heightHashes.Clear;
            EditorSceneManager.sceneOpened += (scene, mode) => {
                loaded = listDirty = sceneDirty = true;
                listed = false;
            };
            EditorApplication.playModeStateChanged += change => {
                if (change == PlayModeStateChange.EnteredEditMode)
                    listed = false;
            };
            if (!SessionState.GetBool(StartedKey, false)){
                SessionState.SetBool(StartedKey, true);
                loaded = true;
            }
        }

        // Any edit can move a caster or swap a material, so the scenes are hashed again at the next check
        static void OnChangesPublished(ref ObjectChangeEventStream stream){
            if (stream.length == 0)
                return;
            listDirty = sceneDirty = true;
            uvFitSums.Clear();
            nextCheck = Math.Min(nextCheck, EditorApplication.timeSinceStartup + ChangeDelay);
        }

        static void Update(){
            double now = EditorApplication.timeSinceStartup;
            // A held slider or handle, or a field being typed in, is still changing. The bake waits until it's let go of, or the
            // field is confirmed or left, then checks right away
            if (GUIUtility.hotControl != 0 || EditorGUIUtility.editingTextField){
                editing = true;
                return;
            }
            if (editing){
                editing = false;
                nextCheck = now;
            }
            if (now < nextCheck || now < terrainEdited + TerrainDelay || !CanBake())
                return;
            nextCheck = now + CheckInterval;
            try {
                Refresh(now);
                // Water with Underwater on gets its underwater mesh made from whatever mesh it has, split first where tessellation needs it
                foreach (Water water in waters)
                    WaterUnderwater.SyncMesh(water.renderer);
                WaterUnderwater.FinishSync();
                // One bake per check, and the next stale water at the next update
                foreach (Water water in waters){
                    bool stale = water.state == State.NotBaked || water.state == State.OutOfDate;
                    if (stale && (loaded || water.added || IsAutoRebake(water.mats[0])) && !sceneDirty && water.key != water.bakedKey){
                        if (KeepMap(water))
                            continue;
                        Bake(water);
                        nextCheck = EditorApplication.timeSinceStartup;
                        return;
                    }
                }
                loaded = false;
            }
            catch (Exception e){
                nextCheck = now + 30;
                Debug.LogError($"[Mochie Water] Couldn't check the water maps: {e}");
            }
        }

        static bool CanBake(){
            return !EditorApplication.isPlaying && !EditorApplication.isPlayingOrWillChangePlaymode && !EditorApplication.isCompiling && !EditorApplication.isUpdating
                && !BuildPipeline.isBuildingPlayer && !Lightmapping.isRunning && !IsBakeryBaking();
        }

        static FieldInfo bakeryBaking;
        static bool bakeryLookedUp;

        static bool IsBakeryBaking(){
            if (!bakeryLookedUp){
                bakeryLookedUp = true;
                foreach (Type type in TypeCache.GetTypesDerivedFrom<EditorWindow>()){
                    if (type.Name != "ftRenderLightmap")
                        continue;
                    FieldInfo field = type.GetField("bakeInProgress", BindingFlags.Public | BindingFlags.Static);
                    bakeryBaking = field != null && field.FieldType == typeof(bool) ? field : null;
                    break;
                }
            }
            return bakeryBaking != null && (bool)bakeryBaking.GetValue(null);
        }

        static void Refresh(double now){
            if (listDirty || now >= nextList)
                FindWaters(now);
            if (sceneDirty)
                HashScenes();
            // A new water waits for its scene hash, so its map isn't taken as baked without it
            foreach (Water water in waters){
                if (!water.hashed)
                    continue;
                water.state = GetState(water, out string key);
                water.key = key;
                if (water.state == State.Baked)
                    water.added = false;
                SetBaked(water);
            }
        }

        static void SetBaked(Water water){
            if (water.state == State.Baked && water.renderer.gameObject.activeInHierarchy && (water.baked == null || water.baked.stamp != water.stamp))
                water.baked = new Baked { stamp = water.stamp, settings = water.settings, casters = water.casters };
        }

        // Keeps the map when only casters changed since its bake and the water wouldn't show it. The material's record stays, so
        // the next upload or editor start still bakes them
        static bool KeepMap(Water water){
            if (water.state != State.OutOfDate || water.baked == null || water.baked.stamp != water.stamp || water.baked.settings != water.settings || !IsSunBaked(water.mats[0]))
                return false;
            var before = new HashSet<ulong>(water.baked.casters.ConvertAll(c => c.hash));
            var after = new HashSet<ulong>(water.casters.ConvertAll(c => c.hash));
            List<Caster> gone = water.baked.casters.FindAll(c => !after.Contains(c.hash)), come = water.casters.FindAll(c => !before.Contains(c.hash));
            List<Bounds> boxes = gone.ConvertAll(c => c.bounds);
            boxes.AddRange(come.ConvertAll(c => c.bounds));
            if (boxes.Count > 0 && WaterMapBaker.IsMapChanged(water.renderer, boxes, new HashSet<int>(come.ConvertAll(c => c.id))))
                return false;
            string record = Format(GetInputs(water, water.mats[0]), water.stamp);
            foreach (Material m in water.mats)
                SessionState.SetString(GetRecordKey(m), record);
            water.state = GetState(water, out water.key);
            return water.state == State.Baked;
        }

        // Before uploads, every map that isn't up to date
        internal static void BakeStale(){
            if (EditorApplication.isPlayingOrWillChangePlaymode)
                return;
            uvFitSums.Clear();
            FindWaters(EditorApplication.timeSinceStartup);
            HashScenes();
            foreach (Water water in waters){
                foreach (Material mat in water.mats)
                    WaterGUI.SetTextures(mat, true);
                water.state = GetState(water, out water.key);
                if (water.state == State.NotBaked || water.state == State.OutOfDate || (water.state == State.Baked && IsKept(water)))
                    Bake(water);
            }
        }

        // Whether the map was kept through a change instead of baked from it
        static bool IsKept(Water water){
            Material mat = water.mats[0];
            return water.renderer.gameObject.activeInHierarchy && TryRead(mat.GetTag(RecordTag, false, ""), water.stamp, out ulong recorded) && recorded != GetInputs(water, mat);
        }

        static bool Bake(Water water){
            if (EditorApplication.isPlayingOrWillChangePlaymode || water.renderer == null)
                return false;
            if (!water.hashed || sceneDirty)
                HashScenes();
            GetState(water, out water.key);
            water.bakedKey = water.key;
            water.added = false;
            water.baked = null;
            Material mat = water.mats[0];
            ulong inputs = GetInputs(water, mat);
            string path = WaterMapBaker.GetDefaultPath(water.renderer);
            if (path == null)
                return false;
            Texture2DArray map = null;
            var watch = System.Diagnostics.Stopwatch.StartNew();
            try {
                EditorUtility.DisplayProgressBar("Mochie Water", $"Baking the water map of {water.renderer.name}", 0.5f);
                map = WaterMapBaker.Bake(water.renderer, path);
            }
            catch (Exception e){
                Debug.LogError($"[Mochie Water] Couldn't bake the water map of '{water.renderer.name}': {e}", water.renderer);
            }
            finally {
                EditorUtility.ClearProgressBar();
            }
            if (map == null)
                return false;
            string record = Format(inputs, GetStamp(map));
            foreach (Material m in water.mats){
                SessionState.SetString(GetRecordKey(m), record);
                if (m.GetTag(RecordTag, false, "") != record){
                    m.SetOverrideTag(RecordTag, record);
                    EditorUtility.SetDirty(m);
                    AssetDatabase.SaveAssetIfDirty(m);
                }
                bakeTimes[m] = watch.Elapsed.TotalSeconds;
            }
            water.state = GetState(water, out water.key);
            SetBaked(water);
            return true;
        }

        static void FindWaters(double now){
            listDirty = false;
            nextList = now + ListInterval;
            var found = new List<Water>();
            var off = new List<MeshRenderer>();
            for (int s = 0; s < SceneManager.sceneCount; s++){
                Scene scene = SceneManager.GetSceneAt(s);
                if (!scene.isLoaded)
                    continue;
                foreach (GameObject root in scene.GetRootGameObjects()){
                    foreach (MeshRenderer renderer in root.GetComponentsInChildren<MeshRenderer>(true)){
                        if (renderer.gameObject.activeInHierarchy)
                            AddWater(renderer, found);
                        else
                            off.Add(renderer);
                    }
                }
            }
            // Water that's off can be turned on in-game, but a copy of another water shares its maps
            foreach (MeshRenderer renderer in off)
                AddWater(renderer, found);
            waters = found;
            listed = true;
            FitRestToUV();
        }

        static void AddWater(MeshRenderer renderer, List<Water> found){
            if (!renderer.enabled || !renderer.TryGetComponent(out MeshFilter filter) || filter.sharedMesh == null)
                return;
            CopyPackageMaterials(renderer);
            List<Material> mats = null;
            foreach (Material mat in renderer.sharedMaterials){
                // A material waiting for its upgrade comes later, since saving it first hides what it saved from the upgrade's steps
                if (!IsBakeable(mat) || ShaderUpgrader.MochieShaderMaterialAutoUpgrade.NeedsUpgrade(mat))
                    continue;
                if (mats == null)
                    mats = new List<Material>();
                if (!mats.Contains(mat))
                    mats.Add(mat);
            }
            if (mats == null || (!renderer.gameObject.activeInHierarchy && found.Exists(w => w.mats.Exists(mats.Contains))))
                return;
            Water water = waters.Find(w => w.renderer == renderer);
            if (water == null){
                water = new Water { renderer = renderer, added = listed };
                sceneDirty = true;
            }
            water.mats = mats;
            found.Add(water);
        }

        // The waves only know their rest position, so the wave flipbook and the underwater caustics in UV mode, and the Wave Mask and
        // Bakery's RNM directions in either mode, read the mesh's UVs from a fit to its xz: per material, the least squares
        // uv = a x + b z + c over the water vertices of every mesh it's on
        static readonly Dictionary<(int, int), double[]> uvFitSums = new Dictionary<(int, int), double[]>();

        static bool UsesRestToUV(Material mat){
            if (!mat.HasProperty("_RestToUV0") || !mat.HasProperty("_TexCoordSpace"))
                return false;
            bool waveMask = mat.HasProperty("_VertexOffsetMask") && mat.GetTexture("_VertexOffsetMask") != null && mat.GetFloat("_VertexOffsetMaskStrength") > 0;
            return mat.GetInt("_TexCoordSpace") != 1 || waveMask || mat.IsKeywordEnabled("BAKERY_RNM");
        }

        static void FitRestToUV(){
            var sums = new Dictionary<Material, double[]>();
            foreach (Water water in waters){
                Material[] shared = water.renderer.sharedMaterials;
                Mesh mesh = water.renderer.GetComponent<MeshFilter>().sharedMesh;
                for (int part = 0; part < shared.Length; part++){
                    Material mat = shared[part];
                    if (mat == null || !water.mats.Contains(mat) || !UsesRestToUV(mat))
                        continue;
                    if (!sums.TryGetValue(mat, out double[] total))
                        sums[mat] = total = new double[12];
                    double[] own = GetUVFitSums(mesh, Mathf.Min(part, mesh.subMeshCount - 1));
                    for (int i = 0; i < total.Length; i++)
                        total[i] += own[i];
                }
            }
            foreach (var pair in sums){
                if (!TrySolveUVFit(pair.Value, out Vector4 row0, out Vector4 row1))
                    continue;
                Material mat = pair.Key;
                if (mat.GetVector("_RestToUV0") == row0 && mat.GetVector("_RestToUV1") == row1)
                    continue;
                mat.SetVector("_RestToUV0", row0);
                mat.SetVector("_RestToUV1", row1);
                EditorUtility.SetDirty(mat);
                AssetDatabase.SaveAssetIfDirty(mat);
            }
        }

        // n, x, z, xx, xz, zz, then u, xu, zu and v, xv, zv, over the part's vertices without the underwater markers
        internal static double[] GetUVFitSums(Mesh mesh, int part){
            var key = (mesh.GetInstanceID(), part);
            if (uvFitSums.TryGetValue(key, out double[] sums))
                return sums;
            sums = new double[12];
            var vertices = new List<Vector3>();
            var uvs = new List<Vector2>();
            var markers = new List<Vector4>();
            mesh.GetVertices(vertices);
            mesh.GetUVs(0, uvs);
            mesh.GetUVs(7, markers);
            if (uvs.Count == vertices.Count){
                bool[] used = new bool[vertices.Count];
                foreach (int index in mesh.GetTriangles(part))
                    used[index] = true;
                bool marked = markers.Count == vertices.Count;
                for (int i = 0; i < vertices.Count; i++){
                    if (!used[i] || (marked && markers[i].w > WaterUnderwater.MarkerFlag - 0.5f))
                        continue;
                    double x = vertices[i].x, z = vertices[i].z, u = uvs[i].x, v = uvs[i].y;
                    sums[0] += 1;
                    sums[1] += x;
                    sums[2] += z;
                    sums[3] += x * x;
                    sums[4] += x * z;
                    sums[5] += z * z;
                    sums[6] += u;
                    sums[7] += x * u;
                    sums[8] += z * u;
                    sums[9] += v;
                    sums[10] += x * v;
                    sums[11] += z * v;
                }
            }
            uvFitSums[key] = sums;
            return sums;
        }

        internal static bool TrySolveUVFit(double[] s, out Vector4 row0, out Vector4 row1){
            row0 = row1 = Vector4.zero;
            double n = s[0];
            if (n < 3)
                return false;
            double mx = s[1] / n, mz = s[2] / n;
            double xx = s[3] / n - mx * mx, xz = s[4] / n - mx * mz, zz = s[5] / n - mz * mz;
            double det = xx * zz - xz * xz;
            if (!(det > 1e-12 * (xx + zz) * (xx + zz)))
                return false;
            Vector4 Solve(double sum, double sumX, double sumZ){
                double m = sum / n, cx = sumX / n - mx * m, cz = sumZ / n - mz * m;
                double a = (cx * zz - cz * xz) / det, b = (cz * xx - cx * xz) / det;
                return new Vector4((float)a, (float)b, (float)(m - a * mx - b * mz), 0);
            }
            row0 = Solve(s[6], s[7], s[8]);
            row1 = Solve(s[9], s[10], s[11]);
            return true;
        }

        // Water materials saved in the project. Test benches draw in-memory copies, and package materials can't be saved
        static readonly HashSet<MeshRenderer> unsavedCopies = new HashSet<MeshRenderer>();

        // A water drawn with a package's material, like the included prefabs', gets its own copy beside the scene, where its maps and
        // underwater mesh go, since a package's files can't hold one water's maps and are replaced on updates
        static void CopyPackageMaterials(MeshRenderer renderer){
            Material[] mats = renderer.sharedMaterials;
            bool copied = false;
            for (int m = 0; m < mats.Length; m++){
                Material mat = mats[m];
                if (mat == null || !mat.HasProperty("_WaterMap") || !mat.HasProperty("_StencilWaterRef") || !EditorUtility.IsPersistent(mat))
                    continue;
                string path = AssetDatabase.GetAssetPath(mat);
                if (!path.StartsWith("Packages/", StringComparison.Ordinal))
                    continue;
                string scenePath = renderer.gameObject.scene.path;
                if (string.IsNullOrEmpty(scenePath)){
                    if (unsavedCopies.Add(renderer))
                        Debug.LogWarning($"[Mochie Water] Save the scene so '{renderer.name}' can get its own copy of its water material.", renderer);
                    continue;
                }
                string folder = Path.Combine(Path.GetDirectoryName(scenePath), Path.GetFileNameWithoutExtension(scenePath)).Replace('\\', '/');
                if (!AssetDatabase.IsValidFolder(folder))
                    AssetDatabase.CreateFolder(Path.GetDirectoryName(folder).Replace('\\', '/'), Path.GetFileName(folder));
                string copyPath = AssetDatabase.GenerateUniqueAssetPath(folder + "/" + renderer.name + ".mat");
                if (!AssetDatabase.CopyAsset(path, copyPath))
                    continue;
                mats[m] = AssetDatabase.LoadAssetAtPath<Material>(copyPath);
                copied = true;
                Debug.Log($"[Mochie Water] '{renderer.name}' uses its own copy of {mat.name} now, {copyPath}, since the package's can't hold its maps.", renderer);
            }
            if (!copied)
                return;
            Undo.RecordObject(renderer, "Water Material");
            renderer.sharedMaterials = mats;
            PrefabUtility.RecordPrefabInstancePropertyModifications(renderer);
            EditorSceneManager.MarkSceneDirty(renderer.gameObject.scene);
        }

        static bool IsBakeable(Material mat){
            if (mat == null || !mat.HasProperty("_WaterMap") || !mat.HasProperty("_StencilWaterRef") || !EditorUtility.IsPersistent(mat))
                return false;
            return AssetDatabase.GetAssetPath(mat).StartsWith("Assets/", StringComparison.Ordinal) && AssetDatabase.IsOpenForEdit(mat);
        }

        static State GetState(Water water, out string key){
            key = null;
            if (water.renderer == null || water.mats.Exists(m => m == null || !m.HasProperty("_WaterMap"))){
                listDirty = true;
                return State.NotInScene;
            }
            if (string.IsNullOrEmpty(water.renderer.gameObject.scene.path))
                return State.SceneNotSaved;
            Material mat = water.mats[0];
            Vector3 toSun = WaterMapBaker.GetSun(mat);
            ulong inputs = GetInputs(water, mat);
            key = inputs.ToString("x16", CultureInfo.InvariantCulture) + "|" + Mathf.RoundToInt(toSun.x * 1000) + "," + Mathf.RoundToInt(toSun.y * 1000) + "," + Mathf.RoundToInt(toSun.z * 1000);
            Texture map = mat.GetTexture("_WaterMap");
            if (map == null)
                return State.NotBaked;
            string stamp = water.stamp = GetStamp(map);
            // What's around water that's off can be off too, so it keeps the map it has
            if (!water.renderer.gameObject.activeInHierarchy)
                return State.Baked;
            if (!IsSunBaked(mat))
                return State.OutOfDate;
            foreach (Material m in water.mats){
                if (m.GetTexture("_WaterMap") != map || GetRecord(m, inputs, stamp) != inputs)
                    return State.OutOfDate;
            }
            return State.Baked;
        }

        static bool IsSunBaked(Material mat){
            Vector4 bakedSun = mat.GetVector("_WaterSunMapDir");
            return bakedSun.w > 0.5f && Vector3.Dot(bakedSun, WaterMapBaker.GetSun(mat)) >= 0.9999f;
        }

        // Raised whenever the bake writes something new, so every map rebakes once
        const int BakeVersion = 6;

        // What the bake reads besides the sun: the water's place and shape, its settings, and the static objects around it
        static ulong GetInputs(Water water, Material mat){
            var hash = new Hash();
            hash.Add(BakeVersion);
            Bounds bounds = water.renderer.bounds;
            Transform transform = water.renderer.transform;
            hash.Add(bounds.min, 0.01);
            hash.Add(bounds.max, 0.01);
            hash.Add(GetLevel(water.renderer), 0.01);
            Matrix4x4 toWorld = transform.localToWorldMatrix;
            for (int c = 0; c < 3; c++)
                hash.Add((Vector3)toWorld.GetColumn(c), 0.0001);
            hash.Add(transform.position, 0.01);
            hash.Add(mat.GetInt("_WaterMapSize"));
            // The heights follow the mesh
            var filter = water.renderer.GetComponent<MeshFilter>();
            hash.Add(GetMeshHash(filter != null ? filter.sharedMesh : null));
            hash.Add(mat.GetInt("_WetnessToggle") == 1 ? mat.GetInt("_WetnessMapSize") : 0);
            // The shore fix's reach follows the lightmap's texels
            MeshRenderer renderer = water.renderer;
            int lightmap = renderer.lightmapIndex;
            hash.Add(lightmap);
            if (lightmap >= 0 && lightmap < LightmapSettings.lightmaps.Length && LightmapSettings.lightmaps[lightmap].lightmapColor != null){
                hash.Add(LightmapSettings.lightmaps[lightmap].lightmapColor.width);
                hash.Add(renderer.lightmapScaleOffset.x, 1e-6);
                hash.Add(renderer.lightmapScaleOffset.y, 1e-6);
            }
            hash.Add(proInputs?.Invoke(mat));
            hash.Add((long)water.land);
            water.settings = hash.value;
            hash.Add((long)water.casterSum);
            return hash.value;
        }

        // The inputs a material's map was baked from, from this session's record or the material's own, where the map is still the
        // one they were recorded with. Otherwise someone else baked it, so it counts as baked from what's there now
        static ulong GetRecord(Material mat, ulong inputs, string stamp){
            string key = GetRecordKey(mat);
            if (TryRead(SessionState.GetString(key, ""), stamp, out ulong recorded) || TryRead(mat.GetTag(RecordTag, false, ""), stamp, out recorded))
                return recorded;
            SessionState.SetString(key, Format(inputs, stamp));
            return inputs;
        }

        static string GetRecordKey(Material mat) => RecordTag + ":" + AssetDatabase.AssetPathToGUID(AssetDatabase.GetAssetPath(mat));

        static string Format(ulong inputs, string stamp) => inputs.ToString("x16", CultureInfo.InvariantCulture) + "|" + stamp;

        static bool TryRead(string record, string stamp, out ulong inputs){
            inputs = 0;
            int split = record.IndexOf('|');
            return split > 0 && record.Substring(split + 1) == stamp && ulong.TryParse(record.Substring(0, split), NumberStyles.HexNumber, CultureInfo.InvariantCulture, out inputs);
        }

        // Changes whenever the map asset is written again
        static string GetStamp(Texture map){
            string path = AssetDatabase.GetAssetPath(map);
            return path == "" ? "" : AssetDatabase.GetAssetDependencyHash(path).ToString();
        }

        static float GetLevel(MeshRenderer renderer){
            return renderer.TryGetComponent(out MeshFilter filter) && filter.sharedMesh != null ? renderer.transform.TransformPoint(filter.sharedMesh.bounds.center).y : renderer.bounds.center.y;
        }

        // The static objects that can change each water's map, as one sum per water so their order doesn't matter
        static void HashScenes(){
            sceneDirty = false;
            if (waters.Count == 0)
                return;
            foreach (Water water in waters){
                water.casterSum = water.land = 0;
                water.casters = new List<Caster>();
                if (water.renderer == null)
                    continue;
                water.hashed = true;
                Bounds bounds = water.renderer.bounds;
                water.area = Rect.MinMaxRect(bounds.min.x - Margin, bounds.min.z - Margin, bounds.max.x + Margin, bounds.max.z + Margin);
                water.level = GetLevel(water.renderer);
                water.toSun = WaterMapBaker.GetSun(water.mats[0]);
            }
            var mats = new List<Material>();
            foreach (Water water in waters)
                mats.AddRange(water.mats);
            WaterLightDirection.SetBakedSun(mats);
            WaterLightDirection.SetProbeLight(waters.ConvertAll(water => water.renderer));
            for (int s = 0; s < SceneManager.sceneCount; s++){
                Scene scene = SceneManager.GetSceneAt(s);
                if (!scene.isLoaded)
                    continue;
                foreach (GameObject root in scene.GetRootGameObjects()){
                    foreach (MeshRenderer renderer in root.GetComponentsInChildren<MeshRenderer>()){
                        if (!renderer.enabled || GameObjectUtility.GetStaticEditorFlags(renderer.gameObject) == 0 || !IsCaster(renderer))
                            continue;
                        Bounds bounds = renderer.bounds;
                        bool casts = WaterMapBaker.IsCaster(renderer);
                        ulong hash = 0;
                        foreach (Water water in waters){
                            if (water.renderer == null || !Reaches(bounds, water))
                                continue;
                            bool land = (bounds.min.y <= water.level + LandReach && water.mats.Exists(HasShoreline)) || WaterAreaField.IsSurface(renderer, water.mats);
                            if (!casts && !land)
                                continue;
                            if (hash == 0)
                                hash = HashRenderer(renderer, bounds);
                            if (land)
                                water.land += hash;
                            else {
                                water.casterSum += hash;
                                water.casters.Add(new Caster { id = renderer.GetInstanceID(), hash = hash, bounds = bounds });
                            }
                        }
                    }
                    foreach (Terrain terrain in root.GetComponentsInChildren<Terrain>()){
                        if (!terrain.enabled || terrain.terrainData == null)
                            continue;
                        var bounds = new Bounds();
                        bounds.SetMinMax(terrain.GetPosition(), terrain.GetPosition() + terrain.terrainData.size);
                        foreach (Water water in waters){
                            // Only the shoreline is baked from terrain
                            if (water.renderer != null && Reaches(bounds, water) && water.mats.Exists(HasShoreline))
                                water.land += HashTerrain(terrain, bounds) + (ulong)GetHeightsHash(terrain.terrainData);
                        }
                    }
                }
            }
        }

        static bool HasShoreline(Material mat) => mat.HasProperty("_ShorelineToggle") && mat.GetInt("_ShorelineToggle") == 1;

        static bool IsCaster(Renderer renderer){
            foreach (Material mat in renderer.sharedMaterials){
                if (mat != null && !mat.HasProperty("_WaterMap") && !mat.shader.name.Contains("Water"))
                    return true;
            }
            return false;
        }

        // Whether an object can change the water's map: its shadow along the sun either side of the surface, and the sky it can block
        static bool Reaches(Bounds bounds, Water water){
            float above = Mathf.Max(bounds.max.y - water.level, 0);
            float below = Mathf.Max(water.level - bounds.min.y, 0);
            float shadow = water.toSun.y > 0.01f ? Mathf.Max(above, below) * new Vector2(water.toSun.x, water.toSun.z).magnitude / water.toSun.y : 0;
            float reach = shadow + above * SkyReach;
            Rect area = water.area;
            return bounds.max.x + reach >= area.xMin && bounds.min.x - reach <= area.xMax && bounds.max.z + reach >= area.yMin && bounds.min.z - reach <= area.yMax;
        }

        static ulong HashRenderer(MeshRenderer renderer, Bounds bounds){
            var hash = new Hash();
            hash.Add(bounds.min, 0.01);
            hash.Add(bounds.max, 0.01);
            hash.Add(renderer.gameObject.layer);
            hash.Add((int)renderer.shadowCastingMode);
            Matrix4x4 toWorld = renderer.localToWorldMatrix;
            for (int c = 0; c < 3; c++)
                hash.Add((Vector3)toWorld.GetColumn(c), 0.0001);
            hash.Add(GetMeshHash(renderer.TryGetComponent(out MeshFilter filter) ? filter.sharedMesh : null));
            foreach (Material mat in renderer.sharedMaterials){
                hash.Add(mat != null ? mat.name : "");
                hash.Add(mat != null ? mat.renderQueue : 0);
                hash.Add(mat != null ? mat.shader.name : "");
            }
            return hash.value;
        }

        static ulong HashTerrain(Terrain terrain, Bounds bounds){
            var hash = new Hash();
            hash.Add(bounds.min, 0.01);
            hash.Add(bounds.max, 0.01);
            hash.Add((int)GameObjectUtility.GetStaticEditorFlags(terrain.gameObject));
            hash.Add(terrain.gameObject.layer);
            hash.Add(terrain.terrainData.name);
            return hash.value;
        }

        static readonly Dictionary<int, (Hash128 file, int edits, int hash)> meshHashes = new Dictionary<int, (Hash128 file, int edits, int hash)>();
        static readonly List<Vector3> meshVertices = new List<Vector3>();

        // An edited mesh can keep its name, bounds and vertex count
        static int GetMeshHash(Mesh mesh){
            if (mesh == null)
                return 0;
            int id = mesh.GetInstanceID(), edits = EditorUtility.GetDirtyCount(mesh);
            string path = AssetDatabase.GetAssetPath(mesh);
            Hash128 file = path != "" ? AssetDatabase.GetAssetDependencyHash(path) : default;
            if (path != "" && meshHashes.TryGetValue(id, out var known) && known.file == file && known.edits == edits)
                return known.hash;
            mesh.GetVertices(meshVertices);
            int hash = Hash128.Compute(meshVertices).GetHashCode();
            meshHashes[id] = (file, edits, hash);
            return hash;
        }

        static readonly Dictionary<TerrainData, int> heightHashes = new Dictionary<TerrainData, int>();

        static int GetHeightsHash(TerrainData data){
            if (heightHashes.TryGetValue(data, out int hash))
                return hash;
            int size = data.heightmapResolution;
            foreach (float height in data.GetHeights(0, 0, size, size))
                hash = unchecked(hash * 31 + height.GetHashCode());
            heightHashes[data] = hash;
            return hash;
        }

        // FNV-1a, kept XORed with its offset basis so a new Hash starts from it
        struct Hash {
            ulong state;
            public ulong value => state ^ 14695981039346656037UL;

            public void Add(long v){
                ulong h = state ^ 14695981039346656037UL;
                for (int i = 0; i < 8; i++){
                    h ^= (byte)(v >> (i * 8));
                    h *= 1099511628211UL;
                }
                state = h ^ 14695981039346656037UL;
            }

            public void Add(int v) => Add((long)v);
            public void Add(double v, double step) => Add((long)Math.Round(v / step));
            public void Add(Vector3 v, double step){
                Add(v.x, step);
                Add(v.y, step);
                Add(v.z, step);
            }

            public void Add(string s){
                s = s ?? "";
                foreach (char c in s)
                    Add((int)c);
                Add(s.Length);
            }
        }

        static string GetText(State state){
            switch (state){
                case State.NotInScene: return "Not in an open scene";
                case State.SceneNotSaved: return "Scene not saved";
                case State.NotBaked: return "Not baked";
                case State.OutOfDate: return "Out of date";
                default: return "Baked";
            }
        }

        // The waters drawn with these materials, the stale ones first
        static List<Water> GetWaters(Material[] mats){
            var found = new List<Water>();
            foreach (Material mat in mats){
                foreach (Water water in waters){
                    if (water.mats.Contains(mat) && !found.Contains(water))
                        found.Add(water);
                }
            }
            found.Sort((a, b) => GetOrder(a.state).CompareTo(GetOrder(b.state)));
            return found;
        }

        static int GetOrder(State state) => state == State.NotBaked || state == State.OutOfDate ? 0 : state == State.Baked ? 2 : 1;

        static bool IsAutoRebake(Material mat) => mat == null || !mat.HasProperty(AutoRebakeProp) || mat.GetFloat(AutoRebakeProp) != 0;

        // Auto Bake, Bake, Clear and the info button, after the header text
        internal static void DrawHeader(Rect line, Material[] mats){
            List<Water> found = GetWaters(mats);
            bool bakeable = found.Exists(w => w.state >= State.NotBaked);
            float height = EditorGUIUtility.singleLineHeight;
            float y = line.y + (line.height - height) * 0.5f;
            var info = new Rect(line.xMax - 24, y, 24, height);
            var clear = new Rect(info.x - 52, y, 50, height);
            var bake = new Rect(clear.x - 52, y, 50, height);
            var toggle = new Rect(bake.x - 18, y, 16, height);
            // Measured and drawn with the same style, so the label doesn't clip. It toggles too
            var style = new GUIStyle(EditorStyles.label) { alignment = TextAnchor.MiddleRight };
            float width = style.CalcSize(autoRebakeLabel).x;
            var label = new Rect(toggle.x - width - 2, y, width, height);
            bool auto = IsAutoRebake(mats[0]);
            EditorGUI.showMixedValue = Array.Exists(mats, m => IsAutoRebake(m) != auto);
            EditorGUI.BeginChangeCheck();
            bool value = EditorGUI.Toggle(toggle, auto);
            GUI.Label(toggle, new GUIContent("", autoRebakeLabel.tooltip));
            if (label.x >= line.x && GUI.Button(label, autoRebakeLabel, style))
                value = !auto;
            if (EditorGUI.EndChangeCheck()){
                Undo.RecordObjects(mats, "Auto Bake");
                foreach (Material m in mats){
                    m.SetFloat(AutoRebakeProp, value ? 1 : 0);
                    EditorUtility.SetDirty(m);
                }
            }
            EditorGUI.showMixedValue = false;
            using (new EditorGUI.DisabledScope(!bakeable || EditorApplication.isPlayingOrWillChangePlaymode)){
                if (GUI.Button(bake, bakeLabel)){
                    List<MeshRenderer> renderers = found.ConvertAll(w => w.renderer);
                    EditorApplication.delayCall += () => {
                        foreach (MeshRenderer renderer in renderers){
                            Water water = waters.Find(w => w.renderer == renderer);
                            if (water != null && water.state >= State.NotBaked)
                                Bake(water);
                        }
                    };
                }
            }
            using (new EditorGUI.DisabledScope(GetMapFiles(mats).Count == 0 || EditorApplication.isPlayingOrWillChangePlaymode)){
                if (GUI.Button(clear, clearLabel)){
                    var cleared = (Material[])mats.Clone();
                    EditorApplication.delayCall += () => Clear(cleared);
                }
            }
            if (GUI.Button(info, new GUIContent(EditorGUIUtility.IconContent("console.infoicon.sml").image, "What the baked maps hold")))
                PopupWindow.Show(info, new InfoPopup(mats[0]));
        }

        // The files that hold these materials' baked maps. The water map's file also holds the maps baked with it
        static List<string> GetMapFiles(IEnumerable<Material> mats){
            var files = new List<string>();
            foreach (Material mat in mats){
                if (mat == null || !mat.HasProperty("_WaterMap"))
                    continue;
                AddMapFile(files, mat.GetTexture("_WaterMap"));
                AddMapFile(files, WaterAreaField.GetWetnessMap(mat));
                addProMapFiles?.Invoke(mat, files);
            }
            return files;
        }

        internal static void AddMapFile(List<string> files, Texture map){
            string path = map != null ? AssetDatabase.GetAssetPath(map) : "";
            if (path.StartsWith("Assets/", StringComparison.Ordinal) && path.EndsWith(".asset", StringComparison.Ordinal) && !files.Contains(path))
                files.Add(path);
        }

        // Moves the files that hold the waters' baked maps to the trash and empties the slots that pointed into them. The maps
        // bake again with Bake, when the scene loads, before an upload, or with Auto Bake on when something that affects them changes
        static void Clear(Material[] picked){
            if (EditorApplication.isPlayingOrWillChangePlaymode)
                return;
            // Every material on the same waters shares their map
            var mats = new List<Material>(picked);
            List<Water> found = GetWaters(picked);
            foreach (Water water in found){
                foreach (Material m in water.mats){
                    if (!mats.Contains(m))
                        mats.Add(m);
                }
            }
            List<string> files = GetMapFiles(mats);
            if (files.Count == 0)
                return;
            // A copied water has the original's maps until it bakes its own, so those only leave its slots
            string[] trash = files.FindAll(path => !WaterMapBaker.IsOtherMaterials(mats, path)).ToArray();
            List<Material> wet = mats.FindAll(m => m != null && WaterAreaField.GetWetnessMap(m) != null);
            foreach (Material mat in mats){
                if (mat == null)
                    continue;
                foreach (int id in mat.GetTexturePropertyNameIDs()){
                    Texture tex = mat.GetTexture(id);
                    if (tex != null && files.Contains(AssetDatabase.GetAssetPath(tex)))
                        mat.SetTexture(id, null);
                }
                if (mat.GetTag(RecordTag, false, "") != "")
                    mat.SetOverrideTag(RecordTag, "");
                SessionState.EraseString(GetRecordKey(mat));
                bakeTimes.Remove(mat);
                WaterSettings.Sync(mat);
                EditorUtility.SetDirty(mat);
                AssetDatabase.SaveAssetIfDirty(mat);
            }
            var failed = new List<string>();
            AssetDatabase.MoveAssetsToTrash(trash, failed);
            foreach (string path in failed)
                Debug.LogWarning($"[Mochie Water] Couldn't delete the baked map '{path}'.");
            foreach (Material mat in wet)
                WaterAreaField.ApplyToSurfaces(mat, null);
            // Nothing that affects them changed, so Auto Bake leaves them cleared
            foreach (Water water in found){
                water.state = GetState(water, out water.key);
                water.bakedKey = water.key;
                water.added = false;
            }
        }

        static List<Map> GetMaps(Material mat){
            var maps = new List<Map>();
            Water water = waters.Find(w => w.mats.Contains(mat));
            Texture map = mat.GetTexture("_WaterMap");
            Texture moments = mat.HasProperty("_WaterMapMoments") ? mat.GetTexture("_WaterMapMoments") : null;
            Texture shoreFix = mat.HasProperty("_WaterMapShoreFix") ? mat.GetTexture("_WaterMapShoreFix") : null;
            Texture heights = mat.HasProperty("_WaterMapHeights") ? mat.GetTexture("_WaterMapHeights") : null;
            var parts = new List<string>();
            if (map != null){
                Texture grid = moments != null ? moments : map;
                parts.Add($"{grid.width} x {grid.height}");
                parts.Add(FormatBytes(GetBytes(map) + (moments != null ? GetBytes(moments) : 0) + (shoreFix != null ? GetBytes(shoreFix) : 0) + (heights != null ? GetBytes(heights) : 0)));
                float perMeter = mat.GetVector("_WaterMapUV").x;
                if (perMeter > 0)
                    parts.Add($"{100 / (perMeter * grid.width):0.#} cm texels");
            }
            if (bakeTimes.TryGetValue(mat, out double seconds))
                parts.Add($"baked in {seconds:0.0} s");
            maps.Add(new Map { name = "Water Map", state = GetText(water != null ? water.state : State.NotInScene), texture = map, details = Join(parts) });
            addProMaps?.Invoke(mat, maps);
            if (mat.GetInt("_WetnessToggle") == 1){
                CustomRenderTexture wetness = WaterAreaField.GetWetnessMap(mat);
                parts = new List<string>();
                if (wetness != null){
                    parts.Add($"{wetness.width} x {wetness.height}");
                    parts.Add(FormatBytes(GetBytes(wetness)));
                    if (wetness.material != null && wetness.width > 1)
                        parts.Add($"{100 * wetness.material.GetVector("_WetnessMapArea").z / ((wetness.width - 1) / 4):0.#} cm texels");
                }
                maps.Add(new Map { name = "Wetness Map", state = wetness != null ? "Baked" : "Not baked", texture = wetness, details = Join(parts) });
            }
            return maps;
        }

        internal static string Join(List<string> parts) => parts.Count > 0 ? string.Join(" · ", parts) : "No map yet";

        internal static long GetBytes(Texture tex){
            long texels = (long)tex.width * tex.height * (tex is Texture2DArray array ? array.depth : 1);
            long bytes = texels * GraphicsFormatUtility.GetBlockSize(tex.graphicsFormat);
            if (tex is CustomRenderTexture crt && crt.doubleBuffered)
                bytes *= 2;
            if (tex.mipmapCount > 1)
                bytes = bytes * 4 / 3;
            return bytes;
        }

        internal static string FormatBytes(long bytes) => bytes >= 1024 * 1024 ? $"{bytes / (1024f * 1024f):0.0} MB" : $"{bytes / 1024f:0} KB";

        class InfoPopup : PopupWindowContent {

            readonly Material water;
            float height;

            public InfoPopup(Material water){
                this.water = water;
                height = 30 + Mathf.Max(GetMaps(water).Count, 1) * 58;
            }

            public override Vector2 GetWindowSize() => new Vector2(340, height);

            public override void OnGUI(Rect rect){
                using (new EditorGUILayout.VerticalScope()){
                    GUILayout.Label("Baked Maps", EditorStyles.boldLabel);
                    foreach (Map map in GetMaps(water)){
                        GUILayout.Space(4);
                        using (new EditorGUILayout.HorizontalScope()){
                            GUILayout.Label(map.name, EditorStyles.boldLabel);
                            GUILayout.FlexibleSpace();
                            GUILayout.Label(map.state);
                        }
                        GUILayout.Label(map.details, EditorStyles.wordWrappedMiniLabel);
                        if (map.texture != null && GUILayout.Button(map.texture.name, EditorStyles.linkLabel))
                            EditorGUIUtility.PingObject(map.texture);
                    }
                }
                if (Event.current.type == EventType.Repaint){
                    float drawn = GUILayoutUtility.GetLastRect().yMax + 6;
                    if (Mathf.Abs(drawn - height) > 0.5f){
                        height = drawn;
                        editorWindow.Repaint();
                    }
                }
            }
        }
    }

#if VRC_SDK_VRCSDK3
    public class WaterMapsUploadHook : VRC.SDKBase.Editor.BuildPipeline.IVRCSDKBuildRequestedCallback {
        public int callbackOrder => -1;

        public bool OnBuildRequested(VRC.SDKBase.Editor.BuildPipeline.VRCSDKRequestedBuildType requestedBuildType){
            if (requestedBuildType != VRC.SDKBase.Editor.BuildPipeline.VRCSDKRequestedBuildType.Scene)
                return true;
            try {
                WaterMaps.BakeStale();
            }
            catch (Exception ex){
                Debug.LogError($"[Mochie Water] Couldn't bake the water maps before the upload: {ex}");
            }
            return true;
        }
    }
#endif
}
