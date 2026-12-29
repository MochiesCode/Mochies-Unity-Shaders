using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using UnityEditor;
using UnityEngine;

namespace Mochie.ShaderUpgrader
{
    public static class MochieShaderMaterialAutoUpgrade
    {
        // Keep shader names as inline new[] { } arrays, the release's migration check reads them. A shipped beta's steps never change
        public static IReadOnlyList<ShaderUpgradeInfo> ShaderUpgrades => _shaderUpgrades;

        // Not readonly on purpose, tests swap in their own steps
        static ShaderUpgradeInfo[] _shaderUpgrades = BuildShaderUpgrades();
        static UpgradeMap _upgradeMap;

        static ShaderUpgradeInfo[] BuildShaderUpgrades()
        {
            // Standard Lite was removed in 2.0, its materials move to Standard
            var liteToStandard = new VersionStep("2.0-beta.7",
                new CustomAction(context => {
                    context.Material.SetFloat("_SSRToggle", 0);
                    context.Material.SetShaderPassEnabled("GrabPass", false);
                    context.Material.SetFloat("_Subsurface", 0);
                    context.Material.SetFloat("_VertexManipulationToggle", 0);
                    context.Material.SetFloat("_DetailWorkflow", 0);
                    context.Material.SetTexture("_DetailMetallicMap", null);
                    context.Material.SetTexture("_DetailRoughnessMap", null);
                    context.Material.SetTexture("_DetailOcclusionMap", null);
                    context.Material.SetFloat("_DetailSampleMode", context.GetInt("_PrimarySampleMode"));
                })).Upgrade;

            var upgrades = new List<ShaderUpgradeInfo>
            {
                new ChangeShaderUpgradeInfo("Mochie/Standard", "cddaa3a02eb956746b502b80b76e92bc", "61dfaeeda7ef44742b40324ecd77f87c", new MochieMaterialUpgrade_V0_To_V1()),
                new ChangeShaderUpgradeInfo("Mochie/Standard", "f927f4173320600459911ac97d99d0a2", "61dfaeeda7ef44742b40324ecd77f87c", new MochieMaterialUpgrade_V0_To_V1(), liteToStandard),
                new ChangeShaderUpgradeInfo("Mochie/Standard", "cc6f91d2b31e3e4408db75c7c6a5f034", "61dfaeeda7ef44742b40324ecd77f87c", liteToStandard),

                // Standard Lite stays listed since shipped betas' steps can't change
                new VersionedShaderUpgradeInfo(new[] { "Mochie/Standard", "Mochie/Standard Lite", "Mochie/Standard Mobile" },
                    new VersionStep("2.0-beta.1",
                        // Specular Color is only the color now, maps get Specular Tint
                        new CustomAction(context => {
                            Color specColor = context.GetColorOrVector("_SpecCol", Color.white);
                            bool hasSpecMap = context.GetTexture("_SpecGlossMap").texture != null;
                            bool usesColor = context.GetInt("_PrimaryWorkflow") == 2 && !hasSpecMap;
                            if (hasSpecMap)
                                context.Material.SetColor("_SpecTint", specColor);
                            if (!usesColor && specColor == Color.white)
                                context.Material.SetColor("_SpecCol", new Color(0.2f, 0.2f, 0.2f, 1f));
                            else if (context.IsVariant)
                                context.Material.SetColor("_SpecCol", specColor);
                        }),
                        // Clear the roughness map old upgrades left in _SpecGlossMap
                        new CustomAction(context => {
                            Texture specMap = context.GetTexture("_SpecGlossMap").texture;
                            if (context.GetInt("_PrimaryWorkflow") != 2 && specMap != null && specMap == context.GetTexture("_RoughnessMap").texture)
                                context.Material.SetTexture("_SpecGlossMap", null);
                        }),
                        // Subsurface scattering got diffuse transmission and Directionality
                        new CustomAction(context => {
                            if (context.GetInt("_Subsurface") != 1)
                                return;
                            context.Material.SetFloat("_ScatterDirectionality", 1);
                            if (!context.IsVariant && !context.WasSaved("_WrappingFactor"))
                                context.Material.SetFloat("_WrappingFactor", 0.01f);
                            if (!context.IsVariant && !context.WasSaved("_ScatterAmbient"))
                                context.Material.SetFloat("_ScatterAmbient", 0f);
                        }),
                        // Light Volumes off by default
                        KeepLightVolumesOn()),
                    // Rain's Mode dropdown moved into the tab
                    new VersionStep("2.0-beta.15",
                        HeaderDropdownToToggle("_RainMode", "_RainToggle", "_RainMode")),
                    // Emission map has its own uvs, Filament uses the Specular Occlusion toggle
                    new VersionStep("2.0-beta.16",
                        new CopyFloatPropertyValueAction("_UVMainSet", "_UVEmissionSet"),
                        new CopyFloatPropertyValueAction("_UVMainSwizzle", "_UVEmissionSwizzle"),
                        new CopyVectorPropertyValueAction("_UVMainScroll", "_UVEmissionScroll"),
                        new CopyFloatPropertyValueAction("_UVMainRotation", "_UVEmissionRotation"),
                        new CopyTexturePropertyValueAction("_MainTex", "_EmissionMap", copyTexture: false),
                        SharedSpecularOcclusion("_IndirectSpecularOcclusionStrength", "_RealtimeSpecularOcclusionStrength")),
                    // Rain's texture sheet and droplet mask come off materials without rain droplets
                    new VersionStep("2.0.3",
                        new CustomAction(context => StandardEditor.SetRainTextures(context.Material)))),

                new VersionedShaderUpgradeInfo(new[] { "Mochie/Glass", "Mochie/Glass (Two Pass)" },
                    // Blur Quality became Blur Samples
                    new VersionStep("2.0-beta.1",
                        new MapFloatPropertyValueAction("_BlurQuality", "_BlurSamples", new Dictionary<int, float> { { 0, 16 }, { 1, 22 }, { 2, 43 }, { 3, 64 } }),
                        new DisableKeywordsAction("_BLURQUALITY_LOW", "_BLURQUALITY_MED", "_BLURQUALITY_HIGH", "_BLURQUALITY_ULTRA"),
                        // Light Volumes off by default
                        KeepLightVolumesOn()),
                    // Bicubic Lightmap Sampling never turned on, on by default now
                    new VersionStep("2.0-beta.7",
                        new ConditionalAction(context => context.GetInt("_BicubicSampling", 1) == 1, new EnableKeywordsAction("_BICUBIC_SAMPLING_ON"))),
                    // Rain's Mode dropdown moved into the tab
                    new VersionStep("2.0-beta.15",
                        HeaderDropdownToToggle("_RainMode", "_RainToggle", "_RainMode")),
                    // Rain's texture sheet and droplet mask come off materials without rain droplets
                    new VersionStep("2.0.3",
                        new CustomAction(context => GlassEditor.SetRainTextures(context.Material)))),

                new VersionedShaderUpgradeInfo(new[] { "Mochie/Underwater", "Mochie/Underwater Pro" },
                    // High Quality blur became the Samples slider
                    new VersionStep("2.0-beta.1",
                        new MapFloatPropertyValueAction("_HQBlur", "_BlurSamples", new Dictionary<int, float> { { 1, 64 } }),
                        new DisableKeywordsAction("HIGH_QUALITY_BLUR"),
                        RenderQueueToOffset(context => context.Material.shader.renderQueue)),
                    // Fog Tint and god rays Color became Depth Tint
                    new VersionStep("2.0-beta.14",
                        FogColorToDepthTint("_FogTint", null, "_GodRaysColor"),
                        // Fog Radius and Fade became Distance
                        new CustomAction(context => context.Material.SetFloat("_FogDistance",
                            Mathf.Max(context.GetFloat("_FogRadius", 3f) - context.GetFloat("_FogFade", 5f) * 0.5f, 0.05f)))),
                    // Underwater Pro's copy of the shoreline flow map goes
                    new VersionStep("2.0-beta.18",
                        new CustomAction(context => WaterEditor.RestoreShorelineFlowMap(context.Material))),
                    // Depth of Field toggle gone, materials that had it off get a Vision Radius of 0
                    new VersionStep("2.0-beta.33",
                        new CustomAction(context => {
                            if (context.GetInt("_DepthToggle", 1) != 0)
                                return;
                            context.Material.SetFloat("_Radius", 0);
                            context.Material.SetFloat("_Fade", 0.01f);
                            context.Material.SetFloat("_BlurDepthAware", 0);
                        }),
                        // Depth of Field is off by default now, older materials included
                        new CustomAction(context => {
                            context.Material.SetFloat("_DoFToggle", 0);
                            UnderwaterEditor.ApplyMaterialSettings(context.Material);
                        })),
                    // Absorption is in the free shader too and on by default; the free inspector never showed its toggle
                    new VersionStep("2.0-beta.37",
                        new CustomAction(context => {
                            if (!context.IsVariant && context.Material.shader.name == "Mochie/Underwater")
                                context.Material.SetFloat("_AbsorptionToggle", 1);
                            UnderwaterEditor.ApplyMaterialSettings(context.Material);
                        })),
                    // God rays Samples defaults to 12
                    new VersionStep("2.0-beta.38",
                        new TransformFloatPropertyValueAction("_GodRaysSamples", "_GodRaysSamples", samples => samples == 16 ? 12 : samples))),

                new VersionedShaderUpgradeInfo(new[] { "Mochie/Water", "Mochie/Water Pro" },
                    // Only Opaque casts shadows
                    new VersionStep("2.0-beta.1",
                        new CustomAction(context => context.Material.SetShaderPassEnabled("ShadowCaster", context.GetInt("_TransparencyMode") == 0)),
                        // Depth foam got its own Edge Foam toggle
                        new CustomAction(context => context.Material.SetInt("_EdgeFoamToggle", context.GetInt("_FoamToggle", 1) == 1 && context.GetInt("_FoamMode") == 0 ? 1 : 0)),
                        new CopyFloatPropertyValueAction("_FoamNoiseTexStrength", "_FoamNoiseTexPlacedStrength"),
                        // Snell's window on by default for the underside
                        new CustomAction(context => {
                            if (!context.IsVariant && !context.WasSaved("_SnellsWindow"))
                                context.Material.SetFloat("_SnellsWindow", 0);
                        }),
                        // Light Volumes off by default
                        KeepLightVolumesOn()),
                    // Absorption on by default
                    new VersionStep("2.0-beta.14",
                        new CustomAction(context => {
                            if (!context.IsVariant && !context.WasSaved("_AbsorptionToggle"))
                                context.Material.SetFloat("_AbsorptionToggle", 1);
                        }),
                        // Refraction follows the real bend, Distortion Strength scales it
                        new TransformFloatPropertyValueAction("_DistortionStrength", "_DistortionStrength", strength => strength == 0 ? 0 : 2),
                        // Depth Fog's colors became Depth Tint
                        FogColorToDepthTint("_FogTint", "_FogBrightness", "_GodRaysColor"),
                        // Depth Fog's Power became Distance
                        new CustomAction(context => {
                            float power = context.GetFloat("_FogPower", 10f);
                            float distance = 20f * (1f - Mathf.Pow(0.5f, 2f / Mathf.Max(power * power, 0.01f)));
                            context.Material.SetFloat("_FogDistance", power == 10f ? 0.5f : distance);
                        })),
                    // Foam's toggle turns all foam on and off, placed foam got its own toggle
                    new VersionStep("2.0-beta.15",
                        new CustomAction(context => {
                            int placedMode = context.GetInt("_FoamMode", 0);
                            bool edgeFoamShown = context.GetInt("_EdgeFoamToggle", 1) == 1 && context.GetInt("_TransparencyMode", 2) == 2 && context.GetInt("_DepthEffects", 1) == 1;
                            bool edgeFoamOnly = context.GetInt("_FoamToggle", 1) == 0 && edgeFoamShown;
                            context.Material.SetFloat("_FoamMode", placedMode == 2 ? 1 : 0);
                            context.Material.SetFloat("_PlacedFoamToggle", placedMode != 0 && !edgeFoamOnly ? 1 : 0);
                            if (edgeFoamOnly){
                                context.Material.SetFloat("_FoamToggle", 1);
                                context.Material.SetFloat("_CrestFoamToggle", 0);
                            }
                        }),
                        // Waves and Caustics dropdowns moved into their tabs
                        HeaderDropdownToToggle("_VertOffsetMode", "_VertOffsetToggle", "_VertOffsetMode"),
                        HeaderDropdownToToggle("_CausticsToggle", "_CausticsToggle", "_CausticsMode")),
                    // Outer foam on by default, Filament uses the Specular Occlusion toggle
                    new VersionStep("2.0-beta.16",
                        new CustomAction(context => {
                            if (!context.IsVariant && !context.WasSaved("_FoamTex2"))
                                context.Material.SetTexture("_FoamTex2", AssetDatabase.LoadAssetAtPath<Texture>(AssetDatabase.GUIDToAssetPath("75c161495a7f6654db12a3cd484dab16")));
                        }),
                        SharedSpecularOcclusion("_IndirectSpecularOcclusionStrength", "_RealtimeSpecularOcclusionStrength"))),

                // Water's steps from beta 18 on, including Water Pro's tessellated copy
                new VersionedShaderUpgradeInfo(new[] { "Mochie/Water", "Mochie/Water Pro", "Hidden/Mochie/Water Pro (Tessellated)" },
                    // Water Pro's tessellation moved to a tessellated copy
                    new VersionStep("2.0-beta.18",
                        new ConditionalAction(context => context.Material.shader.name == "Mochie/Water Pro" && context.GetInt("_TessellationToggle", 1) == 1 && context.GetInt("_VertOffsetToggle") == 1,
                            new ChangeShaderAction("Hidden/Mochie/Water Pro (Tessellated)")),
                        new DisableKeywordsAction("_TESSELLATION_OFF"),
                        new CustomAction(context => WaterEditor.RestoreShorelineFlowMap(context.Material))),
                    // Drying Time defaults to 30 seconds
                    new VersionStep("2.0-beta.21",
                        new TransformFloatPropertyValueAction("_WetnessDryingTime", "_WetnessDryingTime", time => time == 10 ? 30 : time)),
                    // Surfaces dry over Drying Time, which defaults to 7 seconds
                    new VersionStep("2.0-beta.23",
                        new TransformFloatPropertyValueAction("_WetnessDryingTime", "_WetnessDryingTime", time => time == 30 ? 7 : time)),
                    // Bent Refraction on by default
                    new VersionStep("2.0-beta.30",
                        new CustomAction(context => {
                            if (!context.IsVariant && !context.WasSaved("_BentRefraction"))
                                context.Material.SetFloat("_BentRefraction", 1);
                        })),
                    // Older materials keep their waves without FFT
                    new VersionStep("2.0-beta.31",
                        new CustomAction(context => {
                            if (!context.IsVariant && context.Material.HasProperty("_FFTToggle") && !context.WasSaved("_FFTToggle"))
                                context.Material.SetFloat("_FFTToggle", 0);
                        })),
                    // Absorption is in the free shader too; the keyword setup after the upgrade drops it again without Depth Effects or Grabpass
                    new VersionStep("2.0-beta.37",
                        new ConditionalAction(context => context.GetInt("_AbsorptionToggle", 1) == 1, new EnableKeywordsAction("_ABSORPTION_ON"))),
                    // The waterline and Depth of Field passes only run with Underwater on
                    new VersionStep("2.0-beta.38",
                        new CustomAction(context => WaterUnderwater.UpdateKeywords(context.Material)))),

                // Water's steps from 2.0-beta.39 on go here: the shipped registrations above can't change, and Water Mobile has to be in it,
                // since materials sit on it while the build target is mobile. Listing it also keeps it out of the clip ambiguity check
                new VersionedShaderUpgradeInfo(new[] { "Mochie/Water", "Mochie/Water Pro", "Hidden/Mochie/Water Pro (Tessellated)", "Mochie/Water Mobile" },
                    // Underwater's Fog and Caustics toggles merged into the water's own, which stay on if either was
                    new VersionStep("2.0-beta.39",
                        new CustomAction(context => {
                            if (context.GetInt("_UnderwaterToggle") != 1)
                                return;
                            foreach (var (water, underwater) in new[] { ("_FogToggle", "_UnderwaterFogToggle"), ("_CausticsToggle", "_UnderwaterCausticsToggle") }){
                                if (context.GetInt(underwater, 1) == 1 && context.GetInt(water, 1) == 0)
                                    context.Material.SetFloat(water, 1);
                            }
                        }),
                        new DisableKeywordsAction("FOG_ENABLED", "CAUSTICS_ENABLED"),
                        // Reflections and Specular Highlights got header toggles, with their dropdowns inside as Source
                        HeaderDropdownToToggle("_Reflections", "_ReflectionsToggle", "_Reflections"),
                        HeaderDropdownToToggle("_Specular", "_SpecularToggle", "_Specular")),
                    // The water was rebuilt. Settings that kept their names carry over, these are the ones that changed. A variant only
                    // converts what it saved itself, and takes the rest from its converted parent
                    new VersionStep("2.0-beta.40",
                        new CustomAction(context => {
                            // Materials made on the rebuilt water already have its settings
                            if (context.WasSaved("_DepthEffectsToggle"))
                                return;
                            Material mat = context.Material;
                            bool Apply(params string[] names) => !context.IsVariant || names.Any(context.WasSaved);
                            int OldInt(string name, int oldDefault) => context.WasSaved(name) ? context.GetInt(name, oldDefault) : oldDefault;
                            float OldFloat(string name, float oldDefault) => context.WasSaved(name) ? context.GetFloat(name, oldDefault) : oldDefault;
                            if (Apply("_DepthEffects"))
                                mat.SetFloat("_DepthEffectsToggle", OldInt("_DepthEffects", 1));
                            // Premultiplied is gone, its materials take the grab pass
                            if (Apply("_TransparencyMode") && OldInt("_TransparencyMode", 2) == 1)
                                mat.SetFloat("_TransparencyMode", 2);
                            // Gerstner waves stay, Flipbook became a toggle of its own, and Noise Texture and Voronoi are gone
                            if (Apply("_VertOffsetToggle", "_VertOffsetMode", "_FFTToggle")){
                                bool waves = OldInt("_VertOffsetToggle", 0) == 1;
                                int mode = OldInt("_VertOffsetMode", 1);
                                bool gerstner = waves && mode == 1, flipbook = waves && mode == 3;
                                mat.SetFloat("_VertOffsetToggle", gerstner || flipbook ? 1 : 0);
                                mat.SetFloat("_VertOffsetFlipbookToggle", flipbook ? 1 : 0);
                                mat.SetFloat("_FFTToggle", gerstner && OldInt("_FFTToggle", 1) == 1 ? 1 : 0);
                                if (flipbook){
                                    for (int i = 0; i < 4; i++)
                                        mat.SetFloat("_WaveToggle" + i, 0);
                                }
                            }
                            // The second normal map's toggle is gone, its Strength turns it off
                            if (Apply("_Normal1Toggle") && OldInt("_Normal1Toggle", 1) == 0)
                                mat.SetFloat("_NormalStr1", 0);
                            // Specular Highlights' Manual source became Light Direction Override
                            if (Apply("_SpecularToggle", "_Specular"))
                                mat.SetFloat("_LightDirToggle", OldInt("_SpecularToggle", 1) == 1 && OldInt("_Specular", 0) == 1 ? 1 : 0);
                            // Changed defaults: Flow was on, Crest Foam off, Subsurface's Threshold 1 and Foam Normals' Strength 6 on its old scale
                            if (Apply("_FlowToggle"))
                                mat.SetFloat("_FlowToggle", OldInt("_FlowToggle", 1));
                            if (Apply("_CrestFoamToggle"))
                                mat.SetFloat("_CrestFoamToggle", OldInt("_CrestFoamToggle", 0));
                            if (Apply("_SubsurfaceThreshold"))
                                mat.SetFloat("_SubsurfaceThreshold", OldFloat("_SubsurfaceThreshold", 1));
                            if (Apply("_FoamNormalStrength"))
                                mat.SetFloat("_FoamNormalStrength", OldFloat("_FoamNormalStrength", 6) / 6);
                        })),
                    // Materials from before 2.0-beta.15 never saved the waves toggle, so the step above turned their waves off. The
                    // 2.0-beta.15 step left their dropdown's mode, Gerstner 1 and Flipbook 3
                    new VersionStep("2.0-beta.43",
                        new CustomAction(context => {
                            if (context.WasSaved("_DepthEffectsToggle") || context.WasSaved("_VertOffsetToggle") || !context.WasSaved("_VertOffsetMode"))
                                return;
                            int mode = context.GetInt("_VertOffsetMode", 0);
                            if (mode != 1 && mode != 3)
                                return;
                            Material mat = context.Material;
                            mat.SetFloat("_VertOffsetToggle", 1);
                            mat.SetFloat("_VertOffsetFlipbookToggle", mode == 3 ? 1 : 0);
                            if (mode == 3){
                                for (int i = 0; i < 4; i++)
                                    mat.SetFloat("_WaveToggle" + i, 0);
                            }
                        }),
                        // Refraction from before 2.0-beta.14 got that step's Strength 2, the old default. 1 is real water's bend, the default now
                        new CustomAction(context => {
                            if (context.WasSaved("_DepthEffectsToggle") || context.WasSaved("_FogDistance") || (context.IsVariant && !context.WasSaved("_DistortionStrength")))
                                return;
                            if (context.Material.GetFloat("_DistortionStrength") == 2)
                                context.Material.SetFloat("_DistortionStrength", 1);
                        }),
                        // 1.x's Water (Tessellated) never saved a Tessellation toggle, and the 2.0-beta.18 step reads Water Pro's default,
                        // which is off now. With it back on, the water's setup after the upgrade moves the waves to the tessellated copy
                        new ConditionalAction(context => context.Material.shader.name == "Mochie/Water Pro" && !context.WasSaved("_DepthEffectsToggle")
                            && !context.WasSaved("_TessellationToggle") && context.WasSaved("_TessMax") && context.Material.GetFloat("_VertOffsetToggle") == 1,
                            new CustomAction(context => context.Material.SetFloat("_TessellationToggle", 1))),
                        // Underwater is on by default now. Materials from before 2.0-beta.38 never saved its toggle, so they keep it off,
                        // and get back the Fog and Caustics toggles that the 2.0-beta.39 step turned on after it read the new default
                        new CustomAction(context => {
                            if (context.IsVariant || context.WasSaved("_UnderwaterToggle"))
                                return;
                            context.Material.SetFloat("_UnderwaterToggle", 0);
                            foreach (string toggle in new[] { "_FogToggle", "_CausticsToggle" }){
                                if (context.TryGetSavedFloat(toggle, out float saved) && saved == 0)
                                    context.Material.SetFloat(toggle, 0);
                            }
                        }))),

                new VersionedShaderUpgradeInfo(new[] { "Mochie/Uber", "Mochie/Uber (Outline)", "Mochie/Uber Pro", "Mochie/Uber Pro (Outline)" },
                    // Parallax Samples went from 1-50 to 1-16
                    new VersionStep("2.0-beta.1",
                        new TransformFloatPropertyValueAction("_ParallaxSteps", "_ParallaxSteps", steps => Mathf.Min(steps, 16)),
                        // Base queue follows the blending mode
                        RenderQueueToOffset(context => {
                            int blendMode = context.GetInt("_BlendMode");
                            return blendMode == 0 ? 2000 : blendMode < 4 ? 2450 : 3000;
                        }),
                        // Near Clip got a keyword
                        new ConditionalAction(context => context.GetInt("_NearClipToggle") == 1, new EnableKeywordsAction("_NEARCLIP_ON")),
                        // Environment Rim tint was applied twice
                        new CustomAction(context => {
                            Color tint = context.GetColorOrVector("_ERimTint", Color.white);
                            bool linear = QualitySettings.activeColorSpace == ColorSpace.Linear;
                            Color shaderTint = linear ? tint.linear : tint;
                            Color squared = new Color(shaderTint.r * shaderTint.r, shaderTint.g * shaderTint.g, shaderTint.b * shaderTint.b, tint.a);
                            context.Material.SetColor("_ERimTint", linear ? squared.gamma : squared);
                        }),
                        // Subsurface scattering moved to Standard's model
                        new CustomAction(context => {
                            if (context.GetInt("_Subsurface") != 1)
                                return;
                            context.Material.SetFloat("_ScatterDirectionality", 1);
                            context.Material.SetFloat("_ScatterWrap", 0);
                            context.Material.SetFloat("_ScatterShadow", 0);
                            if (!context.IsVariant && !context.WasSaved("_ScatterAmbient"))
                                context.Material.SetFloat("_ScatterAmbient", 0f);
                        }),
                        // SSR settings became the world shaders' Steps
                        new CustomAction(context => {
                            int maxSteps = context.GetInt("_MaxSteps", 50);
                            if (maxSteps != 50)
                                context.Material.SetFloat("_SSRSteps", Mathf.Clamp(maxSteps, 4, 64));
                        })),
                    // Noise distance fade spans the whole range
                    new VersionStep("2.0-beta.8",
                        new CustomAction(context => {
                            if (context.GetInt("_DistanceFadeToggle") == 2)
                                context.Material.SetFloat("_DistanceFadeMax", (context.GetFloat("_DistanceFadeMin", 2) + context.GetFloat("_DistanceFadeMax", 4)) * 0.5f);
                        }),
                        // Outline's refraction dissolve mask defaults to white
                        new CustomAction(context => {
                            if (context.Material.shader.name == "Mochie/Uber Pro (Outline)" && context.GetTexture("_RefractionDissolveMask").texture == null)
                                context.Material.SetFloat("_RefractionDissolveMaskStr", 1);
                        }),
                        // Matcap blend mask defaulted to "White", which Unity doesn't know
                        new CustomAction(context => {
                            if (context.Material.shader.name != "Mochie/Uber Pro" || context.GetInt("_MaskingMode") != 1 || context.GetTexture("_MatcapBlendMask").texture != null)
                                return;
                            float gray = QualitySettings.activeColorSpace == ColorSpace.Linear ? 0.2158f : 0.502f;
                            context.Material.SetFloat("_MatcapStr1", context.GetFloat("_MatcapStr1", 1) * gray);
                        })),
                    // Header dropdowns moved into their tabs
                    new VersionStep("2.0-beta.15",
                        HeaderDropdownToToggle("_MaskingMode", "_MaskingToggle", "_MaskingMode"),
                        HeaderDropdownToToggle("_ShadowMode", "_ShadowToggle", "_ShadowMode"),
                        HeaderDropdownToToggle("_Reflections", "_ReflectionsToggle", "_Reflections"),
                        HeaderDropdownToToggle("_Specular", "_SpecularToggle", "_Specular"),
                        HeaderDropdownToToggle("_DistortionStyle", "_DistortionToggle", "_DistortionStyle"),
                        HeaderDropdownToToggle("_DistanceFadeToggle", "_DistanceFadeToggle", "_DistanceFadeMode"),
                        HeaderDropdownToToggle("_DissolveStyle", "_DissolveToggle", "_DissolveStyle"))),

                // Uber's steps from beta 29 on, including Uber Pro's geometry copies
                new VersionedShaderUpgradeInfo(new[] { "Mochie/Uber", "Mochie/Uber (Outline)", "Mochie/Uber Pro", "Mochie/Uber Pro (Outline)", "Hidden/Mochie/Uber Pro (Geometry)", "Hidden/Mochie/Uber Pro (Outline) (Geometry)" },
                    // Uber Pro's geometry shader moved to a copy
                    new VersionStep("2.0-beta.29",
                        new ConditionalAction(context => context.Material.shader.name == "Mochie/Uber Pro" && UberEditor.UsesGeometryShader(context.Material),
                            new ChangeShaderAction("Hidden/Mochie/Uber Pro (Geometry)")),
                        new ConditionalAction(context => context.Material.shader.name == "Mochie/Uber Pro (Outline)" && UberEditor.UsesGeometryShader(context.Material),
                            new ChangeShaderAction("Hidden/Mochie/Uber Pro (Outline) (Geometry)")),
                        // Expansion and Rounding masks became one mask
                        new CustomAction(context => {
                            context.TryGetTexture("_VertexExpansionMask", out var expansion);
                            context.TryGetTexture("_VertexRoundingMask", out var rounding);
                            if (expansion.texture == null && rounding.texture == null)
                                return;
                            Color amount = context.GetColorOrVector("_VertexExpansion", Color.clear);
                            bool expanding = amount.r != 0 || amount.g != 0 || amount.b != 0;
                            bool useExpansion = expansion.texture != null && (rounding.texture == null || expanding || context.GetFloat("_VertexRounding", 0) == 0);
                            context.Material.SetTexture("_VertexManipMask", useExpansion ? expansion.texture : rounding.texture);
                        }),
                        // Pulse Speed is runs per second
                        new CustomAction(context => {
                            if (context.GetInt("_PulseToggle") != 1)
                                return;
                            int waveform = context.GetInt("_PulseWaveform");
                            float scale = waveform <= 1 ? 0.5f / Mathf.PI : waveform == 2 ? 0.1665f : 0.2f;
                            context.Material.SetFloat("_PulseSpeed", context.GetFloat("_PulseSpeed", 1) * scale);
                        })),
                    // Shadows' toggle holds the Toon Ramp and Realtime
                    new VersionStep("2.0-beta.33",
                        new CustomAction(context => {
                            if (context.GetInt("_ShadowToggle") != 1)
                                return;
                            bool openLit = context.GetInt("_LightingModel") == 1;
                            bool bakedOnly = context.GetInt("_ShadowConditions") == 2;
                            bool dirShadows = context.GetInt("_RTSelfShadow", 1) == 1 && (openLit || !bakedOnly);
                            context.Material.SetFloat("_RealtimeShadowToggle", 1);
                            context.Material.SetFloat("_DirShadowStr", dirShadows ? 1 : 0);
                            context.Material.SetFloat("_DirShadowToon", openLit ? 0 : 1);
                            context.Material.SetFloat("_PointShadowStr", bakedOnly ? 0 : 1);
                            context.Material.SetFloat("_SpotShadowStr", bakedOnly ? 0 : 1);
                        }),
                        // SSR runs over Cubemap reflections too now. It only ran with Environment reflections, so Cubemap materials that kept it
                        // on from before had none, and it's turned off on them
                        new CustomAction(context => {
                            if (context.GetInt("_Reflections") == 1 && context.GetInt("_SSR") == 1)
                                context.Material.SetFloat("_SSR", 0);
                        })),
                    // The Standard fallback was tagged as Sprite
                    new VersionStep("2.0-beta.38",
                        new CustomAction(context => {
                            if (context.GetInt("_VRCFallback", 1) == 4)
                                UberEditor.SetFallback(context.Material);
                        }))),

                new VersionedShaderUpgradeInfo(new[] { "Mochie/Screen FX", "Mochie/Screen FX Pro" },
                    new VersionStep("2.0-beta.1",
                        RenderQueueToOffset(context => context.Material.shader.renderQueue)),
                    // Smooth and Coarse shake sway again
                    new VersionStep("2.0-beta.7",
                        new CustomAction(context => {
                            int shakeModel = context.GetInt("_ShakeModel");
                            if (shakeModel != 1 && shakeModel != 2)
                                return;
                            float speed = (context.GetFloat("_ShakeSpeedX", 0.5234375f) + context.GetFloat("_ShakeSpeedY", 0.78125f)) * 0.5f;
                            context.Material.SetFloat("_ShakeModel", 3);
                            context.Material.SetFloat("_ShakeSpeedXY", Mathf.Clamp(speed * (shakeModel == 1 ? 2.2f : 1.7f), 0f, 10f));
                        })),
                    // Header dropdowns moved into their tabs
                    new VersionStep("2.0-beta.15",
                        HeaderDropdownToToggle("_ShakeModel", "_ShakeToggle", "_ShakeModel"),
                        HeaderDropdownToToggle("_DistortionModel", "_DistortionToggle", "_DistortionModel"),
                        HeaderDropdownToToggle("_BlurModel", "_BlurToggle", "_BlurModel"),
                        HeaderDropdownToToggle("_Zoom", "_ZoomToggle", "_Zoom"),
                        HeaderDropdownToToggle("_SST", "_SSTToggle", "_SST"),
                        HeaderDropdownToToggle("_Triplanar", "_TriplanarToggle", "_Triplanar"),
                        HeaderDropdownToToggle("_OutlineType", "_OutlineToggle", "_OutlineType"))),

                // LED Screen (Transparent) became the Transparent blending mode
                new ChangeShaderUpgradeInfo("Mochie/LED Screen", "0df4e76791134454695a4aa95ed80814", "396751a2316820640b493caee7f0c916",
                    new VersionStep("2.0-beta.1",
                        new CustomAction(context => {
                            context.Material.SetInt("_BlendMode", 1);
                            context.Material.SetInt("_ZWrite", 0);
                        }),
                        RenderQueueToOffset(context => 3000)).Upgrade),

                new VersionedShaderUpgradeInfo(new[] { "Mochie/LED Screen" },
                    // Base queue follows the blending mode
                    new VersionStep("2.0-beta.1",
                        RenderQueueToOffset(context => context.GetInt("_BlendMode") == 1 ? 3000 : 2000))),
            };
            return upgrades.ToArray();
        }

        /// <summary>
        /// For shaders whose Render Queue field became a Render Queue Offset (2.0)
        /// </summary>
        internal static CustomAction RenderQueueToOffset(Func<MaterialContext, int> baseQueue)
        {
            return new CustomAction(context => {
                if(context.CustomRenderQueue != -1)
                    context.Material.SetInt("_QueueOffset", context.CustomRenderQueue - baseQueue(context));
            });
        }

        /// <summary>
        /// For world shaders whose Light Volumes went off by default behind a keyword (2.0)
        /// </summary>
        internal static CustomAction KeepLightVolumesOn()
        {
            return new CustomAction(context => {
                if(!context.IsVariant && !context.WasSaved("_LightVolumesToggle"))
                    context.Material.SetFloat("_LightVolumesToggle", 1);
            });
        }

        /// <summary>
        /// For world shaders whose Filament specular occlusion moved to the shared Specular Occlusion toggle (2.0)
        /// </summary>
        internal static CustomAction SharedSpecularOcclusion(string indirect, string realtime)
        {
            return new CustomAction(context => {
                bool hadFilamentOcclusion = context.GetFloat(indirect, 0.2f) > 0 || context.GetFloat(realtime, 0f) > 0;
                if(context.GetInt("_ShadingModel") == 1 && hadFilamentOcclusion)
                    context.Material.SetFloat("_SpecularOcclusionToggle", 1);
                if(context.TryGetFloat("_SpecularOcclusionStrength", out float strength) && (strength < 0 || strength > 1))
                    context.Material.SetFloat("_SpecularOcclusionStrength", Mathf.Clamp01(strength));
            });
        }

        /// <summary>
        /// For the water and underwater shaders, whose fog and god rays colors became one Depth Tint (2.0)
        /// </summary>
        internal static CustomAction FogColorToDepthTint(string fogColor, string fogBrightness, string godRaysColor)
        {
            return new CustomAction(context => {
                Color oldDefault = new Color(0.11f, 0.26f, 0.26f, 1f);
                Color fog = context.GetColorOrVector(fogColor, oldDefault);
                float brightness = fogBrightness != null ? context.GetFloat(fogBrightness, 1f) : 1f;
                bool linear = QualitySettings.activeColorSpace == ColorSpace.Linear;
                Color shaderFog = linear ? fog.linear : fog;
                Color shaderTint = new Color(shaderFog.r * brightness, shaderFog.g * brightness, shaderFog.b * brightness, fog.a);
                context.Material.SetColor("_DepthTint", brightness == 1f ? fog : linear ? shaderTint.gamma : shaderTint);
                Color rays = context.GetColorOrVector(godRaysColor, oldDefault);
                Color shaderRays = linear ? rays.linear : rays;
                float raysLuminance = shaderRays.r * 0.2126f + shaderRays.g * 0.7152f + shaderRays.b * 0.0722f;
                float tintLuminance = shaderTint.r * 0.2126f + shaderTint.g * 0.7152f + shaderTint.b * 0.0722f;
                if(tintLuminance > 0 && Mathf.Abs(raysLuminance / tintLuminance - 1f) > 0.001f)
                    context.Material.SetFloat("_GodRaysStrength", context.GetFloat("_GodRaysStrength") * raysLuminance / tintLuminance);
            });
        }

        /// <summary>
        /// For tabs whose header dropdown became a toggle, with the modes in a dropdown inside the tab (2.0)
        /// </summary>
        internal static CustomAction HeaderDropdownToToggle(string dropdown, string toggle, string mode)
        {
            Func<float, float> toToggle = value => Mathf.RoundToInt(value) != 0 ? 1 : 0;
            Func<float, float> toMode = value => Mathf.Max(Mathf.RoundToInt(value) - 1, 0);
            bool keepsMode = mode == dropdown;
            return new CustomAction(context => {
                if(!context.TryGetInt(dropdown, out int value) || !context.IsVariant && !context.WasSaved(dropdown))
                    return;
                context.Material.SetFloat(toggle, toToggle(value));
                if(value != 0)
                    context.Material.SetFloat(mode, toMode(value));
                else if(keepsMode){
                    int index = context.Material.shader.FindPropertyIndex(mode);
                    if(index >= 0)
                        context.Material.SetFloat(mode, context.Material.shader.GetPropertyDefaultFloatValue(index));
                }
            }, new[] { dropdown }, clip => {
                // Copied before the curve is converted
                clip.CopyCurves(dropdown, keepsMode ? toggle : mode, component => component == "", keepsMode ? toToggle : toMode);
                if(!MochieAnimationClipUpgrader.IsDeclaredElsewhere(dropdown, dropdown, clip.ShaderFamily, out _))
                    clip.TransformCurves(dropdown, keepsMode ? toMode : toToggle, component => component == "");
            });
        }

        /// <summary>
        /// Registers upgrades for the patron-only shaders, called from MochieShaderMaterialAutoUpgrade.Patron.cs
        /// </summary>
        internal static void AddPatronUpgrades(params ShaderUpgradeInfo[] upgrades)
        {
            _shaderUpgrades = _shaderUpgrades.Concat(upgrades).ToArray();
            VersionedShaderUpgradeInfo.ClearStepCache();
            ResetCache();
        }

        internal static void ResetCache() => _upgradeMap = null;

        // Caps a loop of shader switches
        const int MaxUpgradePasses = 8;

        [MenuItem("Tools/Mochie/Upgrade All Materials", priority = 20)]
        public static void AutoUpgradeAllMaterials()
        {
            if(!MochieShaderUpgradeProgress.TryBegin())
                return;
            RunAutoUpgradeAllMaterialsAsync();
        }

        static async void RunAutoUpgradeAllMaterialsAsync()
        {
            var cancellation = new CancellationTokenSource();
            int progressId = -1;
            var status = Progress.Status.Failed;
            try
            {
                progressId = MochieShaderUpgradeProgress.StartProgress("Scanning materials...", cancellation);
                var materials = await FindMaterialsNeedingUpgradeAsync(progressId, 0f, 0.7f, cancellation.Token);
                await UpgradeMaterialsAsync(materials, progressId, 0.7f, 1f, cancellation.Token);
                status = Progress.Status.Succeeded;
            }
            catch(OperationCanceledException)
            {
                status = Progress.Status.Canceled;
                Debug.Log("[MochieShaderUpgrader] Material upgrade cancelled by user.");
            }
            catch(Exception exception)
            {
                status = Progress.Status.Failed;
                Debug.LogError("[MochieShaderUpgrader] Material upgrade failed: " + exception);
            }
            finally
            {
                MochieShaderUpgradeProgress.FinishProgress(progressId, status);
                cancellation.Dispose();
                MochieShaderUpgradeProgress.End();
            }
        }

        static async void RunUpgradeSelectedAsync(Material[] selected)
        {
            var cancellation = new CancellationTokenSource();
            int progressId = -1;
            var status = Progress.Status.Failed;
            try
            {
                progressId = MochieShaderUpgradeProgress.StartProgress("Upgrading selected materials...", cancellation);
                await UpgradeMaterialsAsync(selected, progressId, 0f, 1f, cancellation.Token);
                status = Progress.Status.Succeeded;
            }
            catch(OperationCanceledException)
            {
                status = Progress.Status.Canceled;
                Debug.Log("[MochieShaderUpgrader] Material upgrade cancelled by user.");
            }
            catch(Exception exception)
            {
                status = Progress.Status.Failed;
                Debug.LogError("[MochieShaderUpgrader] Material upgrade failed: " + exception);
            }
            finally
            {
                MochieShaderUpgradeProgress.FinishProgress(progressId, status);
                cancellation.Dispose();
                MochieShaderUpgradeProgress.End();
            }
        }

        const int MaterialChunkSize = 128;

        public static List<Material> FindMaterialsNeedingUpgrade()
        {
            var result = new List<Material>();
            var foundGuids = AssetDatabase.FindAssets("t:Material");
            var guids = new List<string>(foundGuids.Length);
            var paths = new List<string>(foundGuids.Length);
            var physicalPaths = new List<string>(foundGuids.Length);
            for(int i = 0; i < foundGuids.Length; i++)
            {
                string path = AssetDatabase.GUIDToAssetPath(foundGuids[i]);
                if(string.IsNullOrEmpty(path))
                    continue;
                guids.Add(foundGuids[i]);
                paths.Add(path);
                string physical = FileUtil.GetPhysicalPath(path);
                physicalPaths.Add(string.IsNullOrEmpty(physical) ? path : physical);
            }
            if(guids.Count == 0)
                return result;

            var map = GetUpgradeMap();
            string[] guidArray = guids.ToArray();
            string[] pathArray = paths.ToArray();
            string[] physicalArray = physicalPaths.ToArray();
            bool showProgress = guidArray.Length > 10;
            int progressId = showProgress ? MochieShaderUpgradeProgress.StartProgress($"Scanning materials (0/{guidArray.Length})") : -1;
            var status = Progress.Status.Failed;

            try
            {
                var infos = new MaterialFileInfo[pathArray.Length];
                for(int offset = 0; offset < pathArray.Length; offset += MaterialChunkSize)
                {
                    int end = Mathf.Min(offset + MaterialChunkSize, pathArray.Length);
                    var chunk = ScanMaterialChunk(map, guidArray, pathArray, physicalArray, offset, end, CancellationToken.None);
                    Array.Copy(chunk, 0, infos, offset, chunk.Length);
                    MochieShaderUpgradeProgress.Report(progressId, 0f, 0.9f, end / (float)pathArray.Length, $"Scanning materials ({end}/{pathArray.Length})");
                }

                var candidates = FilterCandidatePaths(map, guidArray, infos);
                for(int i = 0; i < candidates.Count; i++)
                {
                    var mat = AssetDatabase.LoadAssetAtPath<Material>(candidates[i]);
                    if(NeedsUpgrade(mat))
                        result.Add(mat);
                    MochieShaderUpgradeProgress.Report(progressId, 0.9f, 1f, candidates.Count == 0 ? 1f : (i + 1f) / candidates.Count, $"Checking candidate materials ({i + 1}/{candidates.Count})");
                }

                status = Progress.Status.Succeeded;
            }
            finally
            {
                MochieShaderUpgradeProgress.FinishProgress(progressId, status);
            }

            return result;
        }

        static UpgradeMap GetUpgradeMap()
        {
            if(_upgradeMap != null)
                return _upgradeMap;

            var map = new UpgradeMap();
            foreach(var upgrade in ShaderUpgrades)
            {
                if(upgrade is ChangeShaderUpgradeInfo change && !string.IsNullOrEmpty(change.OldShaderGuid))
                    map.OldShaderGuids.Add(change.OldShaderGuid);
            }

            foreach(var info in ShaderUtil.GetAllShaderInfo())
            {
                string shaderName = info.name;
                if(string.IsNullOrEmpty(shaderName))
                    continue;
                var steps = VersionedShaderUpgradeInfo.GetSteps(shaderName);
                if(steps.Length == 0)
                    continue;

                var shader = Shader.Find(shaderName);
                if(shader == null)
                    continue;
                string shaderPath = AssetDatabase.GetAssetPath(shader);
                if(string.IsNullOrEmpty(shaderPath))
                    continue;
                string shaderGuid = AssetDatabase.AssetPathToGUID(shaderPath);
                if(string.IsNullOrEmpty(shaderGuid))
                    continue;
                if(!MaterialVersionStamp.TryGetCurrentVersion(shader, out int currentVersion))
                    continue;

                var versions = steps.Select(step => step.ToVersion).Distinct().OrderBy(version => version).ToArray();
                map.VersionedByGuid[shaderGuid] = new VersionedShaderInfo(versions, currentVersion);
            }

            _upgradeMap = map;
            return map;
        }

        static MaterialFileInfo[] ScanMaterialChunk(UpgradeMap map, string[] guids, string[] paths, string[] physicalPaths, int start, int end, CancellationToken cancellationToken)
        {
            var result = new MaterialFileInfo[end - start];
            for(int i = start; i < end; i++)
            {
                cancellationToken.ThrowIfCancellationRequested();
                var info = new MaterialFileInfo
                {
                    AssetPath = paths[i]
                };
                try
                {
                    using(var reader = new StreamReader(new FileStream(physicalPaths[i], FileMode.Open, FileAccess.Read, FileShare.Read, 4096, FileOptions.SequentialScan)))
                    {
                        string firstLine = reader.ReadLine();
                        if(firstLine == null || !firstLine.StartsWith("%YAML", StringComparison.Ordinal))
                        {
                            result[i - start] = info;
                            continue;
                        }

                        info.Readable = true;
                        bool headerDone = false;
                        string line;
                        while((line = reader.ReadLine()) != null)
                        {
                            if(!headerDone)
                            {
                                string trimmed = line.TrimStart();
                                if(trimmed.StartsWith("m_Shader:", StringComparison.Ordinal))
                                    info.ShaderGuid = ExtractGuid(line);
                                else if(trimmed.StartsWith("m_Parent:", StringComparison.Ordinal))
                                    info.ParentGuid = ExtractGuid(line);

                                if(trimmed.StartsWith("m_SavedProperties:", StringComparison.Ordinal))
                                {
                                    headerDone = true;
                                    if(!map.IsRelevant(info.ShaderGuid))
                                        break;
                                }

                                continue;
                            }

                            if(line.IndexOf(MaterialVersionStamp.PropertyName, StringComparison.Ordinal) < 0)
                                continue;
                            int colon = line.LastIndexOf(':');
                            if(colon >= 0 && float.TryParse(line.Substring(colon + 1).Trim(), NumberStyles.Float, CultureInfo.InvariantCulture, out float version))
                            {
                                info.HasVersion = true;
                                info.Version = Mathf.RoundToInt(version);
                            }

                            break;
                        }
                    }
                }
                catch(Exception)
                {
                    info.Readable = false;
                    info.ShaderGuid = string.Empty;
                    info.ParentGuid = string.Empty;
                    info.HasVersion = false;
                }

                result[i - start] = info;
            }

            return result;
        }

        static string ExtractGuid(string line)
        {
            int index = line.IndexOf("guid:", StringComparison.Ordinal);
            if(index < 0)
                return string.Empty;
            index += 5;
            while(index < line.Length && char.IsWhiteSpace(line[index]))
                index++;
            int start = index;
            while(index < line.Length && index - start < 32 && IsHex(line[index]))
                index++;
            return index - start == 32 ? line.Substring(start, 32) : string.Empty;
        }

        static bool IsHex(char value) =>
            (value >= '0' && value <= '9') || (value >= 'a' && value <= 'f') || (value >= 'A' && value <= 'F');

        static List<string> FilterCandidatePaths(UpgradeMap map, string[] guids, MaterialFileInfo[] infos)
        {
            var indexByGuid = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
            for(int i = 0; i < guids.Length; i++)
            {
                if(!string.IsNullOrEmpty(guids[i]))
                    indexByGuid[guids[i]] = i;
            }

            var result = new List<string>();
            for(int i = 0; i < infos.Length; i++)
            {
                var info = infos[i];
                if(string.IsNullOrEmpty(info.AssetPath))
                    continue;
                if(!info.Readable)
                {
                    result.Add(info.AssetPath);
                    continue;
                }

                int rootIndex = FindRootIndex(infos, indexByGuid, i, out bool unknownParent);
                if(unknownParent)
                {
                    result.Add(info.AssetPath);
                    continue;
                }

                var root = infos[rootIndex];
                if(map.OldShaderGuids.Contains(root.ShaderGuid))
                {
                    result.Add(info.AssetPath);
                    continue;
                }

                if(string.IsNullOrEmpty(root.ShaderGuid))
                    continue;
                if(!map.VersionedByGuid.TryGetValue(root.ShaderGuid, out var versioned))
                    continue;
                if(!versioned.Steps.Any(step => step <= versioned.CurrentVersion))
                    continue;
                if(!TryResolveMaterialVersion(infos, indexByGuid, i, out int materialVersion, out bool unknownVersion))
                {
                    if(unknownVersion)
                        result.Add(info.AssetPath);
                    continue;
                }

                if(versioned.Steps.Any(step => step > materialVersion && step <= versioned.CurrentVersion))
                    result.Add(info.AssetPath);
            }

            return result;
        }

        static int FindRootIndex(MaterialFileInfo[] infos, Dictionary<string, int> indexByGuid, int start, out bool unknownParent)
        {
            unknownParent = false;
            int current = start;
            var seen = new HashSet<int>();
            while(seen.Add(current))
            {
                var info = infos[current];
                if(string.IsNullOrEmpty(info.ParentGuid))
                    return current;
                if(!indexByGuid.TryGetValue(info.ParentGuid, out int parent))
                {
                    unknownParent = true;
                    return current;
                }

                current = parent;
            }

            return current;
        }

        static bool TryResolveMaterialVersion(MaterialFileInfo[] infos, Dictionary<string, int> indexByGuid, int start, out int version, out bool unknown)
        {
            version = 0;
            unknown = false;
            int current = start;
            var seen = new HashSet<int>();
            while(seen.Add(current))
            {
                var info = infos[current];
                if(!info.Readable)
                {
                    unknown = true;
                    return false;
                }

                if(info.HasVersion)
                {
                    version = info.Version;
                    return true;
                }

                if(string.IsNullOrEmpty(info.ParentGuid))
                    return true;
                if(!indexByGuid.TryGetValue(info.ParentGuid, out int parent))
                {
                    unknown = true;
                    return false;
                }

                current = parent;
            }

            return true;
        }

        sealed class UpgradeMap
        {
            internal readonly HashSet<string> OldShaderGuids = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            internal readonly Dictionary<string, VersionedShaderInfo> VersionedByGuid = new Dictionary<string, VersionedShaderInfo>(StringComparer.OrdinalIgnoreCase);

            internal bool IsRelevant(string shaderGuid) =>
                !string.IsNullOrEmpty(shaderGuid) && (OldShaderGuids.Contains(shaderGuid) || VersionedByGuid.ContainsKey(shaderGuid));
        }

        sealed class VersionedShaderInfo
        {
            internal readonly int[] Steps;
            internal readonly int CurrentVersion;

            internal VersionedShaderInfo(int[] steps, int currentVersion)
            {
                Steps = steps;
                CurrentVersion = currentVersion;
            }
        }

        sealed class MaterialFileInfo
        {
            internal string AssetPath = string.Empty;
            internal string ShaderGuid = string.Empty;
            internal string ParentGuid = string.Empty;
            internal bool Readable;
            internal bool HasVersion;
            internal int Version;
        }

        public static bool NeedsUpgrade(Material material, bool versionedOnly = false)
        {
            if(material == null)
                return false;

            var root = MaterialVariantIndex.GetRoot(material);
            if(!versionedOnly && ShaderUpgrades.Any(upgrade => !(upgrade is VersionedShaderUpgradeInfo) && upgrade.NeedsUpgrade(root)))
                return true;

            return VersionedShaderUpgradeInfo.HasPendingSteps(material);
        }

        [MenuItem("Tools/Mochie/Upgrade Selected Materials", priority = 21)]
        [MenuItem("Assets/Mochie/Upgrade Selected Materials", priority = 30)]
        public static void UpgradeSelectedMaterials()
        {
            var selectedMaterials = Selection.GetFiltered<Material>(SelectionMode.DeepAssets | SelectionMode.Assets);
            if(selectedMaterials != null && selectedMaterials.Length > 0)
            {
                if(MochieShaderUpgradeProgress.TryBegin())
                    RunUpgradeSelectedAsync(selectedMaterials);
            }
            else
            {
                EditorUtility.DisplayDialog("Mochie Shader Upgrader", "No materials selected. Please select one or more materials in the Project window.", "OK");
            }
        }

        [MenuItem("Tools/Mochie/Upgrade Selected Materials", true)]
        [MenuItem("Assets/Mochie/Upgrade Selected Materials", true)]
        static bool ValidateUpgradeSelectedMaterials()
        {
            return Selection.GetFiltered<Material>(SelectionMode.DeepAssets | SelectionMode.Assets).Length > 0;
        }

        internal static async Task<List<Material>> FindMaterialsNeedingUpgradeAsync(int progressId, float start, float end, CancellationToken cancellationToken)
        {
            var result = new List<Material>();
            var foundGuids = AssetDatabase.FindAssets("t:Material");
            var guids = new List<string>(foundGuids.Length);
            var paths = new List<string>(foundGuids.Length);
            var physicalPaths = new List<string>(foundGuids.Length);
            for(int i = 0; i < foundGuids.Length; i++)
            {
                string path = AssetDatabase.GUIDToAssetPath(foundGuids[i]);
                if(string.IsNullOrEmpty(path))
                    continue;
                guids.Add(foundGuids[i]);
                paths.Add(path);
                string physical = FileUtil.GetPhysicalPath(path);
                physicalPaths.Add(string.IsNullOrEmpty(physical) ? path : physical);
            }
            if(guids.Count == 0)
                return result;

            var map = GetUpgradeMap();
            string[] guidArray = guids.ToArray();
            string[] pathArray = paths.ToArray();
            string[] physicalArray = physicalPaths.ToArray();
            var infos = new MaterialFileInfo[pathArray.Length];
            for(int offset = 0; offset < pathArray.Length; offset += MaterialChunkSize)
            {
                cancellationToken.ThrowIfCancellationRequested();
                int chunkStart = offset;
                int chunkEnd = Mathf.Min(offset + MaterialChunkSize, pathArray.Length);
                var chunk = await Task.Run(() => ScanMaterialChunk(map, guidArray, pathArray, physicalArray, chunkStart, chunkEnd, cancellationToken), cancellationToken);
                Array.Copy(chunk, 0, infos, chunkStart, chunk.Length);
                cancellationToken.ThrowIfCancellationRequested();
                MochieShaderUpgradeProgress.Report(progressId, start, Mathf.Lerp(start, end, 0.9f), chunkEnd / (float)pathArray.Length, $"Scanning materials ({chunkEnd}/{pathArray.Length})");
            }

            var candidates = FilterCandidatePaths(map, guidArray, infos);
            var yieldedAt = System.Diagnostics.Stopwatch.StartNew();
            float checkStart = Mathf.Lerp(start, end, 0.9f);
            for(int i = 0; i < candidates.Count; i++)
            {
                cancellationToken.ThrowIfCancellationRequested();
                var material = AssetDatabase.LoadAssetAtPath<Material>(candidates[i]);
                if(material != null && NeedsUpgrade(material))
                    result.Add(material);
                MochieShaderUpgradeProgress.Report(progressId, checkStart, end, candidates.Count == 0 ? 1f : (i + 1f) / candidates.Count, $"Checking candidate materials ({i + 1}/{candidates.Count})");
                if(yieldedAt.ElapsedMilliseconds >= 8f)
                {
                    await Task.Yield();
                    cancellationToken.ThrowIfCancellationRequested();
                    yieldedAt.Restart();
                }
            }

            return result;
        }

        internal static async Task UpgradeMaterialsAsync(IEnumerable<Material> materials, int progressId, float start, float end, CancellationToken cancellationToken)
        {
            OldInstallCleanup.EnsureSnapshot();
            var materialList = materials.Where(material => material != null).ToList();
            if(materialList.Count == 0)
                return;

            int total = materialList.Count;
            var upgraded = new HashSet<Material>();
            var yieldedAt = System.Diagnostics.Stopwatch.StartNew();
            try
            {
                for(int i = 0; i < total; i++)
                {
                    cancellationToken.ThrowIfCancellationRequested();
                    var material = materialList[i];
                    if(material == null)
                        continue;
                    MochieShaderUpgradeProgress.Report(progressId, start, end, i / (float)total, $"Upgrading Mochie Materials ({i + 1}/{total})");
                    var upgradedHere = new List<Material>();
                    if(UpgradeMaterial(material, upgraded: upgradedHere))
                        upgraded.UnionWith(upgradedHere);
                    if(yieldedAt.ElapsedMilliseconds >= 8f)
                    {
                        await Task.Yield();
                        cancellationToken.ThrowIfCancellationRequested();
                        yieldedAt.Restart();
                    }
                }

                MochieShaderUpgradeProgress.Report(progressId, start, end, 1f, $"Upgrading Mochie Materials ({total}/{total})");
            }
            finally
            {
                SaveUpgradedMaterials(upgraded);
            }
        }

        static void SaveUpgradedMaterials(HashSet<Material> upgraded)
        {
            if(upgraded.Count == 0)
                return;
            foreach(var material in upgraded)
                AssetDatabase.SaveAssetIfDirty(material);
            Debug.Log($"[MochieShaderUpgrader] Successfully upgraded {upgraded.Count} material(s).");
        }

        internal static async Task UpgradeProjectMaterialsAsync(int progressId, float start, float end, CancellationToken cancellationToken)
        {
            float split = Mathf.Lerp(start, end, 0.35f / 0.55f);
            var materials = await FindMaterialsNeedingUpgradeAsync(progressId, start, split, cancellationToken);
            await UpgradeMaterialsAsync(materials, progressId, split, end, cancellationToken);
        }

        public static void UpgradeMaterials(IEnumerable<Material> materials)
        {
            if(materials == null)
                return;

            OldInstallCleanup.EnsureSnapshot();

            var materialList = materials.Where(m => m != null).ToList();
            if(materialList.Count == 0)
                return;

            int total = materialList.Count;
            var upgraded = new HashSet<Material>();
            bool showProgress = total > 10;
            bool cancelled = false;
            int progressId = showProgress
                ? MochieShaderUpgradeProgress.StartProgress($"Upgrading Mochie Materials (0/{total})", () => cancelled = true)
                : -1;
            var status = Progress.Status.Failed;

            try
            {
                for(int i = 0; i < total; i++)
                {
                    if(cancelled)
                    {
                        Debug.Log("[MochieShaderUpgrader] Material upgrade cancelled by user.");
                        status = Progress.Status.Canceled;
                        break;
                    }

                    var material = materialList[i];
                    if(material == null)
                        continue;

                    MochieShaderUpgradeProgress.Report(progressId, 0f, 1f, (float)i / total, $"Upgrading Mochie Materials ({i + 1}/{total})");

                    var upgradedHere = new List<Material>();
                    if(UpgradeMaterial(material, upgraded: upgradedHere))
                        upgraded.UnionWith(upgradedHere);
                }

                if(status != Progress.Status.Canceled)
                    status = Progress.Status.Succeeded;
            }
            finally
            {
                MochieShaderUpgradeProgress.FinishProgress(progressId, status);
                SaveUpgradedMaterials(upgraded);
            }
        }

        /// <summary>
        /// Upgrades a material and its variant tree in memory and marks it dirty, without saving
        /// </summary>
        public static bool UpgradeMaterial(Material material, bool versionedOnly = false, List<Material> upgraded = null)
        {
            if(material == null)
                return false;

            var root = MaterialVariantIndex.GetRoot(material);
            if(!NeedsUpgrade(material, versionedOnly) && (root == material || !NeedsUpgrade(root, versionedOnly)))
                return false;

            var variants = MaterialVariantIndex.GetDescendants(root);
            bool didUpgrade = false;

            for(int pass = 0; pass < MaxUpgradePasses; pass++)
            {
                bool changed = false;
                foreach(var upgrade in ShaderUpgrades)
                {
                    if(upgrade is VersionedShaderUpgradeInfo || versionedOnly)
                        continue;
                    if(upgrade.RunUpgrade(root, variants))
                        changed = true;
                }

                if(VersionedShaderUpgradeInfo.RunPendingSteps(root, variants))
                    changed = true;

                if(!changed)
                    break;
                didUpgrade = true;
            }

            if(!didUpgrade)
                return false;

            var members = new List<Material> { root };
            members.AddRange(variants);
            foreach(var member in members)
            {
                EditorUtility.SetDirty(member);
                RunPostUpgradeCallback(member);
            }
            upgraded?.AddRange(members);

            return true;
        }

        /// <summary>
        /// Lets the material's shader editor set up keywords and render state for its new shader
        /// </summary>
        public static void ApplyShaderEditorSetup(Material material, Shader oldShader)
        {
            MaterialEditor editor = null;

            // Unity refuses a shader assignment on a variant, so it's detached and reattached
            #if UNITY_2022_1_OR_NEWER
            var parent = material.parent;
            if(parent != null)
                material.parent = null;
            #endif

            try
            {
                editor = Editor.CreateEditor(material) as MaterialEditor;
                if(editor != null && editor.customShaderGUI != null)
                    editor.customShaderGUI.AssignNewShaderToMaterial(material, oldShader, material.shader);
            }
#if MOCHIE_DEV
            catch(Exception ex)
            {
                Debug.LogWarning($"Shader setup failed in MaterialEditor for '{material.name}': {ex.Message}");
            }
#else
            catch(Exception) {}
#endif
            finally
            {
                if(editor != null)
                    UnityEngine.Object.DestroyImmediate(editor);
                #if UNITY_2022_1_OR_NEWER
                if(parent != null)
                    material.parent = parent;
                #endif
            }
        }

        static void RunPostUpgradeCallback(Material material)
        {
            MaterialEditor editor = null;
            try
            {
                editor = Editor.CreateEditor(material) as MaterialEditor;
                if(editor && editor.customShaderGUI is IPostMaterialUpgradeCallback callback)
                {
                    #if MOCHIE_DEV
                    Debug.Log($"Running IPostMaterialUpgradeCallback on material '{material.name}' with shader '{material.shader.name}'");
                    #endif
                    callback.OnAfterMaterialUpgraded(material);
                }
            }
#if MOCHIE_DEV
            catch(Exception ex)
            {
                Debug.LogWarning($"Callback failed for '{material.name}': {ex.Message}");
            }
#else
            catch(Exception) {}
#endif
            finally
            {
                if(editor != null)
                    UnityEngine.Object.DestroyImmediate(editor);
            }
        }
    }
}
