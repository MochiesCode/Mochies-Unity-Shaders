using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

namespace Mochie {

    static class WaterLand {

        internal const string ShaderName = "Hidden/Mochie/WaterLand";
        const int MaxTile = 1024;

        internal static List<Renderer> GetLandRenderers(List<Scene> scenes, float level, Rect area, out float top, int ignoredLayers = 0){
            HashSet<Renderer> hidden = GetHiddenLODs(scenes);
            var drawn = new List<Renderer>();
            top = level + 1;
            foreach (Scene scene in scenes){
                foreach (GameObject root in scene.GetRootGameObjects()){
                    foreach (MeshRenderer renderer in root.GetComponentsInChildren<MeshRenderer>()){
                        if (!renderer.enabled || hidden.Contains(renderer) || GameObjectUtility.GetStaticEditorFlags(renderer.gameObject) == 0 || IsIgnored(renderer.gameObject, ignoredLayers))
                            continue;
                        Bounds b = renderer.bounds;
                        if (b.min.y > level + 0.05f || b.max.y <= level || b.max.x < area.xMin || b.min.x > area.xMax || b.max.z < area.yMin || b.min.z > area.yMax)
                            continue;
                        drawn.Add(renderer);
                        top = Mathf.Max(top, b.max.y + 1);
                    }
                }
            }
            return drawn;
        }

        internal static HashSet<Renderer> GetHiddenLODs(List<Scene> scenes){
            var hidden = new HashSet<Renderer>();
            foreach (Scene scene in scenes){
                foreach (GameObject root in scene.GetRootGameObjects()){
                    foreach (LODGroup group in root.GetComponentsInChildren<LODGroup>()){
                        LOD[] lods = group.GetLODs();
                        for (int l = 1; l < lods.Length; l++){
                            foreach (Renderer renderer in lods[l].renderers){
                                if (renderer != null)
                                    hidden.Add(renderer);
                            }
                        }
                        if (lods.Length > 0){
                            foreach (Renderer renderer in lods[0].renderers)
                                hidden.Remove(renderer);
                        }
                    }
                }
            }
            return hidden;
        }

        internal static List<Terrain> GetTerrains(List<Scene> scenes, int ignoredLayers = 0){
            var terrains = new List<Terrain>();
            foreach (Scene scene in scenes){
                foreach (GameObject root in scene.GetRootGameObjects()){
                    foreach (Terrain terrain in root.GetComponentsInChildren<Terrain>()){
                        if (terrain.enabled && terrain.drawHeightmap && terrain.terrainData != null && !IsIgnored(terrain.gameObject, ignoredLayers))
                            terrains.Add(terrain);
                    }
                }
            }
            return terrains;
        }

        internal static bool IsIgnored(GameObject go, int ignoredLayers) => (ignoredLayers & (1 << go.layer)) != 0;

        internal static bool FindLandArea(List<Renderer> drawn, List<Terrain> terrains, float level, float top, Rect area, int size, out Rect landArea){
            Vector2 lo = Vector2.positiveInfinity, hi = Vector2.negativeInfinity;
            float texel = Mathf.Max(area.width, area.height) / size;
            if (drawn.Count > 0){
                int w = Mathf.Clamp(Mathf.CeilToInt(area.width / texel), 2, size);
                int h = Mathf.Clamp(Mathf.CeilToInt(area.height / texel), 2, size);
                Vector2 min = area.center - new Vector2(w, h) * (texel * 0.5f);
                var land = new bool[w * h];
                RenderLand(drawn, land, 0.01f, level, top, min, min + new Vector2(w, h) * texel, w, h);
                for (int y = 0; y < h; y++){
                    for (int x = 0; x < w; x++){
                        if (!land[y * w + x])
                            continue;
                        lo = Vector2.Min(lo, min + new Vector2(x, y) * texel);
                        hi = Vector2.Max(hi, min + new Vector2(x + 1, y + 1) * texel);
                    }
                }
                foreach (Renderer renderer in drawn){
                    Bounds b = renderer.bounds;
                    if (Mathf.Max(b.size.x, b.size.z) < texel * 2){
                        lo = Vector2.Min(lo, new Vector2(b.min.x, b.min.z));
                        hi = Vector2.Max(hi, new Vector2(b.max.x, b.max.z));
                    }
                }
            }
            foreach (Terrain terrain in terrains){
                TerrainData data = terrain.terrainData;
                Vector3 position = terrain.GetPosition();
                Vector3 terrainSize = data.size;
                int resolution = data.heightmapResolution;
                var cell = new Vector2(terrainSize.x, terrainSize.z) / (resolution - 1);
                int x0 = Mathf.Max(Mathf.FloorToInt((area.xMin - position.x) / cell.x), 0), x1 = Mathf.Min(Mathf.CeilToInt((area.xMax - position.x) / cell.x), resolution - 1);
                int z0 = Mathf.Max(Mathf.FloorToInt((area.yMin - position.z) / cell.y), 0), z1 = Mathf.Min(Mathf.CeilToInt((area.yMax - position.z) / cell.y), resolution - 1);
                if (x1 < x0 || z1 < z0)
                    continue;
                float[,] heights = data.GetHeights(x0, z0, x1 - x0 + 1, z1 - z0 + 1);
                for (int z = 0; z <= z1 - z0; z++){
                    for (int x = 0; x <= x1 - x0; x++){
                        if (heights[z, x] * terrainSize.y + position.y <= level)
                            continue;
                        var p = new Vector2(position.x + (x0 + x) * cell.x, position.z + (z0 + z) * cell.y);
                        lo = Vector2.Min(lo, p - cell);
                        hi = Vector2.Max(hi, p + cell);
                    }
                }
            }
            landArea = Rect.MinMaxRect(lo.x, lo.y, hi.x, hi.y);
            return lo.x <= hi.x && lo.y <= hi.y;
        }

        internal static bool[] FindLand(List<Renderer> drawn, List<Terrain> terrains, float level, float top, Vector2 min, float texel, int w, int h, float coverage = 0.5f){
            var land = new bool[w * h];
            for (int ty = 0; ty < h && drawn.Count > 0; ty += MaxTile){
                for (int tx = 0; tx < w; tx += MaxTile){
                    int tw = Math.Min(MaxTile, w - tx), th = Math.Min(MaxTile, h - ty);
                    bool[] tile = tw == w && th == h ? land : new bool[tw * th];
                    Vector2 tileMin = min + new Vector2(tx, ty) * texel;
                    RenderLand(drawn, tile, coverage, level, top, tileMin, tileMin + new Vector2(tw, th) * texel, tw, th);
                    if (tile == land)
                        continue;
                    for (int y = 0; y < th; y++)
                        Array.Copy(tile, y * tw, land, (ty + y) * w + tx, tw);
                }
            }
            foreach (Terrain terrain in terrains){
                Vector3 position = terrain.GetPosition();
                Vector3 size = terrain.terrainData.size;
                for (int y = 0; y < h; y++){
                    float z = min.y + (y + 0.5f) * texel;
                    if (z < position.z || z > position.z + size.z)
                        continue;
                    for (int x = 0; x < w; x++){
                        float wx = min.x + (x + 0.5f) * texel;
                        if (wx >= position.x && wx <= position.x + size.x && terrain.SampleHeight(new Vector3(wx, 0, z)) + position.y > level)
                            land[y * w + x] = true;
                    }
                }
            }
            return land;
        }

        static void RenderLand(List<Renderer> renderers, bool[] land, float coverage, float level, float top, Vector2 min, Vector2 max, int w, int h){
            var desc = new RenderTextureDescriptor(w, h, RenderTextureFormat.ARGBHalf, 0) { sRGB = false, msaaSamples = 8 };
            desc.msaaSamples = SystemInfo.GetRenderTextureSupportedMSAASampleCount(desc);
            RenderTexture target = RenderTexture.GetTemporary(desc);
            RenderTexture resolved = RenderTexture.GetTemporary(w, h, 0, RenderTextureFormat.ARGBHalf, RenderTextureReadWrite.Linear);
            var mat = new Material(Shader.Find(ShaderName)) { hideFlags = HideFlags.HideAndDontSave };
            var read = new Texture2D(w, h, TextureFormat.RGBAHalf, false, true);
            var cmd = new CommandBuffer { name = "Mochie Water Land" };
            var partMeshes = new List<Mesh>();
            RenderTexture previous = RenderTexture.active;
            try {
                ShaderUtil.SetAsyncCompilation(cmd, false);
                cmd.SetRenderTarget(target);
                cmd.ClearRenderTarget(false, true, Color.clear);
                Matrix4x4 view = Matrix4x4.identity;
                view.SetRow(1, new Vector4(0, 0, 1, 0));
                view.SetRow(2, new Vector4(0, -1, 0, level));
                cmd.SetViewProjectionMatrices(view, Matrix4x4.Ortho(min.x, max.x, min.y, max.y, 0.001f, top - level));
                foreach (Renderer renderer in renderers){
                    if (!renderer.TryGetComponent(out MeshFilter filter) || filter.sharedMesh == null)
                        continue;
                    Mesh parts = GetPartsAtWater(renderer, filter.sharedMesh, level);
                    if (parts != null)
                        partMeshes.Add(parts);
                    Material[] materials = renderer.sharedMaterials;
                    for (int sub = 0; sub < filter.sharedMesh.subMeshCount && materials.Length > 0; sub++){
                        Material m = materials[Mathf.Min(sub, materials.Length - 1)];
                        if (m == null || m.renderQueue > 2449 || UnderwaterWaterLink.IsWater(m) || UnderwaterWaterLink.IsUnderwater(m))
                            continue;
                        if (parts != null)
                            cmd.DrawMesh(parts, renderer.localToWorldMatrix, mat, sub, 0);
                        else
                            cmd.DrawRenderer(renderer, mat, sub, 0);
                    }
                }
                ShaderUtil.RestoreAsyncCompilation(cmd);
                cmd.Blit(target, resolved);
                Graphics.ExecuteCommandBuffer(cmd);

                RenderTexture.active = resolved;
                read.ReadPixels(new Rect(0, 0, w, h), 0, 0, false);
                read.Apply(false, false);
                Color[] pixels = read.GetPixels();
                for (int i = 0; i < pixels.Length; i++)
                    land[i] = pixels[i].r >= coverage;
            }
            finally {
                RenderTexture.active = previous;
                cmd.Release();
                RenderTexture.ReleaseTemporary(target);
                RenderTexture.ReleaseTemporary(resolved);
                UnityEngine.Object.DestroyImmediate(mat);
                UnityEngine.Object.DestroyImmediate(read);
                foreach (Mesh parts in partMeshes)
                    UnityEngine.Object.DestroyImmediate(parts);
            }
        }

        // Land is counted by up minus down facing surfaces above the water, so a one-sided piece that's all above it, like a roof
        // on posts, would count. Returns the mesh without those pieces, or null when every piece reaches down to the water.
        static Mesh GetPartsAtWater(Renderer renderer, Mesh mesh, float level){
            for (int sub = 0; sub < mesh.subMeshCount; sub++){
                if (mesh.GetTopology(sub) != MeshTopology.Triangles)
                    return null;
            }
            Vector3[] vertices = mesh.vertices;
            var parent = new int[vertices.Length];
            var welded = new Dictionary<Vector3Int, int>(vertices.Length);
            for (int i = 0; i < vertices.Length; i++){
                Vector3Int key = Vector3Int.RoundToInt(vertices[i] * 1000);
                if (welded.TryGetValue(key, out int first))
                    parent[i] = first;
                else {
                    welded[key] = i;
                    parent[i] = i;
                }
            }
            var triangles = new int[mesh.subMeshCount][];
            for (int sub = 0; sub < mesh.subMeshCount; sub++){
                int[] tris = triangles[sub] = mesh.GetTriangles(sub);
                for (int i = 0; i < tris.Length; i += 3){
                    int root = FindRoot(parent, tris[i]);
                    parent[FindRoot(parent, tris[i + 1])] = root;
                    parent[FindRoot(parent, tris[i + 2])] = root;
                }
            }
            var lowest = new float[vertices.Length];
            for (int i = 0; i < lowest.Length; i++)
                lowest[i] = float.MaxValue;
            Matrix4x4 toWorld = renderer.localToWorldMatrix;
            for (int i = 0; i < vertices.Length; i++){
                int root = FindRoot(parent, i);
                lowest[root] = Mathf.Min(lowest[root], toWorld.MultiplyPoint3x4(vertices[i]).y);
            }
            bool removed = false;
            var kept = new List<int>[triangles.Length];
            for (int sub = 0; sub < triangles.Length; sub++){
                int[] tris = triangles[sub];
                kept[sub] = new List<int>(tris.Length);
                for (int i = 0; i < tris.Length; i += 3){
                    if (lowest[FindRoot(parent, tris[i])] > level + 0.05f){
                        removed = true;
                        continue;
                    }
                    kept[sub].Add(tris[i]);
                    kept[sub].Add(tris[i + 1]);
                    kept[sub].Add(tris[i + 2]);
                }
            }
            if (!removed)
                return null;
            var parts = new Mesh { hideFlags = HideFlags.HideAndDontSave, indexFormat = mesh.indexFormat, subMeshCount = triangles.Length };
            parts.vertices = vertices;
            Vector3[] normals = mesh.normals;
            if (normals.Length == vertices.Length)
                parts.normals = normals;
            for (int sub = 0; sub < triangles.Length; sub++)
                parts.SetTriangles(kept[sub], sub, false);
            return parts;
        }

        static int FindRoot(int[] parent, int i){
            while (parent[i] != i){
                parent[i] = parent[parent[i]];
                i = parent[i];
            }
            return i;
        }

        // Distance transform by Felzenszwalb and Huttenlocher - https://cs.brown.edu/people/pfelzens/papers/dt-final.pdf
        internal static double[] DistanceTransform(bool[] land, bool kind, int w, int h, int[] nearest = null){
            int n = Math.Max(w, h);
            var f = new double[n];
            var d = new double[n];
            var v = new int[n];
            var z = new double[n + 1];
            var result = new double[w * h];
            int[] along = nearest != null ? new int[n] : null;
            int[] nearestY = nearest != null ? new int[w * h] : null;
            for (int x = 0; x < w; x++){
                for (int y = 0; y < h; y++)
                    f[y] = land[y * w + x] == kind ? 0 : double.PositiveInfinity;
                DistanceTransform1D(f, d, v, z, h, along);
                for (int y = 0; y < h; y++){
                    result[y * w + x] = d[y];
                    if (nearestY != null)
                        nearestY[y * w + x] = along[y];
                }
            }
            for (int y = 0; y < h; y++){
                for (int x = 0; x < w; x++)
                    f[x] = result[y * w + x];
                DistanceTransform1D(f, d, v, z, w, along);
                for (int x = 0; x < w; x++){
                    result[y * w + x] = d[x];
                    if (nearest != null)
                        nearest[y * w + x] = along[x] < 0 ? -1 : nearestY[y * w + along[x]] * w + along[x];
                }
            }
            return result;
        }

        static void DistanceTransform1D(double[] f, double[] d, int[] v, double[] z, int n, int[] nearest){
            int k = -1;
            for (int q = 0; q < n; q++){
                if (double.IsPositiveInfinity(f[q]))
                    continue;
                double s = double.NegativeInfinity;
                while (k >= 0){
                    s = (f[q] + (double)q * q - f[v[k]] - (double)v[k] * v[k]) / (2.0 * (q - v[k]));
                    if (s > z[k])
                        break;
                    k--;
                }
                k++;
                v[k] = q;
                z[k] = k == 0 ? double.NegativeInfinity : s;
                z[k + 1] = double.PositiveInfinity;
            }
            if (k < 0){
                for (int q = 0; q < n; q++){
                    d[q] = double.PositiveInfinity;
                    if (nearest != null)
                        nearest[q] = -1;
                }
                return;
            }
            k = 0;
            for (int q = 0; q < n; q++){
                while (z[k + 1] < q)
                    k++;
                double dq = q - v[k];
                d[q] = dq * dq + f[v[k]];
                if (nearest != null)
                    nearest[q] = v[k];
            }
        }
    }
}
