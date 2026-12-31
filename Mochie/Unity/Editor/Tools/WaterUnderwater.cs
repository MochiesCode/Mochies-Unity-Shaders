using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace Mochie {

    // The underwater mesh: the water's mesh plus a marker cube that only the underwater and waterline passes draw, put around the
    // camera. Each marker vertex holds its corner of a unit cube (uv7.xyz) and the surface's center in object
    // space (uv6.yzw, with the cube's first triangle in x), so every water object knows its own surface. The markers sit on a line up and down through the first vertex, as deep as the water, so the bounds
    // and occlusion bakes reach the volume. Without the Waterline Volume, the material's Water Area limits where the camera is
    // in the water
    public static class WaterUnderwater {

        public const float MarkerFlag = 2;
        const float BoundsMargin = 2;
        const string MadeTag = "MochieWaterMesh";

        // Pro's tessellation splits the triangles first where its factors can't reach Max Factor: how many pieces, and the split
        internal delegate List<int> SplitTriangles(List<int> triangles, int pieces, List<Vector3> vertices, List<Vector3> normals, List<Vector4> tangents, List<Color> colors, List<Vector4>[] uvs);
        internal static System.Func<Mesh, int, Matrix4x4, Material, int> getSubdivision;
        internal static SplitTriangles splitTriangles;
        internal static System.Action finishSync;
        static readonly int[] cubeTriangles = {
            0, 2, 1, 1, 2, 3,
            4, 5, 6, 5, 7, 6,
            0, 4, 2, 2, 4, 6,
            1, 3, 5, 3, 7, 5,
            0, 1, 4, 1, 5, 4,
            2, 6, 3, 3, 6, 7
        };

        [MenuItem("CONTEXT/MeshRenderer/Make Underwater Mesh")]
        static void MakeFromMenu(MenuCommand command){
            var water = (MeshRenderer)command.context;
            Material mat = water.sharedMaterials[GetWaterPart(water)];
            string path = GetDefaultPath(water, mat.HasProperty("_OceanToggle") && mat.GetInt("_OceanToggle") == 1);
            if (path == null){
                Debug.LogWarning("Save the scene before making the water's underwater mesh.");
                return;
            }
            Make(water, path);
        }

        [MenuItem("CONTEXT/MeshRenderer/Make Underwater Mesh", true)]
        static bool CanMake(MenuCommand command){
            var water = command.context as MeshRenderer;
            var filter = water != null ? water.GetComponent<MeshFilter>() : null;
            return filter != null && filter.sharedMesh != null && GetWaterPart(water) >= 0;
        }

        static int GetWaterPart(Renderer water){
            Material[] mats = water.sharedMaterials;
            for (int m = 0; m < mats.Length; m++){
                if (mats[m] != null && mats[m].HasProperty("_StencilWaterRef") && mats[m].HasProperty("_WaterMap"))
                    return m;
            }
            return -1;
        }

        // Beside the scene, where the water's made mesh already is so a remake keeps the asset. Waters with the same name would
        // share a file there, so a mesh another water has goes under a new name
        static string GetDefaultPath(MeshRenderer water, bool ocean){
            string scenePath = water.gameObject.scene.path;
            if (string.IsNullOrEmpty(scenePath))
                return null;
            string folder = Path.Combine(Path.GetDirectoryName(scenePath), Path.GetFileNameWithoutExtension(scenePath)).Replace('\\', '/');
            if (!AssetDatabase.IsValidFolder(folder))
                AssetDatabase.CreateFolder(Path.GetDirectoryName(folder).Replace('\\', '/'), Path.GetFileName(folder));
            var filter = water.GetComponent<MeshFilter>();
            Mesh mesh = filter != null ? filter.sharedMesh : null;
            if (mesh != null && GetMadeFrom(mesh).source != mesh){
                string existing = AssetDatabase.GetAssetPath(mesh);
                if (existing.StartsWith(folder + "/", System.StringComparison.Ordinal) && !WaterMapBaker.IsOtherWaters(water, existing))
                    return existing;
            }
            return WaterMapBaker.GetFreePath(water, folder + "/" + water.name + (ocean ? " Ocean Underwater Mesh.asset" : " Underwater Mesh.asset"));
        }

        public static bool HasMarkers(Mesh mesh){
            var marker = new List<Vector4>();
            mesh.GetUVs(7, marker);
            return marker.Count > 0 && marker[marker.Count - 1].w > MarkerFlag - 0.5f;
        }

        static readonly Dictionary<Mesh, bool> markedMeshes = new Dictionary<Mesh, bool>();
        static readonly Dictionary<Mesh, (Mesh, int)> madeFrom = new Dictionary<Mesh, (Mesh, int)>();
        static readonly HashSet<MeshRenderer> unsaved = new HashSet<MeshRenderer>();

        // The mesh a made mesh came from and how many pieces its triangles were split into. Any other mesh is its own source
        internal static (Mesh source, int subdivision) GetMadeFrom(Mesh mesh){
            if (madeFrom.TryGetValue(mesh, out var known) && known.Item1 != null)
                return known;
            (Mesh, int) made = (mesh, 1);
            var importer = AssetImporter.GetAtPath(AssetDatabase.GetAssetPath(mesh));
            string[] data = importer != null ? importer.userData.Split('|') : new string[0];
            if (data.Length == 3 && data[0] == MadeTag && GlobalObjectId.TryParse(data[1], out GlobalObjectId id) && int.TryParse(data[2], out int pieces)
                && GlobalObjectId.GlobalObjectIdentifierToObjectSlow(id) is Mesh source)
                made = (source, pieces);
            madeFrom[mesh] = made;
            return made;
        }

        static int GetSubdivision(MeshRenderer water, Mesh source, int part){
            return getSubdivision != null ? getSubdivision(source, Mathf.Min(part, source.subMeshCount - 1), water.localToWorldMatrix, water.sharedMaterials[part]) : 1;
        }

        // The 2.0-beta.38 upgrade step's call, from when the waterline and Depth of Field passes followed keywords. The water's own
        // setup after an upgrade takes care of its passes now
        internal static void UpdateKeywords(Material mat){ }

        public static void FinishSync(){
            finishSync?.Invoke();
        }

        // With Underwater on, a water whose mesh has no marker cube gets its underwater mesh made from that mesh, so a mesh
        // swapped in keeps the underwater effects. The ocean mesh gets its own copy, so the water's own underwater mesh stays.
        // Water whose triangles need splitting gets the split mesh, and takes its own back once it doesn't
        public static void SyncMesh(MeshRenderer water){
            int part = water != null ? GetWaterPart(water) : -1;
            var filter = part >= 0 ? water.GetComponent<MeshFilter>() : null;
            if (filter == null || filter.sharedMesh == null)
                return;
            Material mat = water.sharedMaterials[part];
            bool underwater = mat.GetInt("_UnderwaterToggle") == 1 && (!mat.HasProperty("_DepthEffectsToggle") || mat.GetInt("_DepthEffectsToggle") == 1);
            Mesh mesh = filter.sharedMesh;
            // The Ocean toggle swaps the meshes a moment later, so nothing's made while the toggle and the mesh disagree
            bool ocean = mat.HasProperty("_OceanToggle") && mat.GetInt("_OceanToggle") == 1;
            bool oceanMesh = mesh.HasVertexAttribute(VertexAttribute.TexCoord3) && mesh.bounds.size.x > 1000;
            if (ocean != oceanMesh)
                return;
            var (source, current) = GetMadeFrom(mesh);
            int subdivision = ocean ? current : GetSubdivision(water, source, part);
            bool marked = markedMeshes.TryGetValue(mesh, out bool known) ? known : (markedMeshes[mesh] = HasMarkers(mesh));
            if (subdivision == current && (marked || !underwater))
                return;
            if (!underwater && subdivision == 1){
                Undo.RecordObject(filter, "Water Mesh");
                filter.sharedMesh = source;
                return;
            }
            string path = GetDefaultPath(water, ocean);
            if (path == null){
                if (unsaved.Add(water))
                    Debug.LogWarning($"[Mochie Water] Save the scene so '{water.name}' can get its underwater mesh.", water);
                return;
            }
            Mesh made = Make(water, path, source, subdivision);
            if (made != null)
                markedMeshes[made] = true;
        }

        public static Mesh Make(MeshRenderer water, string path){
            var filter = water.GetComponent<MeshFilter>();
            int part = GetWaterPart(water);
            if (filter == null || filter.sharedMesh == null || part < 0)
                return null;
            Mesh source = GetMadeFrom(filter.sharedMesh).source;
            return Make(water, path, source, GetSubdivision(water, source, part));
        }

        static Mesh Make(MeshRenderer water, string path, Mesh source, int subdivision){
            var filter = water.GetComponent<MeshFilter>();
            int part = GetWaterPart(water);
            Material mat = water.sharedMaterials[part];
            // A split mesh made from itself would lose its own triangles, so they're kept next to it first
            if (subdivision > 1 && AssetDatabase.GetAssetPath(source) == path){
                Mesh copy = Object.Instantiate(source);
                string sourcePath = path.Replace(".asset", " Source.asset");
                AssetDatabase.CreateAsset(copy, sourcePath);
                source = copy;
            }
            float depth = mat.HasProperty("_FalloffDepth") ? Mathf.Max(mat.GetFloat("_FalloffDepth"), 0) : 10;
            var mesh = AssetDatabase.LoadAssetAtPath<Mesh>(path);
            bool exists = mesh != null;
            if (!exists)
                mesh = new Mesh();
            Bounds surface = Fill(mesh, source, Mathf.Min(part, source.subMeshCount - 1), water.transform, depth, subdivision);
            surfaceBounds.Remove(mesh);
            mesh.name = Path.GetFileNameWithoutExtension(path);
            if (exists){
                EditorUtility.SetDirty(mesh);
                AssetDatabase.SaveAssetIfDirty(mesh);
            }
            else AssetDatabase.CreateAsset(mesh, path);
            var importer = AssetImporter.GetAtPath(path);
            string record = MadeTag + "|" + GlobalObjectId.GetGlobalObjectIdSlow(source) + "|" + subdivision;
            if (importer != null && importer.userData != record){
                importer.userData = record;
                importer.SaveAndReimport();
                mesh = AssetDatabase.LoadAssetAtPath<Mesh>(path);
            }
            madeFrom[mesh] = (source, subdivision);
            if (filter.sharedMesh != mesh){
                Undo.RecordObject(filter, "Make Underwater Mesh");
                filter.sharedMesh = mesh;
            }
            Vector4 area = GetWorldArea(surface, water.transform);
            if (mat.HasProperty("_WaterArea") && mat.GetVector("_WaterArea") != area){
                Undo.RecordObject(mat, "Make Underwater Mesh");
                mat.SetVector("_WaterArea", area);
                EditorUtility.SetDirty(mat);
                AssetDatabase.SaveAssetIfDirty(mat);
            }
            return mesh;
        }

        // Reads everything first, so the mesh can be made again from itself: its old markers are left out
        static Bounds Fill(Mesh mesh, Mesh source, int part, Transform transform, float depth, int subdivision){
            var vertices = new List<Vector3>();
            var normals = new List<Vector3>();
            var tangents = new List<Vector4>();
            var colors = new List<Color>();
            var marker = new List<Vector4>();
            source.GetVertices(vertices);
            source.GetNormals(normals);
            source.GetTangents(tangents);
            source.GetColors(colors);
            source.GetUVs(7, marker);
            var uvs = new List<Vector4>[4];
            for (int c = 0; c < 4; c++){
                uvs[c] = new List<Vector4>();
                source.GetUVs(c, uvs[c]);
            }
            int count = vertices.Count;
            if (marker.Count == count){
                while (count > 0 && marker[count - 1].w > MarkerFlag - 0.5f)
                    count--;
            }
            var parts = new List<int>[source.subMeshCount];
            for (int s = 0; s < source.subMeshCount; s++){
                int[] triangles = source.GetTriangles(s);
                parts[s] = new List<int>(triangles.Length);
                for (int t = 0; t < triangles.Length; t += 3){
                    if (triangles[t] >= count || triangles[t + 1] >= count || triangles[t + 2] >= count)
                        continue;
                    parts[s].Add(triangles[t]);
                    parts[s].Add(triangles[t + 1]);
                    parts[s].Add(triangles[t + 2]);
                }
            }
            Trim(vertices, count);
            Trim(normals, count);
            Trim(tangents, count);
            Trim(colors, count);
            for (int c = 0; c < 4; c++)
                Trim(uvs[c], count);
            if (subdivision > 1 && splitTriangles != null){
                parts[part] = splitTriangles(parts[part], subdivision, vertices, normals, tangents, colors, uvs);
                count = vertices.Count;
            }

            Bounds surface = GetBounds(vertices, parts[part]);
            Vector3 reach = transform.InverseTransformVector(Vector3.up) * (depth + BoundsMargin);
            if (reach.sqrMagnitude > 1e12f)
                reach = Vector3.zero;
            // x is the marker cube's first triangle in its part, which Water Pro's particles count theirs from
            var center = new Vector4(parts[part].Count / 3, surface.center.x, surface.center.y, surface.center.z);
            marker = new List<Vector4>(new Vector4[count]);
            var markerData = new List<Vector4>(new Vector4[count]);
            for (int corner = 0; corner < 8; corner++){
                vertices.Add(vertices[0] + ((corner & 2) == 0 ? -reach : reach));
                if (normals.Count > 0)
                    normals.Add(normals[0]);
                if (tangents.Count > 0)
                    tangents.Add(tangents[0]);
                if (colors.Count > 0)
                    colors.Add(colors[0]);
                for (int c = 0; c < 4; c++){
                    if (uvs[c].Count > 0)
                        uvs[c].Add(uvs[c][0]);
                }
                marker.Add(new Vector4((corner & 1) - 0.5f, ((corner >> 1) & 1) - 0.5f, ((corner >> 2) & 1) - 0.5f, MarkerFlag));
                markerData.Add(center);
            }
            foreach (int index in cubeTriangles)
                parts[part].Add(count + index);

            mesh.Clear();
            mesh.indexFormat = vertices.Count > 65535 ? IndexFormat.UInt32 : IndexFormat.UInt16;
            mesh.SetVertices(vertices);
            if (normals.Count > 0)
                mesh.SetNormals(normals);
            if (tangents.Count > 0)
                mesh.SetTangents(tangents);
            if (colors.Count > 0)
                mesh.SetColors(colors);
            for (int c = 0; c < 4; c++){
                if (uvs[c].Count > 0)
                    mesh.SetUVs(c, uvs[c]);
            }
            mesh.SetUVs(6, markerData);
            mesh.SetUVs(7, marker);
            mesh.subMeshCount = parts.Length;
            for (int s = 0; s < parts.Length; s++)
                mesh.SetTriangles(parts[s], s, false);

            // As deep as the water and as far above, so the center doesn't move
            Bounds bounds = GetBounds(vertices, null);
            bounds.Encapsulate(surface.center - reach);
            bounds.Encapsulate(surface.center + reach);
            mesh.bounds = bounds;
            return surface;
        }

        static readonly Dictionary<Mesh, Bounds> surfaceBounds = new Dictionary<Mesh, Bounds>();

        // The water's surface in world space, for the tools that need it, since the underwater mesh's bounds reach down to its depth
        public static Bounds GetWaterBounds(Renderer renderer){
            Mesh mesh = renderer.TryGetComponent(out MeshFilter filter) ? filter.sharedMesh : null;
            if (mesh == null || !HasMarkers(mesh))
                return renderer.bounds;
            if (!surfaceBounds.TryGetValue(mesh, out Bounds local)){
                var vertices = new List<Vector3>();
                var marker = new List<Vector4>();
                mesh.GetVertices(vertices);
                mesh.GetUVs(7, marker);
                int count = vertices.Count;
                while (count > 1 && marker[count - 1].w > MarkerFlag - 0.5f)
                    count--;
                local = new Bounds(vertices[0], Vector3.zero);
                for (int v = 1; v < count; v++)
                    local.Encapsulate(vertices[v]);
                surfaceBounds[mesh] = local;
            }
            Matrix4x4 toWorld = renderer.localToWorldMatrix;
            var bounds = new Bounds(toWorld.MultiplyPoint3x4(local.center), Vector3.zero);
            for (int c = 0; c < 8; c++)
                bounds.Encapsulate(toWorld.MultiplyPoint3x4(local.center + Vector3.Scale(local.extents, new Vector3((c & 1) * 2 - 1, (c & 2) - 1, (c & 4) / 2 - 1))));
            return bounds;
        }

        // The water's area from its mesh as it is, for when another tool puts an underwater mesh back without making it again
        public static void SyncWaterArea(MeshRenderer water){
            var filter = water.GetComponent<MeshFilter>();
            int part = GetWaterPart(water);
            if (filter == null || filter.sharedMesh == null || part < 0)
                return;
            Mesh mesh = filter.sharedMesh;
            Material mat = water.sharedMaterials[part];
            if (!mat.HasProperty("_WaterArea"))
                return;
            var vertices = new List<Vector3>();
            var marker = new List<Vector4>();
            mesh.GetVertices(vertices);
            mesh.GetUVs(7, marker);
            int count = vertices.Count;
            if (marker.Count == count){
                while (count > 0 && marker[count - 1].w > MarkerFlag - 0.5f)
                    count--;
            }
            var surface = new List<int>();
            foreach (int index in mesh.GetTriangles(Mathf.Min(part, mesh.subMeshCount - 1))){
                if (index < count)
                    surface.Add(index);
            }
            if (surface.Count == 0)
                return;
            Vector4 area = GetWorldArea(GetBounds(vertices, surface), water.transform);
            if (mat.GetVector("_WaterArea") != area){
                Undo.RecordObject(mat, "Water Area");
                mat.SetVector("_WaterArea", area);
                EditorUtility.SetDirty(mat);
                AssetDatabase.SaveAssetIfDirty(mat);
            }
        }

        // The surface's xz extent in world space
        static Vector4 GetWorldArea(Bounds surface, Transform transform){
            Vector2 min = new Vector2(float.MaxValue, float.MaxValue), max = new Vector2(float.MinValue, float.MinValue);
            for (int c = 0; c < 8; c++){
                Vector3 corner = new Vector3((c & 1) == 0 ? surface.min.x : surface.max.x, (c & 2) == 0 ? surface.min.y : surface.max.y, (c & 4) == 0 ? surface.min.z : surface.max.z);
                Vector3 world = transform.TransformPoint(corner);
                min = Vector2.Min(min, new Vector2(world.x, world.z));
                max = Vector2.Max(max, new Vector2(world.x, world.z));
            }
            return new Vector4(min.x, min.y, max.x, max.y);
        }

        static void Trim<T>(List<T> list, int count){
            if (list.Count > count)
                list.RemoveRange(count, list.Count - count);
        }

        static Bounds GetBounds(List<Vector3> vertices, List<int> triangles){
            var bounds = new Bounds(vertices[triangles != null && triangles.Count > 0 ? triangles[0] : 0], Vector3.zero);
            if (triangles != null && triangles.Count > 0){
                foreach (int index in triangles)
                    bounds.Encapsulate(vertices[index]);
            }
            else foreach (Vector3 vertex in vertices)
                bounds.Encapsulate(vertex);
            return bounds;
        }
    }
}
