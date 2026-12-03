using UnityEngine;
using UnityEngine.Rendering;

namespace Mochie {

    // The Underwater shaders are stubs now, this stays for the link's stand-in material and the old upgrade steps
    public static class UnderwaterEditor {

        static void SetPasses(Material mat, bool mobile){
            mat.SetShaderPassEnabled("ForwardBase", !mobile);
            mat.SetShaderPassEnabled("Always", (mat.GetInt("_DoFToggle") == 1 || MeniscusOn(mat)) && !mobile);
        }

        static bool MeniscusOn(Material mat){
            return MGUI.IsProVersion(mat) && mat.GetInt("_MeniscusToggle") == 1 && mat.GetInt("_HasWaterSurface") == 1
                && UnderwaterWaterLink.IsWater(UnderwaterWaterLink.GetWater(mat));
        }

        public static void ApplyMaterialSettings(Material mat){
            SetPasses(mat, MGUI.IsMobileBuildTarget());
            MGUI.SetKeyword(mat, "DOF_ENABLED", mat.GetInt("_DoFToggle") == 1);
            int queue = mat.shader.renderQueue + mat.GetInt("_QueueOffset");
            if (mat.renderQueue != queue)
                mat.renderQueue = queue;
            int causticsMode = mat.GetInt("_CausticsMode");
            Material water = UnderwaterWaterLink.GetWater(mat);
            bool hasWater = UnderwaterWaterLink.IsWater(water);
            int causticsStyle = hasWater && UnderwaterWaterLink.WaterCausticsOff(water) ? -1 : causticsMode;
            MGUI.SetKeyword(mat, "_CAUSTICS_VORONOI_ON", causticsStyle == 0);
            MGUI.SetKeyword(mat, "_CAUSTICS_TEXTURE_ON", causticsStyle == 1);
            MGUI.SetKeyword(mat, "_CAUSTICS_FLIPBOOK_ON", causticsStyle == 2);
            MGUI.SetKeyword(mat, "_CAUSTICS_NORMALMAP_ON", causticsStyle == 3 && mat.GetInt("_CausticsToggle") == 1);
            bool godRays = UnderwaterWaterLink.GodRaysOn(mat);
            MGUI.SetKeyword(mat, "_GODRAYS_ON", godRays);
            bool normalMapFlipbook = mat.GetInt("_NormalMapMode") == 1;
            MGUI.SetKeyword(mat, "_NORMALMAP_FLIPBOOK_ON", normalMapFlipbook);
            MGUI.SetKeyword(mat, "_NORMALMAP_1_ON", !normalMapFlipbook && mat.GetInt("_Normal1Toggle") == 1);
            MGUI.SetKeyword(mat, "_GODRAYS_FLIPBOOK_ON", godRays && mat.GetInt("_GodRaysPattern") == 1);
            bool isPro = MGUI.IsProVersion(mat);
            MGUI.SetKeyword(mat, "_ABSORPTION_ON", mat.GetInt("_AbsorptionToggle") == 1);
            MGUI.SetKeyword(mat, "_PARTICLES_ON", isPro && mat.GetInt("_ParticlesToggle") == 1);
            MGUI.SetKeyword(mat, "_MENISCUS_ON", MeniscusOn(mat));
            int waveMode = hasWater && mat.GetInt("_HasWaterSurface") == 1 ? mat.GetInt("_VertOffsetMode") : 0;
            MGUI.SetKeyword(mat, "_NOISE_TEXTURE_ON", waveMode == 1);
            MGUI.SetKeyword(mat, "_GERSTNER_WAVES_ON", waveMode == 2);
            MGUI.SetKeyword(mat, "_VORONOI_ON", waveMode == 3);
            MGUI.SetKeyword(mat, "_VERT_FLIPBOOK_ON", waveMode == 4);
            MGUI.SetKeyword(mat, "_FLOW_ON", waveMode == 4 && mat.GetInt("_FlowToggle") == 1);
            bool shorelineWaves = waveMode == 2 || (waveMode == 4 && mat.GetInt("_FlowToggle") == 1);
            MGUI.SetKeyword(mat, "_SHORELINE_ON", isPro && shorelineWaves && mat.GetInt("_ShorelineToggle") == 1);
            if (mat.HasProperty("_ShoalingToggle"))
                MGUI.SetKeyword(mat, "_SHOALING_ON", isPro && waveMode == 2 && mat.GetInt("_ShorelineToggle") == 1 && mat.GetInt("_ShoalingToggle") == 1);
            if (mat.HasProperty("_FFTToggle"))
                MGUI.SetKeyword(mat, "_FFT_ON", isPro && waveMode == 2 && mat.GetInt("_FFTToggle") == 1 && mat.GetTexture("_FFTDisplacementMap") != null);
            MGUI.SetTimeSourceKeywords(mat);
            int srcBlend = causticsMode == 3 ? (int)BlendMode.DstColor : (int)BlendMode.One;
            int dstBlend = causticsMode == 3 ? (int)BlendMode.SrcColor : (int)BlendMode.One;
            if (mat.GetInt("_CausticsSrcBlend") != srcBlend)
                mat.SetInt("_CausticsSrcBlend", srcBlend);
            if (mat.GetInt("_CausticsDstBlend") != dstBlend)
                mat.SetInt("_CausticsDstBlend", dstBlend);
        }
    }
}
