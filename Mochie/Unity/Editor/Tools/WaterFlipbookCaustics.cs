using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Threading.Tasks;
using UnityEditor;
using UnityEngine;

namespace Mochie {

    // The normal map flipbook's caustics: the light under each frame after SlicesPerFrame travels, like a normal map's light bake.
    // Every frame shares the deepest travel, so the water can blend the slices of two frames
    public static class WaterFlipbookCaustics {

        const string Tag = "MochieWaterFlipbookCaustics";
        const int SlicesPerFrame = 8;
        const int MaxSize = 256;
        const float LightScale = 8f;

        // Bakes that ship with the shader, by the flipbook they're made from
        static readonly Dictionary<string, string> builtIn = new Dictionary<string, string> {
            { "a8c438561072d124da8228cedc01ac9d", "3b71de4ec301bc742816378fcc4f0846" }, // Normal Array
        };

        static readonly HashSet<string> pending = new HashSet<string>();
        static readonly HashSet<string> failed = new HashSet<string>();

        public static bool TryGet(Texture2DArray flipbook, bool bakeNow, out Texture2DArray caustics, out Vector4 data){
            if (TryFind(flipbook, out caustics, out data))
                return true;
            string path = AssetDatabase.GetAssetPath(flipbook);
            if (string.IsNullOrEmpty(path) || failed.Contains(path + GetContentsHash(path)))
                return false;
            if (!bakeNow){
                Queue(path);
                return false;
            }
            TryMake(path);
            return TryFind(flipbook, out caustics, out data);
        }

        public static bool TryFind(Texture2DArray flipbook, out Texture2DArray caustics, out Vector4 data){
            caustics = null;
            data = Vector4.zero;
            string flipbookPath = AssetDatabase.GetAssetPath(flipbook);
            string flipbookGuid = AssetDatabase.AssetPathToGUID(flipbookPath);
            if (string.IsNullOrEmpty(flipbookGuid))
                return false;
            bool isBuiltIn = builtIn.TryGetValue(flipbookGuid, out string causticsGuid);
            string path = isBuiltIn ? AssetDatabase.GUIDToAssetPath(causticsGuid) : GetSavePath(flipbookPath, flipbookGuid);
            AssetImporter importer = string.IsNullOrEmpty(path) ? null : AssetImporter.GetAtPath(path);
            if (importer == null || !TryParse(importer.userData, out string source, out string hash, out data))
                return false;
            if (!isBuiltIn && (source != flipbookGuid || hash != GetContentsHash(flipbookPath)))
                return false;
            caustics = AssetDatabase.LoadAssetAtPath<Texture2DArray>(path);
            return caustics != null;
        }

        // Next to the flipbook, or in Assets for a package's flipbook
        static string GetSavePath(string flipbookPath, string flipbookGuid){
            string name = Path.GetFileNameWithoutExtension(flipbookPath);
            if (flipbookPath.StartsWith("Assets/", StringComparison.Ordinal))
                return $"{Path.GetDirectoryName(flipbookPath).Replace('\\', '/')}/{name} Flipbook Caustics.asset";
            return $"Assets/{name} Flipbook Caustics {flipbookGuid.Substring(0, 8)}.asset";
        }

        static string GetContentsHash(string path) => AssetDatabase.GetAssetDependencyHash(path).ToString();

        static void Queue(string path){
            if (pending.Count == 0)
                EditorApplication.delayCall += MakePending;
            pending.Add(path);
        }

        static void MakePending(){
            List<string> paths = new List<string>(pending);
            pending.Clear();
            for (int i = 0; i < paths.Count; i++)
                TryMake(paths[i]);
            UnityEditorInternal.InternalEditorUtility.RepaintAllViews();
        }

        static void TryMake(string path){
            var flipbook = AssetDatabase.LoadAssetAtPath<Texture2DArray>(path);
            if (flipbook == null)
                return;
            try {
                EditorUtility.DisplayProgressBar("Mochie Water", $"Baking the caustics of {Path.GetFileName(path)}", 0.5f);
                Make(flipbook, null);
            }
            catch (Exception e){
                failed.Add(path + GetContentsHash(path));
                Debug.LogError($"[Mochie Water] Couldn't bake the caustics of {path}: {e.Message}", flipbook);
            }
            finally {
                EditorUtility.ClearProgressBar();
            }
        }

        // savePath picks where a bake that ships goes. Without it, the bake goes to the flipbook's own save path
        public static string Make(Texture2DArray flipbook, string savePath){
            string flipbookPath = AssetDatabase.GetAssetPath(flipbook);
            string flipbookGuid = AssetDatabase.AssetPathToGUID(flipbookPath);
            string path = savePath ?? GetSavePath(flipbookPath, flipbookGuid);
            Texture2DArray caustics = Bake(flipbook, out Vector4 data);
            caustics.name = Path.GetFileNameWithoutExtension(path);

            var existing = AssetDatabase.LoadAssetAtPath<Texture2DArray>(path);
            if (existing != null){
                EditorUtility.CopySerialized(caustics, existing);
                UnityEngine.Object.DestroyImmediate(caustics);
                caustics = existing;
            }
            else {
                if (AssetDatabase.LoadMainAssetAtPath(path) != null)
                    AssetDatabase.DeleteAsset(path);
                AssetDatabase.CreateAsset(caustics, path);
            }
            SerializedObject so = new SerializedObject(caustics);
            so.FindProperty("m_IsReadable").boolValue = false;
            so.ApplyModifiedPropertiesWithoutUndo();
            AssetDatabase.SaveAssetIfDirty(caustics);

            AssetImporter importer = AssetImporter.GetAtPath(path);
            importer.userData = Format(flipbookGuid, GetContentsHash(flipbookPath), data);
            importer.SaveAndReimport();
            return path;
        }

        // data: the deepest travel in UV (x), the light's scale (y), the slices per frame (z) and the frames (w)
        static Texture2DArray Bake(Texture2DArray flipbook, out Vector4 data){
            int frames = flipbook.depth, w = 0, h = 0;
            var slopeX = new float[frames][];
            var slopeY = new float[frames][];
            double curvatureSum = 0;
            long curvatureCount = 0;
            for (int f = 0; f < frames; f++){
                ReadNormals(flipbook, f, out float[] x, out float[] y, out w, out h);
                while (w > MaxSize || h > MaxSize){
                    x = Downsample(x, w, h, out int nw, out int nh);
                    y = Downsample(y, w, h, out _, out _);
                    w = nw;
                    h = nh;
                }
                float[] curvature = GetCurvature(x, y, w, h);
                for (int i = 0; i < curvature.Length; i++)
                    curvatureSum += curvature[i] * curvature[i];
                curvatureCount += curvature.Length;
                slopeX[f] = new float[x.Length];
                slopeY[f] = new float[y.Length];
                for (int i = 0; i < x.Length; i++){
                    slopeX[f][i] = -x[i];
                    slopeY[f][i] = -y[i];
                }
            }
            float curvatureRms = (float)Math.Sqrt(curvatureSum / Math.Max(curvatureCount, 1));
            float dMax = 16f / Math.Max(curvatureRms, 1e-3f);
            data = new Vector4(dMax, LightScale, SlicesPerFrame, frames);

            byte[][] slices = new byte[frames * SlicesPerFrame][];
            int width = w, height = h;
            Parallel.For(0, slices.Length, s => {
                int f = s / SlicesPerFrame;
                float t = (s % SlicesPerFrame) / (float)(SlicesPerFrame - 1);
                slices[s] = TraceLight(slopeX[f], slopeY[f], width, height, dMax * t * t);
            });

            var result = new Texture2DArray(w, h, slices.Length, TextureFormat.BC4, true, true);
            for (int s = 0; s < slices.Length; s++){
                Texture2D slice = Compress(slices[s], w, h);
                for (int m = 0; m < slice.mipmapCount; m++)
                    result.SetPixelData(slice.GetPixelData<byte>(m), m, s);
                UnityEngine.Object.DestroyImmediate(slice);
            }
            result.wrapMode = TextureWrapMode.Repeat;
            result.filterMode = FilterMode.Trilinear;
            result.anisoLevel = 0;
            result.Apply(false, false);
            return result;
        }

        // 8x8 rays per texel, each landing where its slope moves it after displacement (in UV)
        static byte[] TraceLight(float[] slopeX, float[] slopeY, int w, int h, float displacement){
            const int rays = 8;
            float[] light = new float[w * h];
            for (int j = 0; j < h * rays; j++){
                float v = (j + 0.5f) / rays - 0.5f;
                int y0 = (int)Math.Floor(v);
                float fy = v - y0;
                int ya = ((y0 % h) + h) % h, yb = (ya + 1) % h;
                for (int i = 0; i < w * rays; i++){
                    float u = (i + 0.5f) / rays - 0.5f;
                    int x0 = (int)Math.Floor(u);
                    float fx = u - x0;
                    int xa = ((x0 % w) + w) % w, xb = (xa + 1) % w;
                    float sx = (slopeX[ya * w + xa] * (1 - fx) + slopeX[ya * w + xb] * fx) * (1 - fy) + (slopeX[yb * w + xa] * (1 - fx) + slopeX[yb * w + xb] * fx) * fy;
                    float sy = (slopeY[ya * w + xa] * (1 - fx) + slopeY[ya * w + xb] * fx) * (1 - fy) + (slopeY[yb * w + xa] * (1 - fx) + slopeY[yb * w + xb] * fx) * fy;
                    int lx = (((int)Math.Floor(u + 0.5f + displacement * sx * w)) % w + w) % w;
                    int ly = (((int)Math.Floor(v + 0.5f + displacement * sy * h)) % h + h) % h;
                    light[ly * w + lx] += 1f;
                }
            }
            byte[] bytes = new byte[w * h];
            float scale = 255f / (rays * rays * LightScale);
            for (int i = 0; i < bytes.Length; i++)
                bytes[i] = (byte)Math.Min(255, (int)Math.Round(light[i] * scale));
            return bytes;
        }

        static float[] GetCurvature(float[] x, float[] y, int w, int h){
            float[] k = new float[w * h];
            for (int j = 0; j < h; j++){
                int down = ((j + h - 1) % h) * w, up = ((j + 1) % h) * w, row = j * w;
                for (int i = 0; i < w; i++){
                    int left = (i + w - 1) % w, right = (i + 1) % w;
                    float dxdu = (x[row + right] - x[row + left]) * 0.5f * w;
                    float dydv = (y[up + i] - y[down + i]) * 0.5f * h;
                    k[row + i] = -(dxdu + dydv);
                }
            }
            return k;
        }

        static float[] Downsample(float[] src, int w, int h, out int nw, out int nh){
            nw = Math.Max(w / 2, 1);
            nh = Math.Max(h / 2, 1);
            float[] dst = new float[nw * nh];
            for (int j = 0; j < nh; j++){
                for (int i = 0; i < nw; i++){
                    int x0 = Math.Min(i * 2, w - 1), x1 = Math.Min(i * 2 + 1, w - 1);
                    int y0 = Math.Min(j * 2, h - 1), y1 = Math.Min(j * 2 + 1, h - 1);
                    dst[j * nw + i] = 0.25f * (src[y0 * w + x0] + src[y0 * w + x1] + src[y1 * w + x0] + src[y1 * w + x1]);
                }
            }
            return dst;
        }

        static Texture2D Compress(byte[] bytes, int w, int h){
            Texture2D tex = new Texture2D(w, h, TextureFormat.R8, true, true);
            tex.SetPixelData(bytes, 0);
            tex.Apply(true, false);
            EditorUtility.CompressTexture(tex, TextureFormat.BC4, TextureCompressionQuality.Best);
            return tex;
        }

        // The normals' x and y, from RGB or AG packing like UnpackNormal
        static void ReadNormals(Texture2DArray flipbook, int slice, out float[] x, out float[] y, out int w, out int h){
            w = flipbook.width;
            h = flipbook.height;
            RenderTexture rt = RenderTexture.GetTemporary(w, h, 0, RenderTextureFormat.ARGBFloat, RenderTextureReadWrite.Linear);
            Texture2D read = new Texture2D(w, h, TextureFormat.RGBAFloat, false, true);
            RenderTexture previous = RenderTexture.active;
            try {
                Graphics.Blit(flipbook, rt, slice, 0);
                RenderTexture.active = rt;
                read.ReadPixels(new Rect(0, 0, w, h), 0, 0);
                read.Apply(false, false);
                Color[] pixels = read.GetPixels();
                x = new float[pixels.Length];
                y = new float[pixels.Length];
                for (int i = 0; i < pixels.Length; i++){
                    x[i] = pixels[i].r * pixels[i].a * 2f - 1f;
                    y[i] = pixels[i].g * 2f - 1f;
                }
            }
            finally {
                RenderTexture.active = previous;
                RenderTexture.ReleaseTemporary(rt);
                UnityEngine.Object.DestroyImmediate(read);
            }
        }

        static string Format(string source, string hash, Vector4 data){
            CultureInfo c = CultureInfo.InvariantCulture;
            return $"{Tag}|{source}|{hash}|{data.x.ToString("R", c)},{data.y.ToString("R", c)},{data.z.ToString("R", c)},{data.w.ToString("R", c)}";
        }

        static bool TryParse(string userData, out string source, out string hash, out Vector4 data){
            source = hash = null;
            data = Vector4.zero;
            if (string.IsNullOrEmpty(userData))
                return false;
            string[] parts = userData.Split('|');
            if (parts.Length != 4 || parts[0] != Tag)
                return false;
            string[] values = parts[3].Split(',');
            if (values.Length != 4)
                return false;
            for (int i = 0; i < 4; i++){
                if (!float.TryParse(values[i], NumberStyles.Float, CultureInfo.InvariantCulture, out float v))
                    return false;
                data[i] = v;
            }
            source = parts[1];
            hash = parts[2];
            return true;
        }
    }
}
