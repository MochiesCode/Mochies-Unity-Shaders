using System;
using System.Collections.Generic;
using System.Linq;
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
                        new CustomAction(context => StandardEditor.SetRainTextures(context.Material))),
                    // The ACES strength became the Tonemapping dropdown, and any amount of it is ACES now
                    new VersionStep("2.1-beta.1",
                        new TransformFloatPropertyValueAction("_ACES", "_Tonemapping", aces => aces > 0 ? 1 : 0))),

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
                        })),
                    // The ACES strength became the Tonemapping dropdown, and any amount of it is ACES now
                    new VersionStep("2.1-beta.1",
                        new TransformFloatPropertyValueAction("_ACES", "_Tonemapping", aces => aces > 0 ? 1 : 0),
                        // Conditions is back, and 2.0 turned the realtime shadows down on Baked Lighting Only instead
                        new CustomAction(context => {
                            if (context.GetInt("_ShadowToggle") != 1 || context.GetInt("_ShadowConditions") != 2)
                                return;
                            if (context.GetFloat("_PointShadowStr", 1) > 0 || context.GetFloat("_SpotShadowStr", 1) > 0){
                                context.Material.SetFloat("_ShadowConditions", 0);
                                return;
                            }
                            if (context.GetInt("_RTSelfShadow", 1) == 1)
                                context.Material.SetFloat("_DirShadowStr", 1);
                            context.Material.SetFloat("_PointShadowStr", 1);
                            context.Material.SetFloat("_SpotShadowStr", 1);
                        }),
                        // Emission 2 offsets and scrolls like Emission 1
                        new CustomAction(context => {
                            TextureContainer map = context.GetTexture("_EmissionMap2");
                            Color scroll = context.GetColorOrVector("_EmissScroll2", Color.clear);
                            context.Material.SetTextureOffset("_EmissionMap2", Vector2.Scale(map.offset, map.scale));
                            context.Material.SetVector("_EmissScroll2", new Vector4(scroll.r * map.scale.x, scroll.g * map.scale.y) * 0.1f);
                        }, new[] { "_EmissScroll2" }, clip => clip.TransformCurves("_EmissScroll2", speed => speed * 0.1f, component => component != "")),
                        // Highlights had the specular color twice in the Specular workflows without a map
                        new CustomAction(context => {
                            int workflow = context.GetInt("_PBRWorkflow"), mode = context.GetInt("_Specular");
                            float strength = 1;
                            if ((workflow == 1 || workflow == 2) && context.GetTexture("_SpecGlossMap").texture == null){
                                Color color = context.GetColorOrVector("_SpecCol", Color.white);
                                strength = (QualitySettings.activeColorSpace == ColorSpace.Linear ? color.linear : color).maxColorComponent;
                            }
                            else if (!context.IsVariant)
                                return;
                            context.Material.SetFloat("_SpecStr", context.GetFloat("_SpecStr", 1) * (mode == 0 || mode == 2 ? strength : 1));
                            context.Material.SetFloat("_LightVolumeSpecularityStrength", context.GetFloat("_LightVolumeSpecularityStrength", 1) * strength);
                        }))),

                new VersionedShaderUpgradeInfo(new[] { "Mochie/Particles", "Mochie/Particles Pro" },
                    // Multiply x2 uses the color's alpha
                    new VersionStep("2.1-beta.1",
                        new CustomAction(context => {
                            Color color = context.GetColorOrVector("_Color", Color.white);
                            if (context.GetInt("_BlendMode") == 5)
                                color.a = 1;
                            else if (!context.IsVariant)
                                return;
                            context.Material.SetColor("_Color", color);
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
        }

        // Caps a loop of shader switches
        const int MaxUpgradePasses = 8;

        [MenuItem("Tools/Mochie/Upgrade All Materials", priority = 20)]
        public static void AutoUpgradeAllMaterials()
        {
            UpgradeMaterials(FindMaterialsNeedingUpgrade());
        }

        public static List<Material> FindMaterialsNeedingUpgrade()
        {
            var guids = AssetDatabase.FindAssets("t:Material");
            var result = new List<Material>();
            bool showProgress = guids.Length > 10;

            try
            {
                for(int i = 0; i < guids.Length; i++)
                {
                    if(showProgress)
                        EditorUtility.DisplayProgressBar("Mochie Shader Upgrader", $"Scanning materials ({i + 1}/{guids.Length})", (float)i / guids.Length);

                    string path = AssetDatabase.GUIDToAssetPath(guids[i]);
                    var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
                    if(NeedsUpgrade(mat))
                        result.Add(mat);
                }
            }
            finally
            {
                if(showProgress)
                    EditorUtility.ClearProgressBar();
            }

            return result;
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
                UpgradeMaterials(selectedMaterials);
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
            return Selection.objects.Any(obj => obj is Material || AssetDatabase.IsValidFolder(AssetDatabase.GetAssetPath(obj)));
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

            try
            {
                for(int i = 0; i < total; i++)
                {
                    var material = materialList[i];
                    if(material == null)
                        continue;

                    if(total > 10)
                    {
                        if(EditorUtility.DisplayCancelableProgressBar("Upgrading Mochie Materials", $"Processing {material.name} ({i + 1}/{total})", (float)i / total))
                        {
                            Debug.Log("[MochieShaderUpgrader] Material upgrade cancelled by user.");
                            break;
                        }
                    }

                    var upgradedHere = new List<Material>();
                    try
                    {
                        if(UpgradeMaterial(material, upgraded: upgradedHere))
                            upgraded.UnionWith(upgradedHere);
                    }
                    catch(Exception ex)
                    {
                        Debug.LogError($"[MochieShaderUpgrader] Couldn't upgrade {AssetDatabase.GetAssetPath(material)}: {ex}", material);
                    }
                }
            }
            finally
            {
                if(total > 10)
                    EditorUtility.ClearProgressBar();

                if(upgraded.Count > 0)
                {
                    foreach(var material in upgraded)
                        AssetDatabase.SaveAssetIfDirty(material);
                    Debug.Log($"[MochieShaderUpgrader] Successfully upgraded {upgraded.Count} material(s).");
                }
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
