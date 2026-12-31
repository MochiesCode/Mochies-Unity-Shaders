using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Threading.Tasks;
using UnityEditor;
using UnityEngine;

namespace Mochie {

    public static class WaterCausticsMaps {

        const string Tag = "MochieWaterCaustics";
        const string LightKind = "light";
        const string CurvatureKind = "curvature2";
        const int LightSlices = 16;
        const int LightMaxSize = 512;
        const float LightScale = 8f;

        static readonly Dictionary<string, string> builtIn = new Dictionary<string, string> {
            { "4229641ad60880a4a8e7c5614adf58a3", "1c4dfc071ed1452d82f09ab3eb2404b6" }, // Normal 3
            { "8c0fe4ffb1eaa3748a17395d8c9bd71a", "be7f1457e5a74a0bb53e78780ac1cf18" }, // Normal 2
            { "a8c438561072d124da8228cedc01ac9d", "23befa52e67e49409ba95d35da8e0efd" }, // Normal Array
        };

        static readonly HashSet<string> pending = new HashSet<string>();
        static readonly HashSet<string> failed = new HashSet<string>();

        public static bool TryGet(Texture normalMap, bool bakeNow, out Texture caustics, out Vector4 data, out Vector4 correlation){
            if (TryFind(normalMap, out caustics, out data, out correlation))
                return true;
            if (!bakeNow){
                Queue(normalMap);
                return false;
            }
            string path = AssetDatabase.GetAssetPath(normalMap);
            if (failed.Contains(path + GetContentsHash(path)))
                return false;
            try {
                Make(normalMap);
            }
            catch (Exception e){
                failed.Add(path + GetContentsHash(path));
                Debug.LogError($"[Mochie] Couldn't bake the caustics of {path}: {e.Message}", normalMap);
                return false;
            }
            return TryFind(normalMap, out caustics, out data, out correlation);
        }

        public static bool TryFind(Texture normalMap, out Texture caustics, out Vector4 data, out Vector4 correlation){
            caustics = null;
            data = correlation = Vector4.zero;
            string normalPath = AssetDatabase.GetAssetPath(normalMap);
            string normalGuid = AssetDatabase.AssetPathToGUID(normalPath);
            if (string.IsNullOrEmpty(normalGuid))
                return false;
            bool isBuiltIn = builtIn.TryGetValue(normalGuid, out string causticsGuid);
            string path = isBuiltIn ? AssetDatabase.GUIDToAssetPath(causticsGuid) : GetSavePath(normalPath, normalGuid);
            if (string.IsNullOrEmpty(path))
                return false;
            AssetImporter importer = AssetImporter.GetAtPath(path);
            if (importer == null || !TryParse(importer.userData, out string kind, out string source, out string hash, out data, out correlation))
                return false;
            if (kind != KindOf(normalMap))
                return false;
            if (!isBuiltIn && (source != normalGuid || !IsCurrent(hash, normalPath)))
                return false;
            caustics = AssetDatabase.LoadAssetAtPath<Texture>(path);
            return caustics != null;
        }

        static string KindOf(Texture normalMap) => normalMap is Texture2DArray ? CurvatureKind : LightKind;

        static string GetSavePath(string normalPath, string normalGuid){
            string name = Path.GetFileNameWithoutExtension(normalPath);
            if (normalPath.StartsWith("Assets/", StringComparison.Ordinal))
                return $"{Path.GetDirectoryName(normalPath).Replace('\\', '/')}/{name} Caustics.asset";
            return $"Assets/{name} Caustics {normalGuid.Substring(0, 8)}.asset";
        }

        static readonly Dictionary<string, (Hash128 imported, string hash)> contentsHashes = new Dictionary<string, (Hash128 imported, string hash)>();

        // The file and its import settings. Unity's dependency hash also changes with the build target
        internal static string GetContentsHash(string path){
            Hash128 imported = AssetDatabase.GetAssetDependencyHash(path);
            if (contentsHashes.TryGetValue(path, out var known) && known.imported == imported)
                return known.hash;
            string file = FileUtil.GetPhysicalPath(path);
            var hash = new Hash128();
            foreach (string part in new[] { file, file + ".meta" }){
                // Git can change the line endings
                if (File.Exists(part))
                    hash.Append(Array.FindAll(File.ReadAllBytes(part), b => b != '\r'));
            }
            contentsHashes[path] = (imported, hash.ToString());
            return hash.ToString();
        }

        // Older bakes hold the dependency hash
        internal static bool IsCurrent(string hash, string path) => hash == GetContentsHash(path) || hash == AssetDatabase.GetAssetDependencyHash(path).ToString();

        static void Queue(Texture normalMap){
            string path = AssetDatabase.GetAssetPath(normalMap);
            if (failed.Contains(path + GetContentsHash(path)))
                return;
            if (pending.Count == 0)
                EditorApplication.delayCall += MakePending;
            pending.Add(path);
        }

        static void MakePending(){
            List<string> paths = new List<string>(pending);
            pending.Clear();
            try {
                for (int i = 0; i < paths.Count; i++){
                    EditorUtility.DisplayProgressBar("Mochie Water", $"Baking the caustics of {Path.GetFileName(paths[i])}", (float)i / paths.Count);
                    Texture normalMap = AssetDatabase.LoadAssetAtPath<Texture>(paths[i]);
                    try {
                        if (normalMap != null)
                            Make(normalMap);
                    }
                    catch (Exception e){
                        failed.Add(paths[i] + GetContentsHash(paths[i]));
                        Debug.LogError($"[Mochie] Couldn't bake the caustics of {paths[i]}: {e.Message}", normalMap);
                    }
                }
            }
            finally {
                EditorUtility.ClearProgressBar();
            }
            UnityEditorInternal.InternalEditorUtility.RepaintAllViews();
        }

        public static string Make(Texture normalMap){
            string normalPath = AssetDatabase.GetAssetPath(normalMap);
            string normalGuid = AssetDatabase.AssetPathToGUID(normalPath);
            string path = GetSavePath(normalPath, normalGuid);
            Texture caustics = Bake(normalMap, out Vector4 data, out Vector4 correlation);
            caustics.name = Path.GetFileNameWithoutExtension(path);

            Texture existing = AssetDatabase.LoadAssetAtPath<Texture>(path);
            if (existing != null && existing.GetType() == caustics.GetType()){
                EditorUtility.CopySerialized(caustics, existing);
                UnityEngine.Object.DestroyImmediate(caustics);
                caustics = existing;
            }
            else {
                if (existing != null)
                    AssetDatabase.DeleteAsset(path);
                AssetDatabase.CreateAsset(caustics, path);
            }
            SerializedObject so = new SerializedObject(caustics);
            so.FindProperty("m_IsReadable").boolValue = false;
            so.ApplyModifiedPropertiesWithoutUndo();
            AssetDatabase.SaveAssetIfDirty(caustics);

            AssetImporter importer = AssetImporter.GetAtPath(path);
            importer.userData = Format(KindOf(normalMap), normalGuid, GetContentsHash(normalPath), data, correlation);
            importer.SaveAndReimport();
            return path;
        }

        public static Texture Bake(Texture normalMap, out Vector4 data, out Vector4 correlation){
            correlation = Vector4.zero;
            if (normalMap is Texture2DArray array)
                return BakeCurvature(array, out data, out correlation);
            return BakeLight(normalMap, out data);
        }

        public static Texture Bake(Texture normalMap, out Vector4 data) => Bake(normalMap, out data, out _);

        static Texture2DArray BakeLight(Texture normalMap, out Vector4 data){
            ReadNormals(normalMap, 0, out float[] x, out float[] y, out int w, out int h);
            while (w > LightMaxSize || h > LightMaxSize){
                x = Downsample(x, w, h, out int nw, out int nh);
                y = Downsample(y, w, h, out _, out _);
                w = nw;
                h = nh;
            }
            float[] slopeX = new float[w * h], slopeY = new float[w * h];
            for (int i = 0; i < x.Length; i++){
                slopeX[i] = -x[i];
                slopeY[i] = -y[i];
            }

            float[] curvature = GetCurvature(x, y, w, h);
            double curvatureSum = 0;
            for (int i = 0; i < curvature.Length; i++)
                curvatureSum += curvature[i] * curvature[i];
            float curvatureRms = (float)Math.Sqrt(curvatureSum / curvature.Length);
            float dMax = 16f / Math.Max(curvatureRms, 1e-3f);
            data = new Vector4(dMax, LightScale, 0, 0);

            byte[][] slices = new byte[LightSlices][];
            Parallel.For(0, LightSlices, k => {
                float t = k / (float)(LightSlices - 1);
                slices[k] = TraceLight(slopeX, slopeY, w, h, dMax * t * t);
            });

            Texture2DArray result = new Texture2DArray(w, h, LightSlices, TextureFormat.BC4, true, true);
            for (int k = 0; k < LightSlices; k++){
                Texture2D slice = Compress(slices[k], w, h);
                for (int m = 0; m < slice.mipmapCount; m++)
                    result.SetPixelData(slice.GetPixelData<byte>(m), m, k);
                UnityEngine.Object.DestroyImmediate(slice);
            }
            result.wrapMode = TextureWrapMode.Repeat;
            result.filterMode = FilterMode.Trilinear;
            result.anisoLevel = 0;
            result.Apply(false, false);
            return result;
        }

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

        static Texture2DArray BakeCurvature(Texture2DArray normalMap, out Vector4 data, out Vector4 correlation){
            int w = normalMap.width, h = normalMap.height, depth = normalMap.depth;
            List<float[]> slices = new List<float[]>();
            double slopeSum = 0;
            for (int s = 0; s < depth; s++){
                ReadNormals(normalMap, s, out float[] x, out float[] y, out w, out h);
                slices.Add(GetCurvature(x, y, w, h));
                for (int i = 0; i < x.Length; i++)
                    slopeSum += x[i] * x[i] + y[i] * y[i];
            }
            float slopeRms = (float)Math.Sqrt(slopeSum / ((double)w * h * depth));

            int mipCount = 1 + (int)Math.Floor(Math.Log(Math.Max(w, h), 2));
            float[][][] mips = new float[depth][][];
            for (int s = 0; s < depth; s++){
                mips[s] = new float[mipCount][];
                mips[s][0] = slices[s];
                int mw = w, mh = h;
                for (int m = 1; m < mipCount; m++){
                    mips[s][m] = Downsample(mips[s][m - 1], mw, mh, out int nw, out int nh);
                    mw = nw;
                    mh = nh;
                }
            }

            double[] mipSquares = new double[mipCount];
            long[] mipTexels = new long[mipCount];
            for (int s = 0; s < depth; s++){
                for (int m = 0; m < mipCount; m++){
                    float[] mip = mips[s][m];
                    for (int i = 0; i < mip.Length; i++)
                        mipSquares[m] += mip[i] * mip[i];
                    mipTexels[m] += mip.Length;
                }
            }

            for (int m = 2; m < mipCount && depth > 1; m++){
                int radius = Math.Min((1 << (m - 1)) - 1, depth / 2);
                float[][] smoothed = new float[depth][];
                double squares = 0;
                for (int s = 0; s < depth; s++){
                    float[] sum = new float[mips[s][m].Length];
                    for (int j = -radius; j <= radius; j++){
                        float weight = radius + 1 - Math.Abs(j);
                        float[] frame = mips[((s + j) % depth + depth) % depth][m];
                        for (int i = 0; i < sum.Length; i++)
                            sum[i] += frame[i] * weight;
                    }
                    for (int i = 0; i < sum.Length; i++)
                        squares += sum[i] * sum[i];
                    smoothed[s] = sum;
                }
                float rescale = squares > 0 ? (float)Math.Sqrt(mipSquares[m] / squares) : 0f;
                for (int s = 0; s < depth; s++){
                    for (int i = 0; i < smoothed[s].Length; i++)
                        smoothed[s][i] *= rescale;
                    mips[s][m] = smoothed[s];
                }
            }

            double[] mipCross = new double[mipCount];
            for (int s = 0; s < depth; s++){
                for (int m = 0; m < mipCount; m++){
                    float[] mip = mips[s][m], next = mips[(s + 1) % depth][m];
                    for (int i = 0; i < mip.Length; i++)
                        mipCross[m] += mip[i] * next[i];
                }
            }
            float GetCorrelation(int m){
                m = Math.Min(m, mipCount - 1);
                return mipSquares[m] > 0 ? Mathf.Clamp01((float)(mipCross[m] / mipSquares[m])) : 1f;
            }
            correlation = new Vector4(GetCorrelation(1), GetCorrelation(2), GetCorrelation(3), GetCorrelation(4));
            float rms0 = (float)Math.Sqrt(mipSquares[0] / mipTexels[0]);
            float range = Math.Max(rms0 * 4f, 1e-6f);

            int fitCount = Math.Min(mipCount, 7);
            double num = 0, den = 0;
            for (int m = 1; m < fitCount; m++){
                double rms = Math.Sqrt(mipSquares[m] / mipTexels[m]);
                num += m * Math.Log(rms0 / Math.Max(rms, 1e-12), 2);
                den += m * m;
            }
            float decay = den > 0 ? (float)(num / den) : 0f;
            data = new Vector4(range, slopeRms, rms0, decay);

            Texture2DArray result = new Texture2DArray(w, h, depth, TextureFormat.BC4, true, true);
            float scale = 0.5f / range;
            for (int s = 0; s < depth; s++){
                Texture2D slice = new Texture2D(w, h, TextureFormat.R8, true, true);
                for (int m = 0; m < slice.mipmapCount; m++){
                    float[] mip = mips[s][Math.Min(m, mipCount - 1)];
                    byte[] bytes = new byte[mip.Length];
                    for (int i = 0; i < bytes.Length; i++)
                        bytes[i] = (byte)Mathf.Clamp(Mathf.RoundToInt((0.5f + mip[i] * scale) * 255f), 0, 255);
                    slice.SetPixelData(bytes, m);
                }
                slice.Apply(false, false);
                EditorUtility.CompressTexture(slice, TextureFormat.BC4, TextureCompressionQuality.Best);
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

        static void ReadNormals(Texture normalMap, int slice, out float[] x, out float[] y, out int w, out int h){
            w = normalMap.width;
            h = normalMap.height;
            string path = AssetDatabase.GetAssetPath(normalMap);
            TextureImporter importer = AssetImporter.GetAtPath(path) as TextureImporter;
            string ext = Path.GetExtension(path).ToLowerInvariant();
            if (normalMap is Texture2D && importer != null && !importer.convertToNormalmap && (ext == ".png" || ext == ".jpg" || ext == ".jpeg")){
                Texture2D file = new Texture2D(2, 2, TextureFormat.RGBA32, false, true);
                try {
                    if (file.LoadImage(File.ReadAllBytes(path)) && file.width == w && file.height == h){
                        Color32[] pixels = file.GetPixels32();
                        float flipY = importer.flipGreenChannel ? -1f : 1f;
                        x = new float[pixels.Length];
                        y = new float[pixels.Length];
                        for (int i = 0; i < pixels.Length; i++){
                            x[i] = pixels[i].r / 255f * 2f - 1f;
                            y[i] = (pixels[i].g / 255f * 2f - 1f) * flipY;
                        }
                        return;
                    }
                }
                finally {
                    UnityEngine.Object.DestroyImmediate(file);
                }
            }

            RenderTexture rt = RenderTexture.GetTemporary(w, h, 0, RenderTextureFormat.ARGBFloat, RenderTextureReadWrite.Linear);
            Texture2D read = new Texture2D(w, h, TextureFormat.RGBAFloat, false, true);
            RenderTexture previous = RenderTexture.active;
            try {
                if (normalMap is Texture2DArray)
                    Graphics.Blit(normalMap, rt, slice, 0);
                else
                    Graphics.Blit(normalMap, rt);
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

        static string Format(string kind, string source, string hash, Vector4 data, Vector4 correlation){
            string text = $"{Tag}|{kind}|{source}|{hash}|{FormatVector(data)}";
            return kind == CurvatureKind ? $"{text}|{FormatVector(correlation)}" : text;
        }

        static string FormatVector(Vector4 v){
            CultureInfo c = CultureInfo.InvariantCulture;
            return $"{v.x.ToString("R", c)},{v.y.ToString("R", c)},{v.z.ToString("R", c)},{v.w.ToString("R", c)}";
        }

        static bool TryParse(string userData, out string kind, out string source, out string hash, out Vector4 data, out Vector4 correlation){
            kind = source = hash = null;
            data = correlation = Vector4.zero;
            if (string.IsNullOrEmpty(userData))
                return false;
            string[] parts = userData.Split('|');
            if (parts.Length < 5 || parts[0] != Tag)
                return false;
            bool curvature = parts[1] == CurvatureKind;
            if (parts.Length != (curvature ? 6 : 5) || !TryParseVector(parts[4], out data))
                return false;
            if (curvature && !TryParseVector(parts[5], out correlation))
                return false;
            kind = parts[1];
            source = parts[2];
            hash = parts[3];
            return true;
        }

        static bool TryParseVector(string text, out Vector4 v){
            v = Vector4.zero;
            string[] values = text.Split(',');
            if (values.Length != 4)
                return false;
            for (int i = 0; i < 4; i++){
                if (!float.TryParse(values[i], NumberStyles.Float, CultureInfo.InvariantCulture, out float f))
                    return false;
                v[i] = f;
            }
            return true;
        }
    }
}
