using UnityEditor;
using UnityEngine;

namespace Mochie {

    // The table for the closed form of an extra light's single scattering in the water's fog (Sun et al. 2005, "A Practical
    // Analytic Single Scattering Model for Real Time Rendering"), with Unity's falloff instead of the inverse square, and the
    // light's own way through the water fading at 1 / SUNLIGHT_FADE of the view's rate (WaterOptics.cginc, 2):
    // T(u, r, t) = the integral from t to pi/2 of exp(-u (psi(t') - psi(t))) dt', psi(t) = 2 tan(t) + sqrt(tan(t)^2 + r^2).
    // x across is u / (u + 1), y is r, z is t / pi + 0.5
    public static class WaterAirlightTable {

        public const string AssetPath = "Assets/_Water/Free/Textures/Water Airlight Table.asset";
        public const int SizeU = 32, SizeR = 16, SizeT = 65;
        const double SunlightFade = 2;
        const int Steps = 2048;

        public static Texture3D Make(){
            var tex = new Texture3D(SizeU, SizeR, SizeT, TextureFormat.RHalf, false) {
                name = "Water Airlight Table",
                wrapMode = TextureWrapMode.Clamp,
                filterMode = FilterMode.Bilinear,
            };
            var halves = new ushort[SizeU * SizeR * SizeT];
            for (int z = 0; z < SizeT; z++){
                double t = (z / (double)(SizeT - 1) - 0.5) * System.Math.PI;
                for (int y = 0; y < SizeR; y++){
                    double r = y / (double)(SizeR - 1);
                    for (int x = 0; x < SizeU; x++){
                        double c = x / (double)(SizeU - 1);
                        double u = c < 1 ? c / (1 - c) : 1e6;
                        halves[x + SizeU * (y + SizeR * z)] = Mathf.FloatToHalf((float)Tail(u, r, t));
                    }
                }
            }
            tex.SetPixelData(halves, 0);
            tex.Apply(false, false);
            var existing = AssetDatabase.LoadAssetAtPath<Texture3D>(AssetPath);
            if (existing != null){
                EditorUtility.CopySerialized(tex, existing);
                Object.DestroyImmediate(tex);
                EditorUtility.SetDirty(existing);
                AssetDatabase.SaveAssetIfDirty(existing);
                return existing;
            }
            string folder = System.IO.Path.GetDirectoryName(AssetPath).Replace('\\', '/');
            if (!AssetDatabase.IsValidFolder(folder))
                AssetDatabase.CreateFolder(System.IO.Path.GetDirectoryName(folder).Replace('\\', '/'), System.IO.Path.GetFileName(folder));
            AssetDatabase.CreateAsset(tex, AssetPath);
            return tex;
        }

        static double Psi(double t, double r){
            double tan = System.Math.Tan(t);
            return SunlightFade * tan + System.Math.Sqrt(tan * tan + r * r);
        }

        // The trapezoid rule over q with t' = t + (pi/2 - t) q^2, so the steps crowd where the integrand starts at 1 and falls
        static double Tail(double u, double r, double t){
            const double end = System.Math.PI / 2 - 1e-7;
            if (t >= end)
                return 0;
            double span = end - t, start = Psi(t, r), h = 1.0 / Steps, sum = 0;
            for (int i = 0; i <= Steps; i++){
                double q = i * h;
                double f = System.Math.Exp(-u * (Psi(t + span * q * q, r) - start)) * span * 2 * q;
                sum += i == 0 || i == Steps ? 0.5 * f : f;
            }
            return sum * h;
        }
    }
}
