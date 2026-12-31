using System.Collections.Generic;
using System.Linq;
using System.IO;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

namespace Mochie {

    // The water map, on the water's xz grid at its surface height: a coarse Texture2DArray whose r is the sky view, how much of
    // the sky's light gets into the water under a point past what's above it, g the moments' depth scale, a smooth upper bound
    // of the seabed, and b the seabed's depth straight under the point, which Water Mobile takes the water's depth from.
    // Beside it in the asset, the shore fix holds the lightmap offsets around land (MakeShoreFix), and the moments hold the sun
    // casters on a finer grid: whether anything above the surface blocks the sun ray through a point, else how deep the first
    // caster under it is, in a form whose mipmaps average them
    public static class WaterMapBaker {

        const float TexelSize = 0.1f;
        const float IOR = 1.333f;
        const int SkyDirections = 128;
        static readonly ShaderTagId lightMode = new ShaderTagId("LightMode");

        [MenuItem("CONTEXT/MeshRenderer/Bake Water Map")]
        static void BakeFromMenu(MenuCommand command){
            var water = (MeshRenderer)command.context;
            string path = GetDefaultPath(water);
            if (path == null){
                Debug.LogWarning("Save the scene before baking its water map.");
                return;
            }
            Bake(water, path);
        }

        [MenuItem("CONTEXT/MeshRenderer/Bake Water Map", true)]
        static bool CanBake(MenuCommand command){
            var water = command.context as MeshRenderer;
            return water != null && GetWaterMaterials(water).Count > 0;
        }

        static List<Material> GetWaterMaterials(Renderer water){
            var mats = new List<Material>();
            foreach (Material mat in water.sharedMaterials){
                if (mat != null && mat.HasProperty("_WaterMap") && !mats.Contains(mat))
                    mats.Add(mat);
            }
            return mats;
        }

        // Where the water's map goes: where its map already is, so a rebake keeps the asset, else beside the scene. Waters with
        // the same name would share a file there, so a map another water has goes under a new name
        internal static string GetDefaultPath(Renderer water){
            string scenePath = water.gameObject.scene.path;
            string folder = string.IsNullOrEmpty(scenePath) ? null : Path.Combine(Path.GetDirectoryName(scenePath), Path.GetFileNameWithoutExtension(scenePath)).Replace('\\', '/');
            List<Material> mats = GetWaterMaterials(water);
            foreach (Material mat in mats){
                Texture map = mat.GetTexture("_WaterMap");
                string existing = map != null ? AssetDatabase.GetAssetPath(map) : null;
                if (!string.IsNullOrEmpty(existing) && existing.EndsWith(".asset") && !IsOtherWaters(water, existing) && !IsOtherMaterials(mats, existing, folder))
                    return existing;
            }
            if (folder == null)
                return null;
            if (!AssetDatabase.IsValidFolder(folder))
                AssetDatabase.CreateFolder(Path.GetDirectoryName(folder).Replace('\\', '/'), Path.GetFileName(folder));
            return GetFreePath(water, folder + "/" + water.name + " Water Map.asset");
        }

        const string OwnerTag = "MochieWaterMap:";

        static string GetGuid(Material mat) => AssetDatabase.AssetPathToGUID(AssetDatabase.GetAssetPath(mat));

        // The map's import settings keep the material it was baked for
        static void SetOwner(string path, Material mat){
            string guid = GetGuid(mat);
            AssetImporter importer = AssetImporter.GetAtPath(path);
            if (guid == "" || importer == null || importer.userData == OwnerTag + guid)
                return;
            importer.userData = OwnerTag + guid;
            importer.SaveAndReimport();
        }

        // Whether the file was baked for a water that still has it and isn't one of these, also in scenes that aren't open.
        // Maps without an owner are from older versions: outside the scene's folder, any other water with the file has it
        internal static bool IsOtherMaterials(List<Material> own, string path, string folder = null){
            List<string> guids = own.ConvertAll(GetGuid);
            AssetImporter importer = AssetImporter.GetAtPath(path);
            if (importer != null && importer.userData.StartsWith(OwnerTag, System.StringComparison.Ordinal)){
                string owner = importer.userData.Substring(OwnerTag.Length);
                return !guids.Contains(owner) && HasFile(owner, path);
            }
            if (folder != null && path.StartsWith(folder + "/", System.StringComparison.Ordinal))
                return false;
            foreach (string guid in AssetDatabase.FindAssets("t:Material", new[] { "Assets" })){
                if (!guids.Contains(guid) && HasFile(guid, path))
                    return true;
            }
            return false;
        }

        static bool HasFile(string guid, string path){
            string matPath = AssetDatabase.GUIDToAssetPath(guid);
            if (matPath == "" || System.Array.IndexOf(AssetDatabase.GetDependencies(matPath, false), path) < 0)
                return false;
            var mat = AssetDatabase.LoadAssetAtPath<Material>(matPath);
            return mat != null && mat.HasProperty("_WaterMap");
        }

        // The path, or a new name beside it when another water has the file there
        internal static string GetFreePath(Renderer water, string path){
            return IsOtherWaters(water, path) ? AssetDatabase.GenerateUniqueAssetPath(path) : path;
        }

        // Whether a water other than this one has the file, as its mesh or in its own material's textures
        internal static bool IsOtherWaters(Renderer water, string path){
            Material[] own = water.sharedMaterials;
            for (int s = 0; s < SceneManager.sceneCount; s++){
                Scene scene = SceneManager.GetSceneAt(s);
                if (!scene.isLoaded)
                    continue;
                foreach (GameObject root in scene.GetRootGameObjects()){
                    foreach (MeshRenderer other in root.GetComponentsInChildren<MeshRenderer>(true)){
                        if (other == water)
                            continue;
                        bool isWater = false;
                        foreach (Material mat in other.sharedMaterials){
                            if (mat == null || !mat.HasProperty("_WaterMap"))
                                continue;
                            isWater = true;
                            if (System.Array.IndexOf(own, mat) >= 0)
                                continue;
                            foreach (int id in mat.GetTexturePropertyNameIDs()){
                                Texture tex = mat.GetTexture(id);
                                if (tex != null && AssetDatabase.GetAssetPath(tex) == path)
                                    return true;
                            }
                        }
                        if (isWater && other.TryGetComponent(out MeshFilter filter) && filter.sharedMesh != null && AssetDatabase.GetAssetPath(filter.sharedMesh) == path)
                            return true;
                    }
                }
            }
            return false;
        }

        public static Texture2DArray Bake(MeshRenderer water, string path){
            var filter = water.GetComponent<MeshFilter>();
            if (filter == null || filter.sharedMesh == null)
                return null;
            List<Material> mats = GetWaterMaterials(water);
            if (mats.Count == 0)
                return null;
            Bounds bounds = water.bounds;
            float height = water.transform.TransformPoint(filter.sharedMesh.bounds.center).y;
            var area = new Rect(bounds.min.x, bounds.min.z, bounds.size.x, bounds.size.z);
            offWater = water.gameObject.activeInHierarchy ? null : water.transform;
            try {
                Texture2D heights = MakeHeights(water, Path.GetFileNameWithoutExtension(path) + " Heights", out Vector4 heightsUV);
                Texture2DArray tex = Bake(area, height, GetSun(mats[0]), path, mats, GetLightmapTexelMeters(water), heights, heightsUV);
                if (tex != null){
                    bakeShore?.Invoke(water, mats, path, tex);
                    WaterAreaField.MakeWetness(water, mats, Path.GetDirectoryName(path).Replace('\\', '/'));
                }
                return tex;
            }
            finally {
                offWater = null;
            }
        }

        // The water that's baking, while it's off in the editor. What's off together with it counts as on
        static Transform offWater;

        internal static IEnumerable<T> FindOn<T>(GameObject root) where T : Component => root.GetComponentsInChildren<T>(offWater != null).Where(IsOn);

        static bool IsOn(Component c){
            if (c.gameObject.activeInHierarchy)
                return true;
            return offWater != null && IsOnWith(c.transform, offWater);
        }

        // Whether everything that turns an object off turns the water off too
        internal static bool IsOnWith(Transform t, Transform water){
            for (; t != null; t = t.parent){
                if (!t.gameObject.activeSelf && !water.IsChildOf(t))
                    return false;
            }
            return true;
        }

        // Mochie Pro's shore map, baked beside the water map
        internal static System.Func<MeshRenderer, List<Material>, string, Texture2DArray, bool> bakeShore;

        // The direction the water will light itself from: the realtime sun, else the baked one, else its own light direction.
        // A sun under the horizon counts as straight overhead, since most of the map doesn't need one
        internal static Vector3 GetSun(Material mat){
            Vector3 toSun = FindSun(mat);
            return toSun.y > 0.01f ? toSun : Vector3.up;
        }

        static Vector3 FindSun(Material mat){
            // Light Direction's override stands in for the scene's sun
            if (mat.HasProperty("_LightDirToggle") && mat.GetInt("_LightDirToggle") == 1)
                return ((Vector3)mat.GetVector("_LightDir")).normalized;
            Light sun = RenderSettings.sun;
            if (sun != null && sun.isActiveAndEnabled && sun.type == LightType.Directional && sun.lightmapBakeType != LightmapBakeType.Baked)
                return -sun.transform.forward;
            return WaterLightDirection.TryGetBakedSun(out Vector3 toSun) ? toSun : ((Vector3)mat.GetVector("_LightDir")).normalized;
        }

        public static Texture2DArray Bake(Rect area, float height, Vector3 toSun, string path, List<Material> mats, float lightmapTexel = 0, Texture2D heights = null, Vector4 heightsUV = default){
            toSun.Normalize();
            var casters = FindCasters(height, out float aboveRange, out float belowRange);
            area = ClampToCasters(area, toSun, casters, aboveRange);
            area = GetCoveredArea(area, height, toSun, casters, aboveRange, belowRange);
            // The Map Size is the stored moments' largest side, and the casters render at twice it
            int renderMax = 2 * GetMapSize(mats);
            int width = Mathf.Clamp(Mathf.CeilToInt(area.width / TexelSize), 64, renderMax);
            int length = Mathf.Clamp(Mathf.CeilToInt(area.height / TexelSize), 64, renderMax);

            // The sun casters render at the full grid and the moments keep them averaged to half, so thin casters keep their
            // share of shade. The sky view and the depth scale change slowly, so the coarse texture keeps them at a quarter
            ushort[] sunData = RenderSun(area, width, length, height, toSun, casters, aboveRange, belowRange);
            // Texels inside a caster, like the ground under a beach or a post, hold no water, but the water's edge and the swash
            // read them, so they take the values of the water texels nearest them
            bool[] inside = RenderInside(area, width, length, height, casters, aboveRange);
            ushort[] downData = RenderSun(area, width, length, height, Vector3.up, casters, aboveRange, belowRange);
            FillSunken(inside, downData, width, length);
            // The moments keep those texels blocked instead: a sun ray that meets the surface inside a post or the ground went
            // through it, so the water it would light stays in that shadow
            var momentsSun = (ushort[])sunData.Clone();
            ushort blocked = Mathf.FloatToHalf(1);
            for (int t = 0; t < inside.Length; t++){
                if (inside[t])
                    momentsSun[t * 2] = blocked;
            }
            float texelMeters = area.width / width;
            bool shoreline = GetShoreDistances(inside, width, length, area, out float[] shoreDistances, out Vector2[] shoreAways);
            // The distance to the water's edge, the shores and everything through the surface, for Edge Calm
            var edge = new float[width * length];
            for (int t = 0; t < edge.Length; t++)
                edge[t] = shoreline ? Mathf.Clamp(shoreDistances[t], -FillMeters, EdgeFar) : EdgeFar;
            FillInside(sunData, inside, width, length, Mathf.CeilToInt(FillMeters / texelMeters));
            float[] scale = GetDepthScale(sunData, width, length, texelMeters, belowRange);
            // The seabed straight down, where nothing under the surface reads as deep water. Inside a caster it takes the
            // nearest water's depth too, so a beach's shallows run out to the shoreline
            var seabed = new float[width * length];
            for (int t = 0; t < seabed.Length; t++)
                seabed[t] = Mathf.Min(Mathf.HalfToFloat(downData[t * 2 + 1]), NoSeabedDepth);
            FillInside(seabed, 1, inside, width, length, Mathf.CeilToInt(FillMeters / texelMeters));
            int halfW = Mathf.Max(width / 2, 1), halfH = Mathf.Max(length / 2, 1);
            int coarseW = Mathf.Max(width / 4, 1), coarseH = Mathf.Max(length / 4, 1);
            float[] sky = RenderSky(area, halfW, halfH, height, casters, aboveRange);
            FillInside(sky, 1, ShrinkMask(inside, width, length, halfW, halfH), halfW, halfH, Mathf.CeilToInt(FillMeters / (2 * texelMeters)));
            float[] halfScale = Downsample(scale, width, length, halfW, halfH, 1);
            float[] halfSeabed = Downsample(seabed, width, length, halfW, halfH, 1);
            float[] halfEdge = Downsample(edge, width, length, halfW, halfH, 1);
            var coarse = new float[halfW * halfH * 4];
            for (int t = 0; t < halfW * halfH; t++){
                coarse[t * 4] = Mathf.Clamp01(sky[t]);
                coarse[t * 4 + 1] = halfScale[t];
                coarse[t * 4 + 2] = halfSeabed[t];
                coarse[t * 4 + 3] = halfEdge[t];
            }
            coarse = Downsample(coarse, halfW, halfH, coarseW, coarseH, 4);
            var coarseData = new ushort[coarse.Length];
            for (int i = 0; i < coarse.Length; i++)
                coarseData[i] = Mathf.FloatToHalf(coarse[i]);

            // Mipmaps for the sky view, which deeper points read over a wider patch of the surface
            var made = new Texture2DArray(coarseW, coarseH, 1, TextureFormat.RGBAHalf, true, true) {
                name = Path.GetFileNameWithoutExtension(path),
                filterMode = FilterMode.Trilinear,
                wrapMode = TextureWrapMode.Clamp,
            };
            made.SetPixelData(coarseData, 0, 0);
            made.Apply(true, false);
            var tex = AssetDatabase.LoadAssetAtPath<Texture2DArray>(path);
            if (tex != null){
                EditorUtility.CopySerialized(made, tex);
                Object.DestroyImmediate(made);
            }
            else {
                AssetDatabase.CreateAsset(made, path);
                tex = made;
            }
            MakeUnreadable(tex);
            Texture2D moments = KeepSubAsset(path, tex, MakeMoments(momentsSun, scale, width, length, tex.name + " Moments"));
            Vector4 shoreFixUV = Vector4.zero;
            Texture2D shoreFix = shoreline ? MakeShoreFix(shoreDistances, shoreAways, width, length, area, lightmapTexel, tex.name + " Shore Fix", out shoreFixUV) : null;
            if (shoreFix != null)
                shoreFix = KeepSubAsset(path, tex, shoreFix);
            if (heights != null)
                heights = KeepSubAsset(path, tex, heights);
            AssetDatabase.SaveAssetIfDirty(tex);
            SetOwner(path, mats[0]);

            foreach (Material mat in mats){
                Undo.RecordObject(mat, "Bake Water Map");
                mat.SetTexture("_WaterMap", tex);
                mat.SetVector("_WaterMapUV", new Vector4(1 / area.width, 1 / area.height, -area.x / area.width, -area.y / area.height));
                mat.SetVector("_WaterSunMapDir", new Vector4(toSun.x, toSun.y, toSun.z, 1));
                mat.SetFloat("_WaterMapHeight", height);
                if (mat.HasProperty("_WaterMapMoments")){
                    mat.SetTexture("_WaterMapMoments", moments);
                    mat.SetVector("_WaterMapMomentsInfo", new Vector4(1, 0, 0, 0));
                }
                if (mat.HasProperty("_WaterMapShoreFix")){
                    mat.SetTexture("_WaterMapShoreFix", shoreFix);
                    mat.SetVector("_WaterMapShoreFixUV", shoreFix != null ? shoreFixUV : Vector4.zero);
                    WaterGUI.SetMobileKeywords(mat);
                }
                if (mat.HasProperty("_WaterMapHeights")){
                    mat.SetTexture("_WaterMapHeights", heights);
                    mat.SetVector("_WaterMapHeightsUV", heights != null ? heightsUV : Vector4.zero);
                }
                AssetDatabase.SaveAssetIfDirty(mat);
            }
            return tex;
        }

        // Water at several heights, like a river's steps or a pool under a waterfall, gets the lowest and highest rest surface over
        // each texel of its xz bounds in world space, from the water part's triangles facing up, at 0.25 m between 4 and 256
        // texels a side. Texels no triangle covers take their nearest neighbour's. Flat water and the ocean mesh get none
        const float HeightsTexel = 0.25f;

        static Texture2D MakeHeights(MeshRenderer water, string name, out Vector4 uv){
            uv = Vector4.zero;
            var filter = water.GetComponent<MeshFilter>();
            Mesh mesh = filter != null ? filter.sharedMesh : null;
            if (mesh == null || water.bounds.size.x > 2000 || water.bounds.size.z > 2000)
                return null;
            var vertices = new List<Vector3>();
            var marker = new List<Vector4>();
            mesh.GetVertices(vertices);
            mesh.GetUVs(7, marker);
            int count = vertices.Count;
            if (marker.Count == count){
                while (count > 0 && marker[count - 1].w > WaterUnderwater.MarkerFlag - 0.5f)
                    count--;
            }
            Matrix4x4 toWorld = water.transform.localToWorldMatrix;
            var world = new Vector3[count];
            for (int v = 0; v < count; v++)
                world[v] = toWorld.MultiplyPoint3x4(vertices[v]);
            int part = 0;
            Material[] rendererMats = water.sharedMaterials;
            for (int m = 0; m < rendererMats.Length; m++){
                if (rendererMats[m] != null && rendererMats[m].HasProperty("_WaterMap")){
                    part = m;
                    break;
                }
            }
            int[] triangles = mesh.GetTriangles(Mathf.Min(part, mesh.subMeshCount - 1));
            var up = new List<int>();
            float low = float.MaxValue, high = float.MinValue;
            Vector2 min = new Vector2(float.MaxValue, float.MaxValue), max = new Vector2(float.MinValue, float.MinValue);
            for (int t = 0; t + 2 < triangles.Length; t += 3){
                int a = triangles[t], b = triangles[t + 1], c = triangles[t + 2];
                if (a >= count || b >= count || c >= count)
                    continue;
                Vector3 normal = Vector3.Cross(world[b] - world[a], world[c] - world[a]);
                if (normal.y <= 0.3f * normal.magnitude)
                    continue;
                up.Add(a);
                up.Add(b);
                up.Add(c);
                foreach (int i in new[] { a, b, c }){
                    low = Mathf.Min(low, world[i].y);
                    high = Mathf.Max(high, world[i].y);
                    min = Vector2.Min(min, new Vector2(world[i].x, world[i].z));
                    max = Vector2.Max(max, new Vector2(world[i].x, world[i].z));
                }
            }
            if (up.Count == 0 || high - low < 0.01f)
                return null;
            int w = Mathf.Clamp(Mathf.CeilToInt((max.x - min.x) / HeightsTexel), 4, 256);
            int h = Mathf.Clamp(Mathf.CeilToInt((max.y - min.y) / HeightsTexel), 4, 256);
            float tx = Mathf.Max(max.x - min.x, 0.01f) / w, tz = Mathf.Max(max.y - min.y, 0.01f) / h;
            float reach = 0.71f * Mathf.Max(tx, tz);
            var lowest = new float[w * h];
            var highest = new float[w * h];
            for (int i = 0; i < lowest.Length; i++){
                lowest[i] = float.MaxValue;
                highest[i] = float.MinValue;
            }
            // Each triangle covers the texels whose middle is within half a texel's diagonal of it, at its height nearest that middle
            for (int t = 0; t < up.Count; t += 3){
                Vector3 a = world[up[t]], b = world[up[t + 1]], c = world[up[t + 2]];
                int x0 = Mathf.Max(Mathf.FloorToInt((Mathf.Min(a.x, b.x, c.x) - reach - min.x) / tx), 0);
                int x1 = Mathf.Min(Mathf.FloorToInt((Mathf.Max(a.x, b.x, c.x) + reach - min.x) / tx), w - 1);
                int z0 = Mathf.Max(Mathf.FloorToInt((Mathf.Min(a.z, b.z, c.z) - reach - min.y) / tz), 0);
                int z1 = Mathf.Min(Mathf.FloorToInt((Mathf.Max(a.z, b.z, c.z) + reach - min.y) / tz), h - 1);
                for (int z = z0; z <= z1; z++){
                    for (int x = x0; x <= x1; x++){
                        var p = new Vector2(min.x + (x + 0.5f) * tx, min.y + (z + 0.5f) * tz);
                        Vector3 near = GetNearestOnTriangle(p, a, b, c);
                        if ((new Vector2(near.x, near.z) - p).sqrMagnitude > reach * reach)
                            continue;
                        int i = z * w + x;
                        lowest[i] = Mathf.Min(lowest[i], near.y);
                        highest[i] = Mathf.Max(highest[i], near.y);
                    }
                }
            }
            var queue = new Queue<int>();
            for (int i = 0; i < lowest.Length; i++){
                if (lowest[i] != float.MaxValue)
                    queue.Enqueue(i);
            }
            while (queue.Count > 0){
                int i = queue.Dequeue();
                int x = i % w, z = i / w;
                foreach (int n in new[] { x > 0 ? i - 1 : -1, x < w - 1 ? i + 1 : -1, z > 0 ? i - w : -1, z < h - 1 ? i + w : -1 }){
                    if (n < 0 || lowest[n] != float.MaxValue)
                        continue;
                    lowest[n] = lowest[i];
                    highest[n] = highest[i];
                    queue.Enqueue(n);
                }
            }
            var data = new ushort[w * h * 2];
            for (int i = 0; i < w * h; i++){
                data[i * 2] = Mathf.FloatToHalf(lowest[i]);
                data[i * 2 + 1] = Mathf.FloatToHalf(highest[i]);
            }
            var tex = new Texture2D(w, h, TextureFormat.RGHalf, false, true) {
                name = name,
                filterMode = FilterMode.Point,
                wrapMode = TextureWrapMode.Clamp,
            };
            tex.SetPixelData(data, 0);
            tex.Apply(false, false);
            uv = new Vector4(1 / (w * tx), 1 / (h * tz), -min.x / (w * tx), -min.y / (h * tz));
            return tex;
        }

        // The point of a triangle nearest p in xz, with its height
        static Vector3 GetNearestOnTriangle(Vector2 p, Vector3 a, Vector3 b, Vector3 c){
            Vector2 a2 = new Vector2(a.x, a.z), b2 = new Vector2(b.x, b.z), c2 = new Vector2(c.x, c.z);
            float area = (b2.x - a2.x) * (c2.y - a2.y) - (c2.x - a2.x) * (b2.y - a2.y);
            if (Mathf.Abs(area) > 1e-10f){
                float u = ((b2.x - p.x) * (c2.y - p.y) - (c2.x - p.x) * (b2.y - p.y)) / area;
                float v = ((c2.x - p.x) * (a2.y - p.y) - (a2.x - p.x) * (c2.y - p.y)) / area;
                if (u >= 0 && v >= 0 && u + v <= 1)
                    return new Vector3(p.x, a.y * u + b.y * v + c.y * (1 - u - v), p.y);
            }
            Vector3 best = a;
            float bestDistance = float.MaxValue;
            foreach (var (s, e) in new[] { (a, b), (b, c), (c, a) }){
                Vector2 s2 = new Vector2(s.x, s.z), e2 = new Vector2(e.x, e.z);
                Vector2 d = e2 - s2;
                float k = d.sqrMagnitude > 0 ? Mathf.Clamp01(Vector2.Dot(p - s2, d) / d.sqrMagnitude) : 0;
                Vector3 q = Vector3.Lerp(s, e, k);
                float distance = (new Vector2(q.x, q.z) - p).sqrMagnitude;
                if (distance < bestDistance){
                    bestDistance = distance;
                    best = q;
                }
            }
            return best;
        }

        // The size of the water's lightmap texels on its surface in meters, or 0 while it isn't lightmapped
        public static float GetLightmapTexelMeters(MeshRenderer water){
            int index = water.lightmapIndex;
            LightmapData[] lightmaps = LightmapSettings.lightmaps;
            if (index < 0 || index >= lightmaps.Length || lightmaps[index].lightmapColor == null)
                return 0;
            var filter = water.GetComponent<MeshFilter>();
            Mesh mesh = filter != null ? filter.sharedMesh : null;
            if (mesh == null)
                return 0;
            Vector2[] uv = mesh.uv2.Length == mesh.vertexCount ? mesh.uv2 : mesh.uv;
            if (uv.Length != mesh.vertexCount)
                return 0;
            Vector3[] vertices = mesh.vertices;
            int[] triangles = mesh.triangles;
            Matrix4x4 toWorld = water.transform.localToWorldMatrix;
            double uvArea = 0, worldArea = 0;
            for (int t = 0; t + 2 < triangles.Length; t += 3){
                Vector2 a = uv[triangles[t]], b = uv[triangles[t + 1]], c = uv[triangles[t + 2]];
                uvArea += Mathf.Abs((b.x - a.x) * (c.y - a.y) - (c.x - a.x) * (b.y - a.y)) * 0.5;
                Vector3 pa = toWorld.MultiplyPoint3x4(vertices[triangles[t]]);
                worldArea += Vector3.Cross(toWorld.MultiplyPoint3x4(vertices[triangles[t + 1]]) - pa, toWorld.MultiplyPoint3x4(vertices[triangles[t + 2]]) - pa).magnitude * 0.5;
            }
            Vector4 st = water.lightmapScaleOffset;
            Texture2D lightmap = lightmaps[index].lightmapColor;
            double perMeter = System.Math.Sqrt(uvArea / System.Math.Max(worldArea, 1e-12) * System.Math.Abs(st.x * st.y) * lightmap.width * lightmap.height);
            return perMeter > 0 ? (float)(1 / perMeter) : 0;
        }

        // Lightmaps hold black where the water's rest surface is inside the ground, and waves lift that water over the shore. The
        // shore fix moves those reads off land: each texel within reach of land, or inside it as far as the swash runs, takes the
        // offset in meters that carries it straight away from land to reach past the shoreline. Reach is 2 lightmap texels, so the
        // lightmap's filtering stays off the black edge, plus half a texel of this grid for where the shoreline falls between
        // texels. Only the part around land is kept, with a border of no offset, at most ShoreFixMaxSize texels a side: a bigger
        // part is stored averaged over blocks of texels, and the reach grows by half a block
        const float DefaultLightmapTexel = 0.05f;
        const int ShoreFixMaxSize = 512;

        static Texture2D MakeShoreFix(float[] distances, Vector2[] aways, int width, int length, Rect area, float lightmapTexel, string name, out Vector4 uv){
            uv = Vector4.zero;
            float tx = area.width / width, tz = area.height / length;
            float half = 0.25f * (tx + tz);
            int x0 = width, z0 = length, x1 = -1, z1 = -1;
            float reachFull = 2 * (lightmapTexel > 0 ? lightmapTexel : DefaultLightmapTexel) + half;
            for (int z = 0; z < length; z++){
                for (int x = 0; x < width; x++){
                    int t = z * width + x;
                    if (distances[t] >= reachFull || distances[t] < -FillMeters)
                        continue;
                    x0 = Mathf.Min(x0, x);
                    z0 = Mathf.Min(z0, z);
                    x1 = Mathf.Max(x1, x);
                    z1 = Mathf.Max(z1, z);
                }
            }
            if (x1 < 0)
                return null;
            int block = Mathf.Max(1, Mathf.CeilToInt((Mathf.Max(x1 - x0, z1 - z0) + 3) / (float)ShoreFixMaxSize));
            float reach = 2 * (lightmapTexel > 0 ? lightmapTexel : DefaultLightmapTexel) + half * block;
            x0 = Mathf.Max(x0 - block, 0);
            z0 = Mathf.Max(z0 - block, 0);
            int w = Mathf.CeilToInt((Mathf.Min(x1 + block, width - 1) - x0 + 1) / (float)block);
            int h = Mathf.CeilToInt((Mathf.Min(z1 + block, length - 1) - z0 + 1) / (float)block);
            var data = new ushort[w * h * 2];
            bool any = false;
            for (int z = 0; z < h; z++){
                for (int x = 0; x < w; x++){
                    Vector2 sum = Vector2.zero;
                    int count = 0;
                    for (int bz = z0 + z * block; bz < Mathf.Min(z0 + (z + 1) * block, length); bz++){
                        for (int bx = x0 + x * block; bx < Mathf.Min(x0 + (x + 1) * block, width); bx++){
                            int t = bz * width + bx;
                            if (distances[t] < reach && distances[t] >= -FillMeters)
                                sum += aways[t] * (reach - distances[t]);
                            count++;
                        }
                    }
                    Vector2 offset = count > 0 ? sum / count : Vector2.zero;
                    any |= offset != Vector2.zero;
                    data[(z * w + x) * 2] = Mathf.FloatToHalf(offset.x);
                    data[(z * w + x) * 2 + 1] = Mathf.FloatToHalf(offset.y);
                }
            }
            if (!any)
                return null;
            var tex = new Texture2D(w, h, TextureFormat.RGHalf, false, true) {
                name = name,
                filterMode = FilterMode.Bilinear,
                wrapMode = TextureWrapMode.Clamp,
            };
            tex.SetPixelData(data, 0);
            tex.Apply(false, false);
            float sx = w * block * tx, sz = h * block * tz;
            float minX = area.xMin + x0 * tx, minZ = area.yMin + z0 * tz;
            uv = new Vector4(1 / sx, 1 / sz, -minX / sx, -minZ / sz);
            return tex;
        }

        // Each texel's signed distance to the shoreline in meters, below 0 inside land, and the way off land, from the nearest texel
        // across it. False with no land or no water in the map
        const float EdgeFar = 16;

        static bool GetShoreDistances(bool[] inside, int width, int length, Rect area, out float[] distances, out Vector2[] aways){
            distances = null;
            aways = null;
            int[] toLand = GetNearest(inside, true, width, length);
            int[] toWater = GetNearest(inside, false, width, length);
            if (toLand == null || toWater == null)
                return false;
            float tx = area.width / width, tz = area.height / length;
            float half = 0.25f * (tx + tz);
            distances = new float[width * length];
            aways = new Vector2[width * length];
            for (int z = 0; z < length; z++){
                for (int x = 0; x < width; x++){
                    int t = z * width + x;
                    int s = inside[t] ? toWater[t] : toLand[t];
                    var v = new Vector2((s % width - x) * tx, (s / width - z) * tz);
                    float far = v.magnitude;
                    distances[t] = inside[t] ? half - far : far - half;
                    aways[t] = inside[t] ? v / far : -v / far;
                }
            }
            return true;
        }

        // For each texel, the nearest texel whose mask is value (Danielsson's two passes over the 8 neighbours), or null with none
        static int[] GetNearest(bool[] mask, bool value, int w, int h){
            var near = new int[w * h];
            bool any = false;
            for (int i = 0; i < near.Length; i++){
                near[i] = mask[i] == value ? i : -1;
                any |= near[i] >= 0;
            }
            if (!any)
                return null;
            long Far(int s, int x, int z){
                long dx = s % w - x, dz = s / w - z;
                return dx * dx + dz * dz;
            }
            void Try(int x, int z, int nx, int nz){
                if (nx < 0 || nz < 0 || nx >= w || nz >= h)
                    return;
                int candidate = near[nz * w + nx];
                int i = z * w + x;
                if (candidate >= 0 && (near[i] < 0 || Far(candidate, x, z) < Far(near[i], x, z)))
                    near[i] = candidate;
            }
            for (int z = 0; z < h; z++){
                for (int x = 0; x < w; x++){
                    Try(x, z, x - 1, z);
                    Try(x, z, x - 1, z - 1);
                    Try(x, z, x, z - 1);
                    Try(x, z, x + 1, z - 1);
                }
                for (int x = w - 1; x >= 0; x--)
                    Try(x, z, x + 1, z);
            }
            for (int z = h - 1; z >= 0; z--){
                for (int x = w - 1; x >= 0; x--){
                    Try(x, z, x + 1, z);
                    Try(x, z, x + 1, z + 1);
                    Try(x, z, x, z + 1);
                    Try(x, z, x - 1, z + 1);
                }
                for (int x = 0; x < w; x++)
                    Try(x, z, x - 1, z);
            }
            return near;
        }

        static int GetMapSize(List<Material> mats){
            foreach (Material mat in mats){
                if (mat.HasProperty("_WaterMapSize"))
                    return Mathf.Clamp(Mathf.ClosestPowerOfTwo(mat.GetInt("_WaterMapSize")), 256, 2048);
            }
            return 1024;
        }

        // Static opaque renderers with shadow caster passes, and how far above and below the surface they reach
        static List<(Renderer renderer, Material mat, int subMesh, int pass)> FindCasters(float height, out float aboveRange, out float belowRange){
            var casters = new List<(Renderer renderer, Material mat, int subMesh, int pass)>();
            float bottom = height, top = height;
            foreach (MeshRenderer renderer in Object.FindObjectsOfType<MeshRenderer>(offWater != null)){
                if (!renderer.enabled || !IsOn(renderer) || !IsCaster(renderer))
                    continue;
                int subMeshes = renderer.GetComponent<MeshFilter>().sharedMesh.subMeshCount;
                Material[] rendererMats = renderer.sharedMaterials;
                for (int s = 0; s < rendererMats.Length; s++){
                    int pass = GetCasterPass(rendererMats[s]);
                    if (pass >= 0)
                        casters.Add((renderer, rendererMats[s], Mathf.Min(s, subMeshes - 1), pass));
                }
                bottom = Mathf.Min(bottom, renderer.bounds.min.y);
                top = Mathf.Max(top, renderer.bounds.max.y);
            }
            aboveRange = top - height + 1;
            belowRange = height - bottom + 1;
            return casters;
        }

        internal static bool IsCaster(MeshRenderer renderer){
            if (renderer.shadowCastingMode == ShadowCastingMode.Off || (GameObjectUtility.GetStaticEditorFlags(renderer.gameObject) & StaticEditorFlags.ContributeGI) == 0)
                return false;
            if (!renderer.TryGetComponent(out MeshFilter filter) || filter.sharedMesh == null)
                return false;
            return System.Array.Exists(renderer.sharedMaterials, m => GetCasterPass(m) >= 0);
        }

        // Unity leaves transparent queues out of its shadow maps too
        static int GetCasterPass(Material mat){
            if (mat == null || mat.renderQueue > 2500 || mat.HasProperty("_WaterMap") || mat.shader.name.Contains("Water"))
                return -1;
            return GetShadowCasterPass(mat);
        }

        // How much of the surface (m2) or of a point's sky objects have to change before the map bakes again
        const float ChangedArea = 0.1f, ChangedSky = 0.02f;
        const int ChangeSize = 1024;
        static Material boxMat;

        // Whether objects that came, went or moved would show in the water's map. Their bounding boxes stand in for them, drawn
        // after everything that stayed, so what's hidden from the water behind other objects doesn't count
        internal static bool IsMapChanged(MeshRenderer water, List<Bounds> boxes, HashSet<int> changed){
            Material mat = GetWaterMaterials(water)[0];
            float height = water.transform.TransformPoint(water.GetComponent<MeshFilter>().sharedMesh.bounds.center).y;
            Vector3 toSun = GetSun(mat).normalized;
            var casters = FindCasters(height, out float aboveRange, out float belowRange);
            casters.RemoveAll(c => changed.Contains(c.renderer.GetInstanceID()));
            Vector2 lo = Vector2.positiveInfinity, hi = Vector2.negativeInfinity;
            var slope = new Vector2(toSun.x, toSun.z) / toSun.y;
            float skyShare = 0;
            foreach (Bounds box in boxes){
                aboveRange = Mathf.Max(aboveRange, box.max.y - height + 1);
                belowRange = Mathf.Max(belowRange, height - box.min.y + 1);
                foreach (Vector2 shift in new[] { Vector2.zero, slope * (height - box.min.y), slope * (height - box.max.y) }){
                    lo = Vector2.Min(lo, new Vector2(box.min.x, box.min.z) + shift);
                    hi = Vector2.Max(hi, new Vector2(box.max.x, box.max.z) + shift);
                }
                // The most of the sky it can cover for the water right under it
                float radius = box.extents.magnitude, up = box.center.y - height;
                if (box.max.y > height)
                    skyShare += up > radius ? radius * radius / (up * up) : 1;
            }
            boxMat = new Material(Shader.Find("Standard"));
            try {
                Bounds bounds = water.bounds;
                Rect area = Rect.MinMaxRect(Mathf.Max(lo.x, bounds.min.x), Mathf.Max(lo.y, bounds.min.z), Mathf.Min(hi.x, bounds.max.x), Mathf.Min(hi.y, bounds.max.z));
                if (area.width > 0 && area.height > 0 && IsSurfaceChanged(area, height, toSun, casters, boxes, aboveRange, belowRange))
                    return true;
                Vector4 uv = mat.GetVector("_WaterMapUV");
                if (skyShare < ChangedSky || uv.x <= 0 || uv.y <= 0)
                    return false;
                area = new Rect(-uv.z / uv.x, -uv.w / uv.y, 1 / uv.x, 1 / uv.y);
                int width = Mathf.Clamp(Mathf.CeilToInt(area.width / (4 * TexelSize)), 16, ChangeSize / 4);
                int length = Mathf.Clamp(Mathf.CeilToInt(area.height / (4 * TexelSize)), 16, ChangeSize / 4);
                return System.Array.Exists(RenderSky(area, width, length, height, casters, aboveRange, boxes), share => share > ChangedSky);
            }
            finally {
                Object.DestroyImmediate(boxMat);
            }
        }

        static bool IsSurfaceChanged(Rect area, float height, Vector3 toSun, List<(Renderer renderer, Material mat, int subMesh, int pass)> casters, List<Bounds> boxes, float aboveRange, float belowRange){
            float texel = Mathf.Max(TexelSize, Mathf.Max(area.width, area.height) / ChangeSize);
            int width = Mathf.Max(Mathf.CeilToInt(area.width / texel), 1), length = Mathf.Max(Mathf.CeilToInt(area.height / texel), 1);
            bool[] inside = RenderInside(area, width, length, height, casters, aboveRange);
            // Only what goes through the surface can put water inside it
            List<Bounds> through = boxes.FindAll(b => b.min.y < height && b.max.y > height);
            bool[] insideAfter = through.Count > 0 ? RenderInside(area, width, length, height, casters, aboveRange, through) : inside;
            int limit = Mathf.FloorToInt(ChangedArea * width * length / (area.width * area.height));
            foreach (Vector3 dir in new[] { toSun, Vector3.up }){
                ushort[] before = RenderSun(area, width, length, height, dir, casters, aboveRange, belowRange);
                ushort[] after = RenderSun(area, width, length, height, dir, casters, aboveRange, belowRange, boxes);
                bool sun = dir == toSun;
                int count = 0;
                for (int t = 0; t < inside.Length; t++){
                    if (inside[t] != insideAfter[t] || (!inside[t] && (before[t * 2 + 1] != after[t * 2 + 1] || (sun && before[t * 2] != after[t * 2]))))
                        count++;
                }
                if (count > limit)
                    return true;
            }
            return false;
        }

        // The map covers only where it changes anything. A survey of the whole water at 1 m finds where something above the
        // surface blocks the sun, where a caster under it is shallower than the seabed around it, and where the seabed is
        // shallow, and the map takes the box around those plus a margin. Past it the water reads as lit, under an open sky
        const float SurveyTexel = 1, SurveyMargin = 8;

        // On water too big for the survey's 1 m grid, like an ocean mesh, the survey only looks around the casters and their
        // shadows, so its grid stays fine enough to find them
        static Rect ClampToCasters(Rect area, Vector3 toSun, List<(Renderer renderer, Material mat, int subMesh, int pass)> casters, float aboveRange){
            if (casters.Count == 0 || Mathf.Max(area.width, area.height) <= 512 * SurveyTexel)
                return area;
            float shadow = new Vector2(toSun.x, toSun.z).magnitude / Mathf.Max(toSun.y, 0.01f);
            float reach = SurveyMargin + aboveRange * Mathf.Max(shadow, 1);
            float xMin = float.MaxValue, zMin = float.MaxValue, xMax = float.MinValue, zMax = float.MinValue;
            foreach (var caster in casters){
                Bounds bounds = caster.renderer.bounds;
                xMin = Mathf.Min(xMin, bounds.min.x);
                zMin = Mathf.Min(zMin, bounds.min.z);
                xMax = Mathf.Max(xMax, bounds.max.x);
                zMax = Mathf.Max(zMax, bounds.max.z);
            }
            Rect near = Rect.MinMaxRect(Mathf.Max(xMin - reach, area.xMin), Mathf.Max(zMin - reach, area.yMin), Mathf.Min(xMax + reach, area.xMax), Mathf.Min(zMax + reach, area.yMax));
            return near.width > 0 && near.height > 0 ? near : area;
        }

        static Rect GetCoveredArea(Rect area, float height, Vector3 toSun, List<(Renderer renderer, Material mat, int subMesh, int pass)> casters, float aboveRange, float belowRange){
            int width = Mathf.Clamp(Mathf.CeilToInt(area.width / SurveyTexel), 16, 512);
            int length = Mathf.Clamp(Mathf.CeilToInt(area.height / SurveyTexel), 16, 512);
            ushort[] sun = RenderSun(area, width, length, height, toSun, casters, aboveRange, belowRange);
            float[] bound = GetDepthScale(sun, width, length, area.width / width, belowRange);
            int x0 = width, x1 = -1, z0 = length, z1 = -1;
            for (int z = 0; z < length; z++){
                for (int x = 0; x < width; x++){
                    int t = z * width + x;
                    bool blocked = Mathf.HalfToFloat(sun[t * 2]) > 0.5f;
                    float depth = Mathf.Min(Mathf.HalfToFloat(sun[t * 2 + 1]), belowRange);
                    bool caster = depth < bound[t] - ScaleMargin - 1;
                    bool shallow = bound[t] - ScaleMargin < 2;
                    if (!blocked && !caster && !shallow)
                        continue;
                    x0 = Mathf.Min(x0, x);
                    x1 = Mathf.Max(x1, x);
                    z0 = Mathf.Min(z0, z);
                    z1 = Mathf.Max(z1, z);
                }
            }
            if (x1 < 0)
                return area;
            float tx = area.width / width, tz = area.height / length;
            return Rect.MinMaxRect(
                Mathf.Max(area.x + x0 * tx - SurveyMargin, area.xMin), Mathf.Max(area.y + z0 * tz - SurveyMargin, area.yMin),
                Mathf.Min(area.x + (x1 + 1) * tx + SurveyMargin, area.xMax), Mathf.Min(area.y + (z1 + 1) * tz + SurveyMargin, area.yMax));
        }

        // The sun casters on the grid: r is whether anything above the surface blocks the sun ray through a texel, g how deep
        // the first caster under it is, as half floats
        static ushort[] RenderSun(Rect area, int width, int length, float height, Vector3 toSun, List<(Renderer renderer, Material mat, int subMesh, int pass)> casters, float aboveRange, float belowRange, List<Bounds> boxes = null){
            var above = new RenderTexture(width, length, 24, RenderTextureFormat.Depth);
            var below = new RenderTexture(width, length, 24, RenderTextureFormat.Depth);
            var sun = new RenderTexture(width, length, 0, RenderTextureFormat.RGHalf, RenderTextureReadWrite.Linear);
            foreach (var rt in new[] { above, below, sun })
                rt.Create();
            // The casters' own shadow caster passes, with no bias and no near plane clamp
            var cmd = new CommandBuffer { name = "Bake Water Map" };
            cmd.SetGlobalVector("unity_LightShadowBias", Vector4.zero);
            cmd.EnableShaderKeyword("SHADOWS_DEPTH");
            foreach (var (target, start, range) in new[] { (above, height + aboveRange, aboveRange), (below, height, belowRange) })
                DrawCasters(cmd, casters, target, GetGridMatrix(area, height, toSun, start, range), boxes);
            cmd.DisableShaderKeyword("SHADOWS_DEPTH");
            Graphics.ExecuteCommandBuffer(cmd);
            cmd.Release();
            var resolve = new Material(Shader.Find("Hidden/Mochie/Water Map Resolve"));
            resolve.SetTexture("_AboveDepth", above);
            resolve.SetTexture("_BelowDepth", below);
            resolve.SetFloat("_BelowRange", belowRange);
            Graphics.Blit(null, sun, resolve, 0);
            Object.DestroyImmediate(resolve);
            AsyncGPUReadbackRequest request = AsyncGPUReadback.Request(sun);
            request.WaitForCompletion();
            ushort[] data = request.GetData<ushort>().ToArray();
            RenderTexture.active = null;
            foreach (var rt in new[] { above, below, sun }){
                rt.Release();
                Object.DestroyImmediate(rt);
            }
            return data;
        }

        // Texels whose surface point is inside a caster: straight up from the surface, the lowest face is a top facing up rather
        // than an underside facing down. Depth counts up from the surface, so each texel keeps the lowest face above it, and
        // inverting the culling keeps the faces facing down instead
        static bool[] RenderInside(Rect area, int width, int length, float height, List<(Renderer renderer, Material mat, int subMesh, int pass)> casters, float aboveRange, List<Bounds> boxes = null){
            var up = new RenderTexture(width, length, 24, RenderTextureFormat.Depth);
            var down = new RenderTexture(width, length, 24, RenderTextureFormat.Depth);
            var inside = new RenderTexture(width, length, 0, RenderTextureFormat.RHalf, RenderTextureReadWrite.Linear);
            foreach (var rt in new[] { up, down, inside })
                rt.Create();
            Matrix4x4 grid = GetGridMatrix(area, height, Vector3.up, height, aboveRange);
            grid.m21 = 2 / aboveRange;
            grid.m23 = -2 * height / aboveRange - 1;
            var cmd = new CommandBuffer { name = "Bake Water Map" };
            cmd.SetGlobalVector("unity_LightShadowBias", Vector4.zero);
            cmd.EnableShaderKeyword("SHADOWS_DEPTH");
            DrawCasters(cmd, casters, up, grid, boxes);
            cmd.SetInvertCulling(true);
            DrawCasters(cmd, casters, down, grid, boxes);
            cmd.SetInvertCulling(false);
            cmd.DisableShaderKeyword("SHADOWS_DEPTH");
            Graphics.ExecuteCommandBuffer(cmd);
            cmd.Release();
            var resolve = new Material(Shader.Find("Hidden/Mochie/Water Map Resolve"));
            resolve.SetTexture("_UpFacing", up);
            resolve.SetTexture("_DownFacing", down);
            Graphics.Blit(null, inside, resolve, 2);
            Object.DestroyImmediate(resolve);
            AsyncGPUReadbackRequest request = AsyncGPUReadback.Request(inside);
            request.WaitForCompletion();
            ushort[] data = request.GetData<ushort>().ToArray();
            RenderTexture.active = null;
            foreach (var rt in new[] { up, down, inside }){
                rt.Release();
                Object.DestroyImmediate(rt);
            }
            return data.Select(v => Mathf.HalfToFloat(v) > 0.5f).ToArray();
        }

        // A stone sunk into the ground shows its underside before the ground's top, so it reads as water with no seabed. It's inside
        // too where it touches the ground and no open water
        static void FillSunken(bool[] inside, ushort[] downData, int w, int h){
            var seen = new bool[inside.Length];
            var part = new List<int>();
            for (int start = 0; start < inside.Length; start++){
                if (inside[start] || seen[start] || !HasNoSeabed(downData, start) || !IsCovered(downData, start))
                    continue;
                bool ground = false, open = false;
                part.Clear();
                part.Add(start);
                seen[start] = true;
                for (int k = 0; k < part.Count; k++){
                    int x = part[k] % w, z = part[k] / w;
                    for (int nz = Mathf.Max(z - 1, 0); nz <= Mathf.Min(z + 1, h - 1); nz++){
                        for (int nx = Mathf.Max(x - 1, 0); nx <= Mathf.Min(x + 1, w - 1); nx++){
                            int i = nz * w + nx;
                            if (inside[i])
                                ground = true;
                            else if (!seen[i] && HasNoSeabed(downData, i)){
                                if (IsCovered(downData, i)){
                                    seen[i] = true;
                                    part.Add(i);
                                }
                                else open = true;
                            }
                        }
                    }
                }
                if (ground && !open){
                    foreach (int i in part)
                        inside[i] = true;
                }
            }
        }

        static bool HasNoSeabed(ushort[] downData, int i) => Mathf.HalfToFloat(downData[i * 2 + 1]) > NoSeabedDepth;
        static bool IsCovered(ushort[] downData, int i) => Mathf.HalfToFloat(downData[i * 2]) > 0.5f;

        // How far inside a caster the nearest water's values reach, past the farthest the swash runs up a beach
        const float FillMeters = 4;
        const float NoSeabedDepth = 1000;

        // Each ring of texels inside a caster takes the mean of its neighbors that are water or already filled, out to rings
        // texels from the water
        static void FillInside(float[] data, int channels, bool[] inside, int w, int h, int rings){
            var known = new bool[w * h];
            var queued = new bool[w * h];
            for (int i = 0; i < known.Length; i++)
                known[i] = !inside[i];
            var ring = new List<int>();
            for (int i = 0; i < known.Length; i++){
                if (!known[i] && HasKnownNeighbor(known, i, w, h)){
                    ring.Add(i);
                    queued[i] = true;
                }
            }
            var mean = new float[channels];
            for (int r = 0; r < rings && ring.Count > 0; r++){
                var values = new float[ring.Count * channels];
                for (int k = 0; k < ring.Count; k++){
                    int x = ring[k] % w, z = ring[k] / w, n = 0;
                    System.Array.Clear(mean, 0, channels);
                    for (int nz = Mathf.Max(z - 1, 0); nz <= Mathf.Min(z + 1, h - 1); nz++){
                        for (int nx = Mathf.Max(x - 1, 0); nx <= Mathf.Min(x + 1, w - 1); nx++){
                            if (!known[nz * w + nx])
                                continue;
                            for (int c = 0; c < channels; c++)
                                mean[c] += data[(nz * w + nx) * channels + c];
                            n++;
                        }
                    }
                    for (int c = 0; c < channels; c++)
                        values[k * channels + c] = mean[c] / n;
                }
                var next = new List<int>();
                for (int k = 0; k < ring.Count; k++){
                    for (int c = 0; c < channels; c++)
                        data[ring[k] * channels + c] = values[k * channels + c];
                    known[ring[k]] = true;
                }
                foreach (int i in ring){
                    int x = i % w, z = i / w;
                    for (int nz = Mathf.Max(z - 1, 0); nz <= Mathf.Min(z + 1, h - 1); nz++){
                        for (int nx = Mathf.Max(x - 1, 0); nx <= Mathf.Min(x + 1, w - 1); nx++){
                            int j = nz * w + nx;
                            if (!known[j] && !queued[j]){
                                queued[j] = true;
                                next.Add(j);
                            }
                        }
                    }
                }
                ring = next;
            }
        }

        static void FillInside(ushort[] halves, bool[] inside, int w, int h, int rings){
            var data = new float[halves.Length];
            for (int i = 0; i < data.Length; i++)
                data[i] = Mathf.HalfToFloat(halves[i]);
            FillInside(data, halves.Length / (w * h), inside, w, h, rings);
            for (int i = 0; i < data.Length; i++)
                halves[i] = Mathf.FloatToHalf(data[i]);
        }

        static bool HasKnownNeighbor(bool[] known, int i, int w, int h){
            int x = i % w, z = i / w;
            for (int nz = Mathf.Max(z - 1, 0); nz <= Mathf.Min(z + 1, h - 1); nz++){
                for (int nx = Mathf.Max(x - 1, 0); nx <= Mathf.Min(x + 1, w - 1); nx++){
                    if (known[nz * w + nx])
                        return true;
                }
            }
            return false;
        }

        // A coarser grid's texel is inside where most of the texels it covers are
        static bool[] ShrinkMask(bool[] mask, int w, int h, int nw, int nh){
            var dst = new bool[nw * nh];
            for (int z = 0; z < nh; z++){
                int z0 = z * h / nh, z1 = Mathf.Max((z + 1) * h / nh, z0 + 1);
                for (int x = 0; x < nw; x++){
                    int x0 = x * w / nw, x1 = Mathf.Max((x + 1) * w / nw, x0 + 1);
                    int count = 0;
                    for (int zz = z0; zz < z1; zz++){
                        for (int xx = x0; xx < x1; xx++){
                            if (mask[zz * w + xx])
                                count++;
                        }
                    }
                    dst[z * nw + x] = count * 2 > (z1 - z0) * (x1 - x0);
                }
            }
            return dst;
        }

        // The sky view: the casters above the surface along each of the sky's directions, and each direction that's open adds
        // its share. With boxes, only the share they take
        static float[] RenderSky(Rect area, int width, int length, float height, List<(Renderer renderer, Material mat, int subMesh, int pass)> casters, float aboveRange, List<Bounds> boxes = null){
            var skyDepth = new RenderTexture(width, length, 24, RenderTextureFormat.Depth);
            var sky = new RenderTexture(width, length, 0, RenderTextureFormat.RFloat, RenderTextureReadWrite.Linear);
            skyDepth.Create();
            sky.Create();
            Graphics.SetRenderTarget(sky);
            GL.Clear(false, true, Color.clear);
            GetSkyDirections(out Vector3[] skyDirs, out float[] skyWeights);
            var resolve = new Material(Shader.Find("Hidden/Mochie/Water Map Resolve"));
            resolve.SetTexture("_AboveDepth", skyDepth);
            var cmd = new CommandBuffer { name = "Bake Water Map" };
            for (int d = 0; d < skyDirs.Length; d++){
                cmd.SetGlobalVector("unity_LightShadowBias", Vector4.zero);
                cmd.EnableShaderKeyword("SHADOWS_DEPTH");
                DrawCasters(cmd, casters, skyDepth, GetGridMatrix(area, height, skyDirs[d], height + aboveRange, aboveRange));
                cmd.DisableShaderKeyword("SHADOWS_DEPTH");
                Graphics.ExecuteCommandBuffer(cmd);
                cmd.Clear();
                resolve.SetFloat("_SkyWeight", skyWeights[d]);
                Graphics.Blit(null, sky, resolve, 1);
                if (boxes == null)
                    continue;
                cmd.EnableShaderKeyword("SHADOWS_DEPTH");
                cmd.SetRenderTarget(skyDepth);
                cmd.SetViewProjectionMatrices(Matrix4x4.identity, GetGridMatrix(area, height, skyDirs[d], height + aboveRange, aboveRange));
                DrawBoxes(cmd, boxes);
                cmd.DisableShaderKeyword("SHADOWS_DEPTH");
                Graphics.ExecuteCommandBuffer(cmd);
                cmd.Clear();
                resolve.SetFloat("_SkyWeight", -skyWeights[d]);
                Graphics.Blit(null, sky, resolve, 1);
            }
            cmd.Release();
            Object.DestroyImmediate(resolve);
            AsyncGPUReadbackRequest request = AsyncGPUReadback.Request(sky);
            request.WaitForCompletion();
            float[] data = request.GetData<float>().ToArray();
            RenderTexture.active = null;
            foreach (var rt in new[] { skyDepth, sky }){
                rt.Release();
                Object.DestroyImmediate(rt);
            }
            return data;
        }

        // A smooth upper bound of the seabed for each texel, in meters: the deepest first caster within a few meters, blurred,
        // plus a margin. The moments scale each texel's depth to it, so shallow water keeps its depth precision. The bound takes
        // the deepest over a wider area than the blur, so no texel's own caster is deeper than it
        const float ScaleBlock = 0.5f, ScaleBlur = 3, ScaleMargin = 1, ScaleMin = 1;

        static float[] GetDepthScale(ushort[] sun, int width, int length, float texelMeters, float belowRange){
            int block = Mathf.Max(1, Mathf.RoundToInt(ScaleBlock / texelMeters));
            int bw = (width + block - 1) / block, bh = (length + block - 1) / block;
            var deepest = new float[bw * bh];
            for (int z = 0; z < length; z++){
                for (int x = 0; x < width; x++){
                    float g = Mathf.Min(Mathf.HalfToFloat(sun[(z * width + x) * 2 + 1]), belowRange);
                    int b = z / block * bw + x / block;
                    deepest[b] = Mathf.Max(deepest[b], g);
                }
            }
            int blur = Mathf.Max(1, Mathf.RoundToInt(ScaleBlur / (block * texelMeters)));
            float[] bound = Filter(Filter(deepest, bw, bh, blur + 2, true), bw, bh, blur, false);
            var scale = new float[width * length];
            for (int z = 0; z < length; z++){
                float fz = (z + 0.5f) / block - 0.5f;
                int za = Mathf.Clamp(Mathf.FloorToInt(fz), 0, bh - 1), zb = Mathf.Clamp(Mathf.FloorToInt(fz) + 1, 0, bh - 1);
                float wz = fz - Mathf.Floor(fz);
                for (int x = 0; x < width; x++){
                    float fx = (x + 0.5f) / block - 0.5f;
                    int xa = Mathf.Clamp(Mathf.FloorToInt(fx), 0, bw - 1), xb = Mathf.Clamp(Mathf.FloorToInt(fx) + 1, 0, bw - 1);
                    float wx = fx - Mathf.Floor(fx);
                    float v = Mathf.Lerp(Mathf.Lerp(bound[za * bw + xa], bound[za * bw + xb], wx), Mathf.Lerp(bound[zb * bw + xa], bound[zb * bw + xb], wx), wz);
                    scale[z * width + x] = Mathf.Max(v + ScaleMargin, ScaleMin);
                }
            }
            return scale;
        }

        // A separable filter over radius texels: the maximum, or the mean
        static float[] Filter(float[] src, int w, int h, int radius, bool max){
            var rows = new float[w * h];
            var dst = new float[w * h];
            for (int z = 0; z < h; z++){
                for (int x = 0; x < w; x++){
                    float v = max ? 0 : 0;
                    int n = 0;
                    for (int d = Mathf.Max(x - radius, 0); d <= Mathf.Min(x + radius, w - 1); d++){
                        v = max ? Mathf.Max(v, src[z * w + d]) : v + src[z * w + d];
                        n++;
                    }
                    rows[z * w + x] = max ? v : v / n;
                }
            }
            for (int z = 0; z < h; z++){
                for (int x = 0; x < w; x++){
                    float v = 0;
                    int n = 0;
                    for (int d = Mathf.Max(z - radius, 0); d <= Mathf.Min(z + radius, h - 1); d++){
                        v = max ? Mathf.Max(v, rows[d * w + x]) : v + rows[d * w + x];
                        n++;
                    }
                    dst[z * w + x] = max ? v : v / n;
                }
            }
            return dst;
        }

        // A texture stored beside the water map in its asset, replacing the one of the same name so materials keep it
        static Texture2D KeepSubAsset(string path, Object main, Texture2D made){
            foreach (Object asset in AssetDatabase.LoadAllAssetsAtPath(path)){
                if (asset is Texture2D found && found.name == made.name){
                    EditorUtility.CopySerialized(made, found);
                    Object.DestroyImmediate(made);
                    MakeUnreadable(found);
                    return found;
                }
            }
            AssetDatabase.AddObjectToAsset(made, main);
            MakeUnreadable(made);
            return made;
        }

        // Only the GPU reads baked maps, so builds don't need a second copy of them in RAM
        internal static void MakeUnreadable(Object map){
            var so = new SerializedObject(map);
            so.FindProperty("m_IsReadable").boolValue = false;
            so.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(map);
        }

        // The casters as 4 moments of one depth per texel (Peters and Klein 2015): z is 0 where something above the surface
        // blocks the sun ray, else the first caster under the surface, scaled so the surface is 0.01 and the texel's depth scale
        // is 1. The moments are stored with their optimized 16-bit transform, which is linear, so the mipmaps average the depths'
        // distribution over each patch
        static readonly float[,] MomentTransform = {
            {-2.07224649f, 13.7948857237f, 0.105877704f, 9.7924062118f},
            {32.23703778f, -59.4683975703f, -1.9077466311f, -33.7652110555f},
            {-68.571074599f, 82.0359750338f, 9.3496555107f, 47.9456096605f},
            {39.3703274134f, -35.364903257f, -6.6543490743f, -23.9728048165f},
        };
        const float MomentOffset = 0.035955884801f;

        static Texture2D MakeMoments(ushort[] sun, float[] scale, int width, int length, string name){
            int texels = width * length;
            var level = new float[texels * 4];
            var z = new float[4];
            for (int t = 0; t < texels; t++){
                bool above = Mathf.HalfToFloat(sun[t * 2]) > 0.5f;
                float depth = above ? 0 : 0.01f + 0.99f * Mathf.Min(Mathf.HalfToFloat(sun[t * 2 + 1]) / scale[t], 1);
                z[0] = depth;
                z[1] = depth * depth;
                z[2] = z[1] * depth;
                z[3] = z[1] * z[1];
                for (int j = 0; j < 4; j++){
                    float o = z[0] * MomentTransform[0, j] + z[1] * MomentTransform[1, j] + z[2] * MomentTransform[2, j] + z[3] * MomentTransform[3, j];
                    level[t * 4 + j] = Mathf.Clamp01(o + (j == 0 ? MomentOffset : 0));
                }
            }
            int w = Mathf.Max(width / 2, 1), h = Mathf.Max(length / 2, 1);
            level = Downsample(level, width, length, w, h, 4);
            int mips = 1 + Mathf.FloorToInt(Mathf.Log(Mathf.Max(w, h), 2));
            var tex = new Texture2D(w, h, TextureFormat.RGBA64, mips, true) {
                name = name,
                filterMode = FilterMode.Trilinear,
                wrapMode = TextureWrapMode.Clamp,
            };
            for (int m = 0; m < mips; m++){
                var data = new ushort[w * h * 4];
                for (int i = 0; i < data.Length; i++)
                    data[i] = (ushort)Mathf.RoundToInt(level[i] * 65535);
                tex.SetPixelData(data, m);
                if (m == mips - 1)
                    break;
                int nw = Mathf.Max(w / 2, 1), nh = Mathf.Max(h / 2, 1);
                level = Downsample(level, w, h, nw, nh, 4);
                w = nw;
                h = nh;
            }
            tex.Apply(false, false);
            return tex;
        }

        // Each texel of the smaller size averages the area of the larger one it covers, so odd sizes lose nothing
        static float[] Downsample(float[] src, int w, int h, int nw, int nh, int channels){
            var dst = new float[nw * nh * channels];
            var sum = new float[channels];
            float sx = (float)w / nw, sy = (float)h / nh;
            for (int y = 0; y < nh; y++){
                float y0 = y * sy, y1 = y0 + sy;
                for (int x = 0; x < nw; x++){
                    float x0 = x * sx, x1 = x0 + sx;
                    System.Array.Clear(sum, 0, channels);
                    float total = 0;
                    for (int ty = (int)y0; ty < Mathf.Min(Mathf.CeilToInt(y1), h); ty++){
                        float wy = Mathf.Min(y1, ty + 1) - Mathf.Max(y0, ty);
                        for (int tx = (int)x0; tx < Mathf.Min(Mathf.CeilToInt(x1), w); tx++){
                            float weight = (Mathf.Min(x1, tx + 1) - Mathf.Max(x0, tx)) * wy;
                            int i = (ty * w + tx) * channels;
                            for (int c = 0; c < channels; c++)
                                sum[c] += src[i + c] * weight;
                            total += weight;
                        }
                    }
                    int o = (y * nw + x) * channels;
                    for (int c = 0; c < channels; c++)
                        dst[o + c] = sum[c] / total;
                }
            }
            return dst;
        }

        static void DrawCasters(CommandBuffer cmd, List<(Renderer renderer, Material mat, int subMesh, int pass)> casters, RenderTexture target, Matrix4x4 grid, List<Bounds> boxes = null){
            cmd.SetRenderTarget(target);
            cmd.ClearRenderTarget(true, false, Color.clear, 1);
            cmd.SetViewProjectionMatrices(Matrix4x4.identity, grid);
            foreach (var caster in casters)
                cmd.DrawRenderer(caster.renderer, caster.mat, caster.subMesh, caster.pass);
            if (boxes != null)
                DrawBoxes(cmd, boxes);
        }

        static void DrawBoxes(CommandBuffer cmd, List<Bounds> boxes){
            // The first draw would skip them while their shader compiles
            ShaderUtil.SetAsyncCompilation(cmd, false);
            var cube = Resources.GetBuiltinResource<Mesh>("Cube.fbx");
            int pass = GetShadowCasterPass(boxMat);
            foreach (Bounds box in boxes)
                cmd.DrawMesh(cube, Matrix4x4.TRS(box.center, Quaternion.identity, box.size), boxMat, 0, pass);
            ShaderUtil.RestoreAsyncCompilation(cmd);
        }

        // The sky's directions spread evenly over the light they let through the surface: cosine weighted, then each weighted
        // by what the surface lets through and by how much the bending squeezes it, so they add up to the light just under the
        // surface from every side, which is what lights the water's fog
        static void GetSkyDirections(out Vector3[] dirs, out float[] weights){
            dirs = new Vector3[SkyDirections];
            weights = new float[SkyDirections];
            float total = 0;
            for (int d = 0; d < SkyDirections; d++){
                float u = (d + 0.5f) / SkyDirections;
                float sin = Mathf.Sqrt(u);
                float cos = Mathf.Sqrt(1 - u);
                float turn = d * 2.399963f;
                dirs[d] = new Vector3(sin * Mathf.Cos(turn), cos, sin * Mathf.Sin(turn));
                float sinWater = sin / IOR;
                weights[d] = GetTransmission(cos) / Mathf.Sqrt(1 - sinWater * sinWater);
                total += weights[d];
            }
            for (int d = 0; d < SkyDirections; d++)
                weights[d] /= total;
        }

        static float GetTransmission(float cos){
            float sin2 = Mathf.Max(1 - cos * cos, 0);
            float cosWater = Mathf.Sqrt(1 - sin2 / (IOR * IOR));
            float s = (cos - IOR * cosWater) / (cos + IOR * cosWater);
            float p = (IOR * cos - cosWater) / (IOR * cos + cosWater);
            return 1 - 0.5f * (s * s + p * p);
        }

        static int GetShadowCasterPass(Material mat){
            for (int p = 0; p < mat.passCount; p++){
                if (string.Equals(mat.shader.FindPassTagValue(p, lightMode).name, "ShadowCaster", System.StringComparison.OrdinalIgnoreCase))
                    return mat.GetShaderPassEnabled("ShadowCaster") ? p : -1;
            }
            return -1;
        }

        // Each point slides along the sun ray to where it meets the surface, and its depth counts down from start
        static Matrix4x4 GetGridMatrix(Rect area, float height, Vector3 dir, float start, float range){
            float kx = dir.x / dir.y;
            float kz = dir.z / dir.y;
            var m = Matrix4x4.zero;
            m.m00 = 2 / area.width;
            m.m01 = -2 * kx / area.width;
            m.m03 = 2 / area.width * (kx * height - area.x) - 1;
            m.m11 = -2 * kz / area.height;
            m.m12 = 2 / area.height;
            m.m13 = 2 / area.height * (kz * height - area.y) - 1;
            m.m21 = -2 / range;
            m.m23 = 2 * start / range - 1;
            m.m33 = 1;
            return m;
        }
    }
}
