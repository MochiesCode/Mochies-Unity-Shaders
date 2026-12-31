using System;
using System.Collections.Generic;
using UnityEngine;

namespace Mochie {
    /// <summary>
    /// Information about an unused texture slot identified on a material.
    /// </summary>
    public struct UnusedTextureInfo {
        public string propertyName;
        public Texture assignedTexture;
        public string reason;
        /// <summary>
        /// True for shader default textures users can't easily reassign, stripped from build copies only.
        /// </summary>
        public bool buildOnly;

        public UnusedTextureInfo(string propertyName, Texture assignedTexture, string reason, bool buildOnly) {
            this.propertyName = propertyName;
            this.assignedTexture = assignedTexture;
            this.reason = reason;
            this.buildOnly = buildOnly;
        }
    }

    /// <summary>
    /// Evaluates Mochie shader materials and determines which texture slots are unused. Rules mirror the shader code, not the inspector.
    /// </summary>
    public static class MochieShaderStripRules {

        // Default textures and baked maps hidden from the UI, and textures the shader doesn't sample, build copies only
        static readonly HashSet<string> BuildOnlyProperties = new HashSet<string>(StringComparer.Ordinal) {
            "_DFG", "_RainSheet", "_DropletMask", "_NoiseTexSSR", "_TANoiseTex", "_PatchNoiseTex", "_ColorGradingLUT",
            "_WaterMapMoments", "_WaterMapHeights", "_WaterAirlightTable", "_WaterShoreMap", "_AreaField", "_WetnessMap"
        };

        static readonly string[] AreaLitTextures = { "_LightMesh", "_LightTex0", "_LightTex1", "_LightTex2", "_LightTex3" };

        // Only sampled with Separate masking
        static readonly string[] UberSeparateMasks = {
            "_ReflectionMask", "_SpecularMask", "_MatcapMask", "_MatcapBlendMask", "_ERimMask", "_RimMask", "_InterpMask",
            "_RefractionMask", "_SubsurfaceMask", "_ShadowMask", "_DiffuseMask", "_DetailMask", "_EmissMask", "_PulseMask",
            "_FilterMask", "_OutlineMask"
        };

        // Only sampled inside _SHADING_ON blocks with no keyword of their own
        static readonly string[] UberShadingOnlyTextures = {
            "_SmoothnessMap", "_OcclusionMap", "_DetailOcclusionMap", "_AOTintTex", "_DetailAlbedoMap", "_DetailRoughnessMap",
            "_DetailMetallic", "_DetailMask", "_ShadowMask", "_DiffuseMask", "_RimMask", "_ShadowRamp", "_DetailShadowMap",
            "_IridescenceMask", "_IridescenceRamp", "_PackedMask0", "_PackedMask1", "_PackedMask2"
        };

        static readonly string[] ScreenFXProOnlyTextures = {
            "_OutlineCube", "_OutlineCubeAlt", "_OutlineBackgroundCube", "_OutlineTex", "_OutlineTexAlt", "_ScreenTex", "_TPTexture", "_TPNoiseTex"
        };

        // Features Standard Mobile doesn't have, whose textures stay on materials swapped over from Standard
        static readonly string[] StandardMobileDetailTextures = { "_DetailPackedMap", "_DetailMetallicMap", "_DetailRoughnessMap", "_DetailOcclusionMap" };
        static readonly string[] StandardMobileRainTextures = { "_RainMask", "_RainSheet", "_DropletMask" };

        // Features Water Mobile doesn't have, whose textures stay on materials it swaps in for
        static readonly string[] WaterMobileMissingTextures = {
            "_NoiseTexSSR", "_NormalMapCaustics0", "_NormalMapCaustics1", "_NormalMapFlipbookCaustics", "_AreaLitMask", "_LTCGI_mat", "_LTCGI_amp",
            "_TANoiseTex", "_FoamNoiseTex", "_WaterMapMoments", "_WaterMapHeights", "_WaterAirlightTable"
        };
        static readonly string[] WaterShoreTextures = { "_WaterShoreMap", "_AreaField" };
        static readonly string[] WaterDecalTextures = { "_DecalAtlas", "_DecalNormalAtlas", "_DecalScatterMask", "_DecalRecords", "_DecalGrid" };
        internal static readonly string[] WaterFFTTextures = {
            "_FFTDisplacementMap", "_FFTSlopeMap", "_FFTDisplacementMap1", "_FFTSlopeMap1", "_FFTDisplacementMap2", "_FFTSlopeMap2",
            "_FFTFoamTrailMap", "_FFTFoamTrailMap1", "_FFTFoamTrailMap2"
        };

        /// <summary>
        /// Returns true if the material uses a Mochie shader.
        /// </summary>
        public static bool IsMochieMaterial(Material mat) {
            if (mat == null || mat.shader == null) return false;
            string shaderName = mat.shader.name;
            return shaderName.StartsWith("Mochie/", StringComparison.OrdinalIgnoreCase) ||
                   shaderName.StartsWith("Hidden/Mochie/", StringComparison.OrdinalIgnoreCase);
        }

        /// <summary>
        /// Analyzes a Mochie material and returns all texture slots that are not in use.
        /// </summary>
        public static List<UnusedTextureInfo> GetUnusedTextures(Material mat, HashSet<string> animatedProperties = null, bool allowValueRules = false) {
            if (!IsMochieMaterial(mat)) return new List<UnusedTextureInfo>();

            var c = new RuleContext(mat, animatedProperties, allowValueRules);
            string shaderName = mat.shader.name;

            if (shaderName.Contains("Standard")) {
                EvaluateStandardShader(c);
            }
            else if (shaderName.Contains("Uber")) {
                EvaluateUberShader(c);
            }
            else if (shaderName.Contains("Glass")) {
                EvaluateGlassShader(c);
            }
            else if (shaderName.Contains("Water") || shaderName.Contains("Underwater")) {
                EvaluateWaterShader(c);
            }
            else if (shaderName.Contains("Screen FX")) {
                EvaluateScreenFXShader(c);
            }
            else if (shaderName.Contains("Particles")) {
                EvaluateParticleShader(c);
            }
            else if (shaderName.Contains("LED Screen")) {
                EvaluateLEDShader(c);
            }
            else {
                patronRules?.Invoke(c, shaderName);
            }

            return c.results;
        }

        internal static Action<RuleContext, string> patronRules;

        #region Standard Shader Rules
        private static void EvaluateStandardShader(RuleContext c) {
            bool isMobile = MGUI.IsMobileVersion(c.mat);
            int workflow = c.Int("_PrimaryWorkflow");
            int sampleMode = c.Int("_PrimarySampleMode");
            bool packed = c.On("_WORKFLOW_PACKED_ON", workflow == 1);
            bool specular = c.On("_WORKFLOW_SPECULAR_ON", workflow == 2);

            if (isMobile) {
                c.Strip("_HeightMap", "Standard Mobile doesn't have parallax");
                c.Strip("_HeightMask", "Standard Mobile doesn't have parallax");
                foreach (string property in StandardMobileDetailTextures)
                    c.Strip(property, "Standard Mobile only has detail base color and normal maps");
                foreach (string property in StandardMobileRainTextures)
                    c.Strip(property, "Standard Mobile doesn't have rain");
                c.Strip("_NoiseTexSSR", "Standard Mobile doesn't have screen space reflections");
                c.Strip("_VertexMask", "Standard Mobile doesn't have vertex manipulation");
                c.Strip("_WindNoiseTex", "Standard Mobile doesn't have vertex manipulation");
            }

            // Primary workflow
            if (c.Off("_WORKFLOW_PACKED_ON", workflow != 1))
                c.Strip("_PackedMap", "Primary workflow is not Packed");
            if (c.Off("_WORKFLOW_SPECULAR_ON", workflow != 2))
                c.Strip("_SpecGlossMap", "Primary workflow is not Specular");
            if (packed) {
                c.Strip("_MetallicMap", "Primary workflow is Packed (metallic comes from the packed map)");
                c.Strip("_RoughnessMap", "Primary workflow is Packed (roughness comes from the packed map)");
                c.Strip("_OcclusionMap", "Primary workflow is Packed (occlusion comes from the packed map)");
                c.Strip("_HeightMap", "Primary workflow is Packed (height comes from the packed map)");
            }
            else if (specular) {
                c.Strip("_MetallicMap", "Primary workflow is Specular (no metallic map)");
                c.Strip("_DetailMetallicMap", "Primary workflow is Specular (no metallic for detail metallic to blend into)");
                if (c.Is("_SmoothnessSource", 1))
                    c.Strip("_RoughnessMap", "Smoothness source is Specular Alpha");
            }

            // Parallax (matches StandardEditor.SetKeywords)
            bool parallaxProperty = (workflow != 1 ? c.HasTex("_HeightMap") : c.Int("_PackedHeight") == 1) && sampleMode != 3;
            if (c.Off("_PARALLAX_ON", !parallaxProperty)) {
                c.Strip("_HeightMap", "Parallax is inactive (triplanar sampling)");
                c.Strip("_HeightMask", "Parallax is inactive");
            }

            // Detail workflow
            int detailWorkflow = c.Int("_DetailWorkflow");
            if (c.Off("_WORKFLOW_DETAIL_PACKED_ON", detailWorkflow != 1))
                c.Strip("_DetailPackedMap", "Detail workflow is not Packed");
            if (c.On("_WORKFLOW_DETAIL_PACKED_ON", detailWorkflow == 1)) {
                c.Strip("_DetailMetallicMap", "Detail workflow is Packed (separate detail metallic unused)");
                c.Strip("_DetailRoughnessMap", "Detail workflow is Packed (separate detail roughness unused)");
                c.Strip("_DetailOcclusionMap", "Detail workflow is Packed (separate detail occlusion unused)");
            }

            // Detail mask
            bool anyDetailKeyword = c.Kw("_DETAIL_MAINTEX_ON") || c.Kw("_DETAIL_NORMAL_ON") || c.Kw("_DETAIL_METALLIC_ON") ||
                                    c.Kw("_DETAIL_ROUGHNESS_ON") || c.Kw("_DETAIL_OCCLUSION_ON") || c.Kw("_WORKFLOW_DETAIL_PACKED_ON");
            bool anyDetailProperty = c.HasTex("_DetailMainTex") || c.HasTex("_DetailNormalMap") || c.HasTex("_DetailMetallicMap") ||
                                     c.HasTex("_DetailRoughnessMap") || c.HasTex("_DetailOcclusionMap") || detailWorkflow == 1;
            if (!anyDetailKeyword && !anyDetailProperty)
                c.Strip("_DetailMask", "No detail textures are in use");
            else if (isMobile && !c.Kw("_DETAIL_MAINTEX_ON") && !c.Kw("_DETAIL_NORMAL_ON") && !c.HasTex("_DetailMainTex") && !c.HasTex("_DetailNormalMap"))
                c.Strip("_DetailMask", "No detail textures Standard Mobile has are in use");

            // Emission
            if (c.Off("_EMISSION_ON", c.EmissiveIsBlack)) {
                c.Strip("_EmissionMap", "Emission is disabled");
                c.Strip("_EmissionMask", "Emission is disabled");
            }
            else if (c.BlackColor("_EmissionColor") || c.ZeroFloat("_EmissionStrength")) {
                c.Strip("_EmissionMap", "Emission colour or strength is zero");
                c.Strip("_EmissionMask", "Emission colour or strength is zero");
            }
            if (isMobile)
                c.Strip("_EmissionMask", "Standard Mobile doesn't use the emission mask");

            // Alpha mask
            bool opaque = !c.Kw("_ALPHATEST_ON") && !c.Kw("_ALPHADITHER_ON") && !c.Kw("_ALPHABLEND_ON") && !c.Kw("_ALPHAPREMULTIPLY_ON") && c.Int("_BlendMode") == 0;
            if (isMobile)
                c.Strip("_AlphaMask", "Standard Mobile doesn't use the alpha mask");
            else if (c.IsNot("_AlphaSource", 1))
                c.Strip("_AlphaMask", "Alpha source is not Alpha Mask");
            else if (opaque)
                c.Strip("_AlphaMask", "Blending mode is Opaque (alpha is unused)");
            else if (c.ZeroFloat("_AlphaMaskOpacity"))
                c.Strip("_AlphaMask", "Alpha mask opacity is zero");

            // Puddles
            if (isMobile)
                c.Strip("_PuddleTexture", "Standard Mobile doesn't support puddles");
            else if (c.Is("_PuddleToggle", 0))
                c.Strip("_PuddleTexture", "Puddles are disabled");
            else if (c.On("_PARALLAX_ON", parallaxProperty) && c.Is("_PuddleUseHeightMap", 1))
                c.Strip("_PuddleTexture", "Puddles use the height map");

            // Wetness
            if (isMobile)
                c.Strip("_WetnessMap", "Standard Mobile doesn't have wetness");
            else if (c.Off("_WETNESS_ON", c.Int("_WetnessToggle") == 0))
                c.Strip("_WetnessMap", "Wetness is disabled");

            // Rain
            int rainMode = c.Int("_RainMode");
            bool rainKeyword = c.Kw("_RAIN_DROPLETS_ON") || c.Kw("_RAIN_RIPPLES_ON") || c.Kw("_RAIN_AUTO_ON");
            bool dropletKeyword = c.Kw("_RAIN_DROPLETS_ON") || c.Kw("_RAIN_AUTO_ON");
            if (!rainKeyword && c.Int("_RainToggle") == 0) {
                c.Strip("_RainMask", "Rain is disabled");
                c.Strip("_RainSheet", "Rain is disabled");
                c.Strip("_DropletMask", "Rain is disabled");
            }
            else if (!dropletKeyword && rainMode == 1) {
                c.Strip("_RainSheet", "Rain mode is Ripples (droplet sheet unused)");
                c.Strip("_DropletMask", "Rain mode is Ripples (droplet mask unused)");
            }
            else if (c.ZeroFloat("_DynamicDroplets")) {
                c.Strip("_DropletMask", "Dynamic droplet strength is zero");
            }

            // SSR
            if (c.Off("_SSR_ON", c.Int("_SSRToggle") == 0))
                c.Strip("_NoiseTexSSR", "SSR is disabled");

            // Vertex manipulation and wind (runtime branches)
            if (c.Is("_VertexManipulationToggle", 0)) {
                c.Strip("_VertexMask", "Vertex manipulation is disabled");
                c.Strip("_WindNoiseTex", "Vertex manipulation is disabled");
            }
            else if (c.Is("_WindToggle", 0) || c.ZeroFloat("_WindStrength")) {
                c.Strip("_WindNoiseTex", "Wind is disabled");
            }

            // Subsurface scattering
            if (isMobile)
                c.Strip("_ThicknessMap", "Standard Mobile doesn't have subsurface scattering");
            else if (c.Off("_SUBSURFACE_ON", c.Int("_Subsurface") == 0))
                c.Strip("_ThicknessMap", "Subsurface scattering is disabled");

            // ApplyCustomLUT is commented out in StandardInput.cginc
            c.Strip("_ColorGradingLUT", "The shader doesn't currently sample a custom LUT");

            // Filament LUT (runtime branch)
            if (c.IsNot("_ShadingModel", 1))
                c.Strip("_DFG", "Shading model is not Google Filament");

            StripAreaLit(c, "_AreaLitOcclusion");
            StripLTCGI(c);
            StripBakeryRNM(c);
        }
        #endregion

        #region Uber Shader Rules
        private static void EvaluateUberShader(RuleContext c) {
            bool isPro = MGUI.IsProVersion(c.mat);
            bool isOutline = MGUI.IsOutline(c.mat);
            int renderMode = c.Int("_RenderMode", 1);
            bool noShading = renderMode == 0;
            int workflow = c.Int("_PBRWorkflow");

            // Unlit
            if (c.Off("_SHADING_ON", noShading)) {
                foreach (string property in UberShadingOnlyTextures)
                    c.Strip(property, "Shading is disabled");
                if (!c.Kw("_SPECULAR_WORKFLOW_ON"))
                    c.Strip("_SpecGlossMap", "Shading is disabled");
                // The shadow pass still reads metallic to premultiply alpha
                if (!c.Kw("_ALPHAPREMULTIPLY_ON") && c.Int("_BlendMode") != 5)
                    c.Strip("_MetallicGlossMap", "Shading is disabled");
            }

            // Workflow
            if (c.Off("_PACKED_WORKFLOW_ON", workflow < 3 || noShading))
                c.Strip("_PackedMap", "Workflow is not Packed");
            if (c.On("_PACKED_WORKFLOW_ON", workflow >= 3 && !noShading)) {
                c.Strip("_MetallicGlossMap", "Workflow is Packed (metallic comes from the packed map)");
                c.Strip("_SpecGlossMap", "Workflow is Packed (roughness comes from the packed map)");
                c.Strip("_SmoothnessMap", "Workflow is Packed");
                c.Strip("_OcclusionMap", "Workflow is Packed (occlusion comes from the packed map)");
                c.Strip("_ParallaxMap", "Workflow is Packed (height comes from the packed map)");
            }
            else if (c.On("_SPECULAR_WORKFLOW_ON", (workflow == 1 || workflow == 2) && !noShading)) {
                c.Strip("_MetallicGlossMap", "Workflow is Specular (no metallic map)");
                if (workflow == 2 && !c.IsAnimated("_PBRWorkflow"))
                    c.Strip("_SmoothnessMap", "Workflow is Specular (Alpha Smoothness)");
            }
            else if (!c.Kw("_SPECULAR_WORKFLOW_ON") && workflow == 0) {
                c.Strip("_SmoothnessMap", "Workflow is Metallic");
            }

            // Parallax (matches UberEditor.ApplyMaterialSettings)
            bool parallaxProperty = (workflow < 3 ? c.HasTex("_ParallaxMap") : c.HasTex("_PackedMap") && c.Int("_EnablePackedHeight") == 1) && !noShading;
            if (c.Off("_PARALLAXMAP_ON", !parallaxProperty))
                c.Strip("_ParallaxMap", "Parallax is inactive");

            // Normals
            if (c.Off("_NORMALMAP_ON", noShading))
                c.Strip("_BumpMap", "Shading is disabled");
            if (c.Off("_DETAIL_NORMALMAP_ON", noShading))
                c.Strip("_DetailNormalMap", "Shading is disabled");

            // Detail mask
            bool anyDetail = c.HasTex("_DetailNormalMap") || c.HasTex("_DetailRoughnessMap") || c.HasTex("_DetailOcclusionMap") ||
                             c.HasTex("_DetailAlbedoMap") || c.HasTex("_DetailMetallic") || c.Kw("_DETAIL_NORMALMAP_ON");
            if (!anyDetail)
                c.Strip("_DetailMask", "No detail textures are in use");

            // Reflections
            bool reflections = c.Int("_ReflectionsToggle") == 1;
            if (c.Off("_REFLECTIONS_ON", !reflections || noShading)) {
                c.Strip("_ReflCube", "Reflections are disabled");
                c.Strip("_ReflectionMask", "Reflections are disabled");
            }
            if (c.Off("_SCREENSPACE_REFLECTIONS_ON", !(c.Int("_SSR") == 1 && reflections && !noShading)))
                c.Strip("_NoiseTexSSR", "SSR is disabled");

            // Specular highlights
            bool specular = c.Int("_SpecularToggle") == 1;
            if (c.Off("_SPECULAR_ON", !specular || noShading))
                c.Strip("_SpecularMask", "Specular highlights are disabled");
            if (c.Off("_SPECULAR_COMBINED_ON", !specular || c.Int("_Specular") != 2 || noShading))
                c.Strip("_InterpMask", "Specular mode is not Combined");

            // Matcaps
            if (c.Off("_MATCAP_ON", c.Int("_MatcapToggle") == 0 || noShading)) {
                c.Strip("_Matcap", "Matcaps are disabled");
                c.Strip("_MatcapMask", "Matcaps are disabled");
                c.Strip("_MatcapNormal0", "Matcaps are disabled");
                c.Strip("_Matcap1", "Matcaps are disabled");
                c.Strip("_MatcapBlendMask", "Matcaps are disabled");
                c.Strip("_MatcapNormal1", "Matcaps are disabled");
            }
            else {
                if (c.Is("_MatcapNormal0Toggle", 0))
                    c.Strip("_MatcapNormal0", "Matcap 0 normal mapping is disabled");
                if (c.Is("_UseMatcap1", 0)) {
                    c.Strip("_Matcap1", "Matcap 1 is disabled");
                    c.Strip("_MatcapBlendMask", "Matcap 1 is disabled");
                    c.Strip("_MatcapNormal1", "Matcap 1 is disabled");
                }
                else if (c.Is("_MatcapNormal1Toggle", 0)) {
                    c.Strip("_MatcapNormal1", "Matcap 1 normal mapping is disabled");
                }
            }

            // Shadows (runtime branches)
            bool shadowsOff = c.Is("_ShadowToggle", 0);
            if (shadowsOff || c.Is("_ToonRampToggle", 0)) {
                c.Strip("_ShadowRamp", "The toon ramp is disabled");
                c.Strip("_DetailShadowMap", "The toon ramp is disabled");
                if (shadowsOff || c.Is("_RealtimeShadowToggle", 0))
                    c.Strip("_ShadowMask", "Shadows are disabled");
            }
            else if (c.Is("_ShadowMode", 0)) {
                c.Strip("_ShadowRamp", "Shadow mode is Manual Blend (ramp texture unused)");
            }

            // Subsurface scattering
            if (c.Off("_SUBSURFACE_ON", c.Int("_Subsurface") == 0 || noShading)) {
                c.Strip("_ThicknessMap", "Subsurface scattering is disabled");
                c.Strip("_ScatterTex", "Subsurface scattering is disabled");
                c.Strip("_SubsurfaceMask", "Subsurface scattering is disabled");
            }

            // Rim lighting
            if (c.Off("_RIM_ON", c.Int("_RimLighting") == 0 || noShading) || c.ZeroFloat("_RimStr")) {
                c.Strip("_RimTex", "Rim lighting is disabled");
                c.Strip("_RimMask", "Rim lighting is disabled");
            }
            if (c.Off("_ENVIRONMENT_RIM_ON", c.Int("_EnvironmentRim") == 0 || noShading) || c.ZeroFloat("_ERimStr")) {
                c.Strip("_ERimTex", "Environment rim is disabled");
                c.Strip("_ERimMask", "Environment rim is disabled");
            }

            if (c.ZeroFloat("_DisneyDiffuse") && c.ZeroFloat("_SHStr"))
                c.Strip("_DiffuseMask", "Disney diffuse and spherical harmonics strengths are zero");

            // Alpha mask (runtime branch)
            if (c.Is("_UseAlphaMask", 0))
                c.Strip("_AlphaMask", "Alpha source is Base Color Alpha");

            // Cubemap base color
            int cubeMode = c.Int("_CubeMode");
            if (c.Off("_CUBEMAP_ON", cubeMode != 1) && c.Off("_CUBEMAP_COMBINED_ON", cubeMode != 2))
                c.Strip("_MainTexCube0", "Base color mode is 2D");
            if (c.Off("_CUBEMAP_COMBINED_ON", cubeMode != 2))
                c.Strip("_CubeBlendMask", "Base color mode is not Combined");
            if (c.IsNot("_MirrorBehavior", 2))
                c.Strip("_MirrorTex", "Mirror behavior is not Textured Reflection");
            else if (c.On("_CUBEMAP_ON", cubeMode == 1))
                c.Strip("_MirrorTex", "Base color mode is Cubemap");

            // Near clip (runtime branch)
            if (c.Is("_NearClipToggle", 0))
                c.Strip("_NearClipMask", "Near clip is disabled");

            // Base color dissolve
            if (c.Off("_BASECOLOR_DISSOLVE_ON", c.Int("_BCDissolveToggle") == 0 || noShading)) {
                c.Strip("_MainTex2", "Base color dissolve is disabled");
                c.Strip("_BCNoiseTex", "Base color dissolve is disabled");
            }

            // Refraction
            if (c.Off("_REFRACTION_ON", c.Int("_Refraction") == 0 || noShading)) {
                c.Strip("_RefractionMask", "Refraction is disabled");
                c.Strip("_RefractionDissolveMask", "Refraction is disabled");
            }

            // Iridescence (runtime branches)
            if (c.Is("_Iridescence", 0)) {
                c.Strip("_IridescenceMask", "Iridescence is disabled");
                c.Strip("_IridescenceRamp", "Iridescence is disabled");
            }
            else if (c.Is("_IridescenceMode", 0)) {
                c.Strip("_IridescenceRamp", "Iridescence mode is Hue Shift");
            }

            // Emission
            if (c.Off("_EMISSION_ON", c.Int("_EmissionToggle") == 0)) {
                c.Strip("_EmissionMap", "Emission is disabled");
                c.Strip("_EmissionMap2", "Emission is disabled");
                c.Strip("_EmissMask", "Emission is disabled");
                c.Strip("_PulseMask", "Emission is disabled");
            }
            else {
                if ((c.BlackColor("_EmissionColor") || c.ZeroFloat("_EmissIntensity")) && c.IsNot("_EmissBlending", 1))
                    c.Strip("_EmissionMap", "Emission colour or intensity is zero");
                if ((c.BlackColor("_EmissionColor2") || c.ZeroFloat("_EmissIntensity2")) && c.IsNot("_EmissBlending2", 1))
                    c.Strip("_EmissionMap2", "Emission 2 colour or intensity is zero");
                if (c.Off("_PULSE_ON", c.Int("_PulseToggle") == 0))
                    c.Strip("_PulseMask", "Emission pulse is disabled");
            }

            // Filtering
            if (c.Off("_FILTERING_ON", c.Int("_Filtering") == 0)) {
                c.Strip("_FilterMask", "Filtering is disabled");
                c.Strip("_TeamColorMask", "Filtering is disabled");
            }
            else if (c.Is("_TeamFiltering", 0)) {
                c.Strip("_TeamColorMask", "Team colors are disabled");
            }
            if (c.Is("_AOFiltering", 0))
                c.Strip("_AOTintTex", "AO filtering is disabled");

            // Spritesheets
            bool spritesheetsOff = c.Off("_FLIPBOOK_ON", c.Int("_EnableSpritesheet") == 0 && c.Int("_EnableSpritesheet1") == 0);
            // Spritesheet 1 reads its flipbook with _Flipbook0's sampler
            bool flipbook1Sampled = !spritesheetsOff && !c.Is("_EnableSpritesheet1", 0) && !c.Is("_SpritesheetMode1", 1);
            StripUberSpritesheet(c, spritesheetsOff, "_EnableSpritesheet", "_SpritesheetMode0", "_Spritesheet", flipbook1Sampled ? null : "_Flipbook0", "0");
            StripUberSpritesheet(c, spritesheetsOff, "_EnableSpritesheet1", "_SpritesheetMode1", "_Spritesheet1", "_Flipbook1", "1");

            // Outlines
            if (!isOutline) {
                c.Strip("_OutlineTex", "Outlines only exist on the Outline variants");
                c.Strip("_OutlineMask", "Outlines only exist on the Outline variants");
            }

            // UV distortion
            int distortionStyle = c.Int("_DistortionStyle");
            bool noDistortionTargets = c.Is("_DistortMainUV", 0) && c.Is("_DistortDetailUV", 0) && c.Is("_DistortEmissUV", 0) &&
                                       c.Is("_DistortEmissUV2", 0) && c.Is("_DistortRimUV", 0) && c.Is("_DistortMatcap0", 0) &&
                                       c.Is("_DistortMatcap1", 0);
            if (c.Off("_UV_DISTORTION_ON", c.Int("_DistortionToggle") == 0) || noDistortionTargets || c.ZeroFloat("_DistortUVStr")) {
                c.Strip("_DistortUVMap", "UV distortion is disabled or has no targets");
                c.Strip("_DistortUVMask", "UV distortion is disabled or has no targets");
            }
            else if (c.Off("_UV_DISTORTION_NORMALMAP_ON", distortionStyle != 0)) {
                c.Strip("_DistortUVMap", "UV distortion mode is Simplex");
            }

            // Vertex manipulation
            if (c.Off("_VERTEX_MANIP_ON", c.Int("_VertexManipulationToggle") == 0)) {
                c.Strip("_VertexManipMask", "Vertex manipulation is disabled");
            }
            else if (c.ZeroVector3("_VertexExpansion") && c.ZeroFloat("_VertexRounding") && c.ZeroVector3("_VertexRotation") && c.ZeroVector3("_VertexRotationSpeed") && c.ZeroVector3("_VertexWave")
                && c.ZeroVector3("_VertexPosition") && c.Int("_VertexClock") == 0 && c.Int("_VertexWorldLock") == 0) {
                c.Strip("_VertexManipMask", "Vertex manipulation has nothing for its mask to affect");
            }

            // AudioLink geometry effects (Uber Pro only)
            if (!isPro) {
                c.Strip("_AudioLinkTriOffsetMask", "AudioLink triangle offset only exists on Uber Pro");
                c.Strip("_AudioLinkWireframeMask", "AudioLink wireframe only exists on Uber Pro");
            }
            else if (c.Off("_AUDIOLINK_ON", c.Int("_AudioLinkToggle") == 0)) {
                c.Strip("_AudioLinkTriOffsetMask", "AudioLink is disabled");
                c.Strip("_AudioLinkWireframeMask", "AudioLink is disabled");
            }
            else {
                if (c.ZeroFloat("_AudioLinkTriOffsetStrength"))
                    c.Strip("_AudioLinkTriOffsetMask", "AudioLink triangle offset strength is zero");
                if (c.ZeroFloat("_AudioLinkWireframeStrength"))
                    c.Strip("_AudioLinkWireframeMask", "AudioLink wireframe strength is zero");
            }

            // Dissolve (Uber Pro only)
            bool dissolve = c.Int("_DissolveToggle") == 1;
            int dissolveStyle = c.Int("_DissolveStyle");
            if (c.Off("_DISSOLVE_TEXTURE_ON", !dissolve || dissolveStyle != 0 || !isPro)) {
                c.Strip("_DissolveTex", "Dissolve mode is not Texture");
                c.Strip("_DissolveFlow", "Dissolve mode is not Texture");
            }
            else if (c.Is("_DissolveBlending", 0)) {
                c.Strip("_DissolveFlow", "Dissolve flow blending is disabled");
            }
            bool anyDissolveKeyword = c.Kw("_DISSOLVE_TEXTURE_ON") || c.Kw("_DISSOLVE_SIMPLEX_ON") || c.Kw("_DISSOLVE_GEOMETRY_ON");
            if (!anyDissolveKeyword && (!dissolve || !isPro))
                c.Strip("_DissolveMask", "Dissolve is disabled");

            // Masks
            bool masking = c.Int("_MaskingToggle") == 1;
            int maskingMode = c.Int("_MaskingMode");
            if (c.Off("_SEPARATE_MASKING_ON", !masking || maskingMode != 0)) {
                foreach (string property in UberSeparateMasks)
                    c.Strip(property, "Masking mode is not Separate");
            }
            if (c.Off("_PACKED_MASKING_ON", !masking || maskingMode != 1)) {
                c.Strip("_PackedMask0", "Masking mode is not Packed");
                c.Strip("_PackedMask1", "Masking mode is not Packed");
                c.Strip("_PackedMask2", "Masking mode is not Packed");
                c.Strip("_PackedMask3", "Masking mode is not Packed");
            }
        }

        private static void StripUberSpritesheet(RuleContext c, bool allOff, string toggle, string mode, string sheet, string flipbook, string label) {
            if (allOff || c.Is(toggle, 0)) {
                c.Strip(sheet, $"Spritesheet {label} is disabled");
                if (flipbook != null)
                    c.Strip(flipbook, $"Spritesheet {label} is disabled");
            }
            else if (c.Is(mode, 0)) {
                c.Strip(sheet, $"Spritesheet {label} mode is Flipbook (sprite sheet texture unused)");
            }
            else if (c.Is(mode, 1) && flipbook != null) {
                c.Strip(flipbook, $"Spritesheet {label} mode is Sprite Sheet (flipbook array unused)");
            }
        }
        #endregion

        #region Glass Shader Rules
        private static void EvaluateGlassShader(RuleContext c) {
            int workflow = c.Int("_Workflow");
            if (c.On("_WORKFLOW_PACKED_ON", workflow == 1)) {
                c.Strip("_RoughnessMap", "Workflow is Packed");
                c.Strip("_MetallicMap", "Workflow is Packed");
                c.Strip("_OcclusionMap", "Workflow is Packed");
            }
            if (c.Off("_WORKFLOW_PACKED_ON", workflow != 1))
                c.Strip("_PackedMap", "Workflow is not Packed");

            // Rain
            int rainMode = c.Int("_RainMode");
            bool isMobile = MGUI.IsMobileVersion(c.mat);
            if (isMobile) {
                foreach (string property in StandardMobileRainTextures)
                    c.Strip(property, "Glass Mobile doesn't have rain");
            }
            else if (c.Off("_RAIN_ON", c.Int("_RainToggle") == 0)) {
                c.Strip("_RainMask", "Rain is disabled");
                c.Strip("_RainSheet", "Rain is disabled");
                c.Strip("_DropletMask", "Rain is disabled");
            }
            else if (c.On("_RAINMODE_RIPPLE", rainMode == 1)) {
                c.Strip("_RainSheet", "Rain mode is Ripples");
                c.Strip("_DropletMask", "Rain mode is Ripples");
            }
            else if (c.ZeroFloat("_DynamicDroplets")) {
                c.Strip("_DropletMask", "Dynamic droplet strength is zero");
            }

            // SSR (matches GlassEditor.SetKeywords)
            bool isTwoPass = c.mat.shader.name.Contains("(Two Pass)");
            if (isMobile)
                c.Strip("_NoiseTexSSR", "Glass Mobile doesn't have screen space reflections");
            else if (c.Off("_SSR_ON", !(c.Int("_SSRToggle") == 1 && c.Int("_BlendMode") == 0 && !isTwoPass)))
                c.Strip("_NoiseTexSSR", "SSR is disabled");

            StripAreaLit(c, "_AreaLitMask");
            StripBakeryRNM(c);
            StripLTCGI(c);

            if (c.Off("_EMISSION_ON", c.EmissiveIsBlack))
                c.Strip("_EmissionMap", "Emission is disabled");
            else if (c.BlackColor("_EmissionColor") || c.ZeroFloat("_EmissionStrength"))
                c.Strip("_EmissionMap", "Emission colour or strength is zero");

            if (c.Off("_FILAMENT_ON", c.Int("_ShadingModel") != 1))
                c.Strip("_DFG", "Shading model is not Google Filament");
        }
        #endregion

        #region Water Shader Rules
        private static void EvaluateWaterShader(RuleContext c) {
            if (UnderwaterWaterLink.IsUnderwater(c.mat)) {
                EvaluateUnderwaterShader(c);
                return;
            }

            // The water map is always read, so it's never stripped

            if (MGUI.IsWaterMobile(c.mat)) {
                foreach (string property in WaterMobileMissingTextures)
                    c.Strip(property, "Water Mobile doesn't use this texture");
                foreach (string property in AreaLitTextures)
                    c.Strip(property, "Water Mobile doesn't have AreaLit");
            }

            if (c.On("_OPAQUE_MODE_ON", c.Int("_TransparencyMode") == 0))
                c.Strip("_OpacityMask", "Blending mode is Opaque");

            // Normal maps and their caustics
            bool flipbook = c.On("_NORMALMAP_FLIPBOOK_ON", c.Int("_NormalMapMode") == 1);
            if (flipbook) {
                c.Strip("_NormalMap0", "Normal map mode is Flipbook");
                c.Strip("_NormalMap1", "Normal map mode is Flipbook");
                c.Strip("_NormalMapCaustics0", "Normal map mode is Flipbook");
                c.Strip("_NormalMapCaustics1", "Normal map mode is Flipbook");
            }
            else if (c.Off("_NORMALMAP_FLIPBOOK_ON", c.Int("_NormalMapMode") == 0)) {
                c.Strip("_NormalMapFlipbook", "Normal map mode is Textures");
                c.Strip("_NormalMapFlipbookCaustics", "Normal map mode is Textures");
            }
            if (c.Off("_CAUSTICS_ON", c.Int("_CausticsToggle") == 0)) {
                c.Strip("_NormalMapCaustics0", "Caustics are disabled");
                c.Strip("_NormalMapCaustics1", "Caustics are disabled");
                c.Strip("_NormalMapFlipbookCaustics", "Caustics are disabled");
            }

            if (c.Off("_SCREENSPACE_REFLECTIONS_ON", c.Int("_SSR") == 0))
                c.Strip("_NoiseTexSSR", "SSR is disabled");

            if (c.Is("_FlowToggle", 0)) {
                c.Strip("_BlendNoise", "Flow is disabled");
                if (c.Is("_VisualizeFlowmap", 0))
                    c.Strip("_FlowMap", "Flow is disabled");
            }
            else if (c.Is("_BlendNoiseSource", 0))
                c.Strip("_BlendNoise", "Blend noise source is Flowmap Alpha");

            if (c.Off("_VERT_FLIPBOOK_ON", c.Int("_VertOffsetFlipbookToggle") == 0))
                c.Strip("_VertOffsetFlipbook", "Wave flipbook is disabled");
            if (c.ZeroFloat("_VertexOffsetMaskStrength"))
                c.Strip("_VertexOffsetMask", "Wave mask strength is zero");

            // Foam
            if (c.Is("_FoamToggle", 0)) {
                c.Strip("_FoamTex", "Foam is disabled");
                c.Strip("_FoamTex2", "Foam is disabled");
                c.Strip("_FoamNoiseTex", "Foam is disabled");
                c.Strip("_FoamMap", "Foam is disabled");
            }
            else if (c.Is("_PlacedFoamToggle", 0)) {
                c.Strip("_FoamMap", "Placed foam is disabled");
            }
            else if (c.Is("_FoamMode", 1)) {
                c.Strip("_FoamMap", "Placed foam source is Vertex Color");
            }

            if (c.Is("_RainToggle", 0))
                c.Strip("_RippleMask", "Rain is disabled");

            if (c.Is("_EmissionToggle", 0))
                c.Strip("_EmissionMap", "Emission is disabled");

            StripAreaLit(c, "_AreaLitMask");
            StripLTCGI(c);

            // Mochie Pro's shoreline, decals and FFT waves, stripped ones keep their baked maps and Custom Render Textures out of the build
            if (c.mat.HasProperty("_WaterShoreInfo") && c.mat.GetVector("_WaterShoreInfo").x == 0) {
                foreach (string property in WaterShoreTextures)
                    c.Strip(property, "Shoreline is disabled");
            }
            if (c.Off("_DECALS_ON", c.Int("_DecalsToggle") == 0)) {
                foreach (string property in WaterDecalTextures)
                    c.Strip(property, "Decals are disabled");
            }
            if (c.Off("_FFT_ON", c.Int("_FFTToggle") == 0)) {
                foreach (string property in WaterFFTTextures)
                    c.Strip(property, "FFT Waves are disabled");
            }
        }

        private static void EvaluateUnderwaterShader(RuleContext c) {
            foreach (string name in c.mat.GetTexturePropertyNames())
                c.Strip(name, "Old Underwater materials draw nothing, the water's Underwater tab replaces them");
        }
        #endregion

        #region ScreenFX Shader Rules
        private static void EvaluateScreenFXShader(RuleContext c) {
            // Most Screen FX features are runtime branches, so every toggle is also checked for animation
            if (c.Is("_ShakeToggle", 0) || c.IsNot("_ShakeModel", 2))
                c.Strip("_ShakeNoiseTex", "Shake mode is not Noise");

            if (!c.Kw("_DISTORTION_ON") && !c.Kw("_DISTORTION_WORLD_ON") && c.Int("_DistortionToggle") == 0)
                c.Strip("_NormalMap", "Distortion is disabled");

            if (!MGUI.IsProVersion(c.mat)) {
                foreach (string property in ScreenFXProOnlyTextures)
                    c.Strip(property, "Only Screen FX Pro has outlines, screenspace textures and triplanar effects");
                return;
            }

            if (c.Is("_SSTToggle", 0))
                c.Strip("_ScreenTex", "Screenspace texture is disabled");

            if (c.Is("_TriplanarToggle", 0)) {
                c.Strip("_TPTexture", "Triplanar effect is disabled");
                c.Strip("_TPNoiseTex", "Triplanar effect is disabled");
            }

            if (c.Is("_OutlineToggle", 0)) {
                c.Strip("_OutlineCube", "Outlines are disabled");
                c.Strip("_OutlineCubeAlt", "Outlines are disabled");
                c.Strip("_OutlineBackgroundCube", "Outlines are disabled");
                c.Strip("_OutlineTex", "Outlines are disabled");
                c.Strip("_OutlineTexAlt", "Outlines are disabled");
            }
            else {
                if (c.Is("_OutlineCubeToggle", 0)) {
                    c.Strip("_OutlineCube", "Outline mode is Texture");
                    c.Strip("_OutlineCubeAlt", "Outline mode is Texture");
                    c.Strip("_OutlineBackgroundCube", "Outline mode is Texture");
                }
                else if (c.Is("_OutlineCubeToggle", 1)) {
                    c.Strip("_OutlineTex", "Outline mode is Cubemap");
                    c.Strip("_OutlineTexAlt", "Outline mode is Cubemap");
                }
                if (c.Is("_OutlineAltEnable", 0)) {
                    c.Strip("_OutlineCubeAlt", "Alternate outline is disabled");
                    c.Strip("_OutlineTexAlt", "Alternate outline is disabled");
                }
            }
        }
        #endregion

        #region Particle Shader Rules
        private static void EvaluateParticleShader(RuleContext c) {
            bool isPro = MGUI.IsProVersion(c.mat);

            // _SecondTex is never stripped, layering turns on whenever it's assigned

            if (c.Off("_ALPHA_MASK_ON", c.Int("_AlphaSource") != 1))
                c.Strip("_AlphaMask", "Alpha source is Base Color");

            int lightingToggle = c.Int("_LightingToggle");
            int workflow = c.Int("_Workflow");
            // Simple shading has its own keyword and reads none of the lighting textures
            bool lightingOff = c.Off("_LIGHTING_ON", lightingToggle != 1);
            bool simpleOff = c.Off("_LIGHTING_SIMPLE_ON", lightingToggle != 2);
            if (lightingOff) {
                string reason = lightingToggle == 2 ? "Shading is Simple" : "Lighting is disabled";
                c.Strip("_NormalMapLighting", reason);
                c.Strip("_MetallicMap", reason);
                c.Strip("_RoughnessMap", reason);
                c.Strip("_OcclusionMap", reason);
                c.Strip("_PackedMap", reason);
                c.Strip("_DFG", reason);
            }
            else {
                if (c.On("_WORKFLOW_PACKED_ON", workflow == 1)) {
                    c.Strip("_MetallicMap", "Workflow is Packed");
                    c.Strip("_RoughnessMap", "Workflow is Packed");
                    c.Strip("_OcclusionMap", "Workflow is Packed");
                }
                if (c.Off("_WORKFLOW_PACKED_ON", workflow != 1))
                    c.Strip("_PackedMap", "Workflow is Separate");
                if (c.Off("_FILAMENT_ON", c.Int("_ShadingModel") != 1))
                    c.Strip("_DFG", "Shading model is not Google Filament");
            }

            // Emission is only compiled with lighting
            if (c.Off("_EMISSION_ON", c.Int("_Emission") == 0) || (lightingOff && simpleOff))
                c.Strip("_EmissionMap", "Emission is disabled");
            else if (c.BlackColor("_EmissionColor"))
                c.Strip("_EmissionMap", "Emission colour is black");

            if (c.Off("_DISTORTION_ON", c.Int("_Distortion") == 0))
                c.Strip("_NormalMap", "Distortion is disabled");

            if (!isPro)
                c.Strip("_DissolveNoise", "Dissolve only exists on Particles Pro");
            else if (c.Off("_DISSOLVE_ON", c.Int("_Dissolve") == 0))
                c.Strip("_DissolveNoise", "Dissolve is disabled");

            if (!isPro)
                c.Strip("_RimTex", "Rim light only exists on Particles Pro");
            else if (c.Off("_RIMLIGHT_ON", c.Int("_RimLight") == 0))
                c.Strip("_RimTex", "Rim light is disabled");
        }
        #endregion

        #region LED Shader Rules
        private static void EvaluateLEDShader(RuleContext c) {
            int flipbookMode = c.Int("_FlipbookMode");
            if (c.Off("_FLIPBOOK_MODE", flipbookMode == 0))
                c.Strip("_Flipbook", "Flipbook mode is disabled");
            if (c.On("_FLIPBOOK_MODE", flipbookMode == 1))
                c.Strip("_MainTex", "Flipbook mode is enabled (static texture unused)");

            // Filament LUT (runtime branch)
            if (c.IsNot("_ShadingModel", 1))
                c.Strip("_DFG", "Shading model is not Google Filament");
        }
        #endregion

        #region Shared Rules
        internal static void StripAreaLit(RuleContext c, string maskProperty) {
            if (!c.Off("_AREALIT_ON", c.Int("_AreaLitToggle") == 0)) return;
            c.Strip(maskProperty, "AreaLit is disabled");
            foreach (string property in AreaLitTextures)
                c.Strip(property, "AreaLit is disabled");
        }

        internal static void StripLTCGI(RuleContext c) {
            if (!c.Off("LTCGI", c.Int("_LTCGI") == 0)) return;
            c.Strip("_LTCGI_mat", "LTCGI is disabled");
            c.Strip("_LTCGI_amp", "LTCGI is disabled");
        }

        internal static void StripBakeryRNM(RuleContext c) {
            if (!c.Off("BAKERY_RNM", c.Int("_BakeryMode") != 2)) return;
            c.Strip("_RNM0", "Bakery mode is not RNM");
            c.Strip("_RNM1", "Bakery mode is not RNM");
            c.Strip("_RNM2", "Bakery mode is not RNM");
        }
        #endregion

        #region Rule Context
        internal sealed class RuleContext {
            public readonly Material mat;
            public readonly List<UnusedTextureInfo> results = new List<UnusedTextureInfo>();
            readonly HashSet<string> animProps;
            readonly bool allowValueRules;
            readonly HashSet<string> added = new HashSet<string>(StringComparer.Ordinal);

            public RuleContext(Material mat, HashSet<string> animProps, bool allowValueRules) {
                this.mat = mat;
                this.animProps = animProps;
                this.allowValueRules = allowValueRules;
            }

            /// <summary>Adds the texture if it's assigned, not animated and not already listed.</summary>
            public void Strip(string property, string reason) {
                if (added.Contains(property) || IsAnimated(property) || !HasTextureSlot(property)) return;
                Texture tex = mat.GetTexture(property);
                if (tex == null) return;
                added.Add(property);
                results.Add(new UnusedTextureInfo(property, tex, reason, BuildOnlyProperties.Contains(property)));
            }

            public bool Kw(string keyword) => mat.IsKeywordEnabled(keyword);

            /// <summary>A keyword-gated feature is off only when the keyword is disabled and the property agrees.</summary>
            public bool Off(string keyword, bool propertySaysOff) => propertySaysOff && !mat.IsKeywordEnabled(keyword);

            /// <summary>A keyword-gated feature is on only when the keyword is enabled and the property agrees.</summary>
            public bool On(string keyword, bool propertySaysOn) => propertySaysOn && mat.IsKeywordEnabled(keyword);

            public bool EmissiveIsBlack => (mat.globalIlluminationFlags & MaterialGlobalIlluminationFlags.EmissiveIsBlack) != 0;

            public int Int(string property, int defaultValue = 0) => mat.HasProperty(property) ? mat.GetInt(property) : defaultValue;

            public bool HasTex(string property) => mat.HasProperty(property) && mat.GetTexture(property) != null;

            /// <summary>Runtime branch check: the property exists, equals the value and isn't animated.</summary>
            public bool Is(string property, int value) => mat.HasProperty(property) && mat.GetInt(property) == value && !IsAnimated(property);

            /// <summary>Runtime branch check: the property exists, differs from the value and isn't animated.</summary>
            public bool IsNot(string property, int value) => mat.HasProperty(property) && mat.GetInt(property) != value && !IsAnimated(property);

            public bool IsAnimated(params string[] properties) {
                if (animProps == null || animProps.Count == 0) return false;
                foreach (string property in properties) {
                    if (animProps.Contains(property)) return true;
                }
                return false;
            }

            // Value rules only run when enabled, since scripts can change these at runtime
            public bool ZeroFloat(string property) => ValueRule(property) && mat.GetFloat(property) == 0f;

            public bool ZeroVector3(string property) {
                if (!ValueRule(property)) return false;
                Vector4 v = mat.GetVector(property);
                return v.x == 0f && v.y == 0f && v.z == 0f;
            }

            /// <summary>Compares RGB only, since the shaders multiply by the colour's RGB.</summary>
            public bool BlackColor(string property) {
                if (!ValueRule(property)) return false;
                Color col = mat.GetColor(property);
                return col.r == 0f && col.g == 0f && col.b == 0f;
            }

            public bool ZeroAlpha(string property) => ValueRule(property) && mat.GetColor(property).a == 0f;

            public bool ClearColor(string property) {
                if (!ValueRule(property)) return false;
                Color col = mat.GetColor(property);
                return col.r == 0f && col.g == 0f && col.b == 0f && col.a == 0f;
            }

            bool ValueRule(string property) => allowValueRules && mat.HasProperty(property) && !IsAnimated(property);

            HashSet<string> savedTextures;

            bool HasTextureSlot(string property) {
                if (mat.HasProperty(property)) return true;
                savedTextures ??= new HashSet<string>(mat.GetTexturePropertyNames(), StringComparer.Ordinal);
                return savedTextures.Contains(property);
            }
        }
        #endregion
    }
}
