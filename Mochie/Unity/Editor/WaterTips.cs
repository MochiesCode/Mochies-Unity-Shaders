using UnityEngine;

namespace Mochie {

    // Labels and tooltips for Water's inspector
    static class WaterTips {

        // Shared tooltip text
        static string blurSamplesTip = "The maximum number of samples the blur takes. More samples look smoother, but cost more where the blur is large.";
        static string depthAwareBlurTip = "Stops sharp objects in front from leaving a blurry halo in the blurred areas behind them. This adds a texture read to every sample.";

        // General
        public static GUIContent strengthLabel = new GUIContent("Strength");
        public static GUIContent scaleLabel = new GUIContent("Scale");
        public static GUIContent scrollingLabel = new GUIContent("Scrolling");
        public static GUIContent speedLabel = new GUIContent("Speed");
        public static GUIContent directionLabel = new GUIContent("Direction");
        public static GUIContent tintLabel = new GUIContent("Tint");
        public static GUIContent colorLabel = new GUIContent("Color");
        public static GUIContent rotationLabel = new GUIContent("Rotation");
        public static GUIContent powerLabel = new GUIContent("Power");
        public static GUIContent offsetLabel = new GUIContent("Offset");
        public static GUIContent radiusLabel = new GUIContent("Radius");
        public static GUIContent fadeLabel = new GUIContent("Fade");
        public static GUIContent bandLabel = new GUIContent("Band");
        public static GUIContent channelLabel = new GUIContent("Channel");
        public static GUIContent uvSetLabel = new GUIContent("UV Set");
        public static GUIContent visualizeLabel = new GUIContent("Visualize");
        public static GUIContent maskLabel = new GUIContent("Mask", "Limits where the effect applies. Darker parts of the texture will reduce it.");
        public static GUIContent samplesLabel = new GUIContent("Samples", blurSamplesTip);
        public static GUIContent depthAwareLabel = new GUIContent("Depth Aware", depthAwareBlurTip);

        // Shader Variant
        public static GUIContent timeSourceLabel = new GUIContent("Time Source", "The clock for everything that moves over time, like scrolling textures, flipbooks, pulses, and waves.\n\nUnity:\nEach player's own clock, so animations don't line up between players.\n\nVRChat:\nVRChat's network time, so animations line up for every player in the instance.\n\nAudioLink:\nAudioLink's synced time. If the world doesn't have AudioLink, VRChat's network time will be used.");
        public static GUIContent blendingModeLabel = new GUIContent("Blending Mode");
        public static GUIContent waterTexCoordSpaceLabel = new GUIContent("Texture Coordinate Space", "UV:\nUses the regular UVs baked into the mesh. Waves work in object space, so they scale with the object.\n\nWorld:\nUses the world position of the surface as UVs, so textures and waves line up across separate water meshes. If you scale up a mesh, it will need more vertices to keep the same wave detail.");
        public static GUIContent textureCoordinateScaleLabel = new GUIContent("Texture Coordinate Scale");

        // Base
        public static GUIContent baseColorLabel = new GUIContent("Base Color", "The unshaded color of the surface.");
        public static GUIContent distortionStrengthLabel = new GUIContent("Distortion Strength");
        public static GUIContent opacityLabel = new GUIContent("Opacity");
        public static GUIContent roughnessLabel = new GUIContent("Roughness", "How rough or smooth the surface looks. Higher values make reflections blurrier and specular highlights larger.");
        public static GUIContent metallicLabel = new GUIContent("Metallic", "How metallic the surface looks. Metallic water tints its reflections, and you can't see through it.");
        public static GUIContent surfaceTintLabel = new GUIContent("Surface Tint");
        public static GUIContent depthTintLabel = new GUIContent("Depth Tint", "The color of the water itself. The alpha sets how opaque the fog gets.");
        public static GUIContent snellsWindowLabel = new GUIContent("Snell's Window", "Bends the view through the surface from below, like real water. Everything above the water will show in a circle overhead. Around the circle, the surface will reflect the color of the water (Depth Tint).");
        public static GUIContent snellsWindowBrightnessLabel = new GUIContent("Window Brightness", "How bright the view through the window is, including the sun. 1.78 matches real water.");

        // Normal Maps
        public static GUIContent refractionStrengthLabel = new GUIContent("Refraction Strength", "How much the ripples and waves bend the view into the water. 1 matches real water.");
        public static GUIContent stochasticLabel = new GUIContent("Stochastic Sampling", "Hides the texture's tiling with randomly offset copies of it. The texture will be read 3 times, or 6 times if it also uses Flow Mapping.");
        public static GUIContent normalMapLabel = new GUIContent("Normal Map", "Changes how light hits the surface. Use this to fake small details or to smooth bevels on sharp edges.");
        public static GUIContent normalMapModeLabel = new GUIContent("Mode", "Textures:\nTwo scrolling normal maps.\n\nFlipbook:\nAn animated normal map texture array.");
        public static GUIContent normalMapFlipbookLabel = new GUIContent("Flipbook", "The animated normal map texture array.");
        public static GUIContent flipbookScaleLabel = new GUIContent("Scale", "How many times the flipbook repeats. The normal map and wave flipbooks use the same value, so the two stay aligned.");
        public static GUIContent flipbookSpeedLabel = new GUIContent("Speed", "How fast the flipbook plays, in frames per second.");

        // Specularity
        public static GUIContent specularOcclusionLabel = new GUIContent("Specular Occlusion", "Darkens reflections where the lightmap is darkest and fades out specular highlights in the lightmap's shadows. Transparent water needs a lightmap for this to work.");
        public static GUIContent sunlightThresholdLabel = new GUIContent("Sunlight Threshold", "The range of lightmap brightness where highlights fade in, for Specular Occlusion. If shadowed water still has highlights, raise this. If sunlit water doesn't have any, lower it.");
        public static GUIContent reflSourceLabel =new GUIContent("Source", "Where the reflections come from.\n\nEnvironment:\nThe world's reflection probes.\n\nCubemap:\nA cubemap you provide.\n\nMirror:\nReal VRChat mirror reflections. This requires a VRChat mirror component with this shader selected in its custom shader field.");
        public static GUIContent cubemapLabel = new GUIContent("Cubemap");
        public static GUIContent mirrorNormalSwizzleLabel = new GUIContent("Normal Swizzle", "Which two axes of the surface's normals offset the mirror reflection. Use XZ for flat water, XY for surfaces that face along Z, and YZ for surfaces that face along X.");
        public static GUIContent ssrLabel = new GUIContent("Screen Space Reflections", "Screen Space Reflections create reflections on surfaces based on what's visible on screen.");
        public static GUIContent ssrEdgeFadeLabel = new GUIContent("Edge Fade", "How far from the edge of the screen the reflections fade out.");
        public static GUIContent ssrStepsLabel = new GUIContent("Steps", "How many times each reflection ray checks for a hit. Fewer steps are faster, but will miss thin objects and make the edges of reflections noisier.");
        public static GUIContent enableInVRLabel = new GUIContent("Enable in VR");
        public static string mirrorWarning = "Mirror mode requires a VRChat mirror component with this shader selected in the custom shader field. It also requires the mesh be facing forwards on the local Z axis (see default unity quad for example). Lastly, this incurs the same performance cost as any other VRChat mirror, use it very sparingly.";

        // Depth Effects
        public static GUIContent causticsIndirectLabel = new GUIContent("Indirect Strength", "How strong the caustics are in places the sun doesn't reach. At 1, they'll be as strong as they are in sunlight.");
        public static GUIContent causticsDispersionLabel = new GUIContent("Dispersion", "Gives the bright lines rainbow-colored edges.");
        public static GUIContent causticsSwayLabel = new GUIContent("Wave Sway", "How far the waves move the caustics around. 1 is physically accurate.");
        public static GUIContent lightDirectionLabel = new GUIContent("Light Direction", "Lights the water from this direction (pointing toward the light), instead of from the scene's realtime or baked sun.");
        public static GUIContent fogDistanceLabel = new GUIContent("Distance", "How far you can look through the water before the fog covers half of what's behind it, in meters. This also sets how deep the caustics reach.");
        public static GUIContent fogGradientLabel = new GUIContent("Gradient", "How much darker the fog gets when you look down into deep water, and how much brighter it gets when you look up from below the surface.");
        public static GUIContent absorptionColorLabel = new GUIContent("Color", "The color that white light turns into after it travels the Distance through the water.");
        public static GUIContent absorptionDistanceLabel = new GUIContent("Distance", "How far light travels through the water before it turns into the Color, in meters. Shorter distances make the water murkier.");
        public static GUIContent absorptionDepthLabel = new GUIContent("Depth", "How much the depth below the surface adds to the effect. Higher values will make deeper objects darker.");
        public static GUIContent waterDepthLabel = new GUIContent("Depth", "How deep the water is, in meters. After you change this, right-click the Mesh Renderer and choose Make Underwater Mesh.");
        public static GUIContent sunGlowLabel = new GUIContent("Sun Glow", "How bright the glow of the sunlight in the water is. The glow uses the Depth Tint.");
        public static GUIContent shadeLabel =new GUIContent("Shade", "How much darker the fog gets in the sun's shadows, like under a pier or a boat. This requires a baked water map.");

        // Waves
        public static GUIContent edgeCalmLabel = new GUIContent("Edge Calm", "How far from the water's edge the waves start to calm down, in meters. This stops them from clipping through shores, piers, and other objects that stick out of the water. The water map needs to be baked for this to work.");
        public static GUIContent waveMaskLabel = new GUIContent("Wave Mask", "Calms the waves where the selected channel is dark.");
        public static GUIContent subsurfaceLabel = new GUIContent("Subsurface", "Makes sunlight shine through the crests of the waves.");
        public static GUIContent subsurfaceThresholdLabel = new GUIContent("Threshold", "How far down the waves the glow reaches.");
        public static GUIContent waveWarpStrengthLabel = new GUIContent("Warp Strength", "Bends the wave crests with slowly moving noise, which hides repeating patterns in the waves.");
        public static GUIContent warpScaleLabel = new GUIContent("Warp Scale");
        public static GUIContent warpSpeedLabel = new GUIContent("Warp Speed");
        public static GUIContent waveFlipbookLabel = new GUIContent("Flipbook", "The animated texture array that moves the surface. Red moves it along the texture's X axis, green moves it along the Y axis, and blue moves it up and down. A value of 0.5 means no movement.");

        // Foam
        public static GUIContent foamTextureLabel = new GUIContent("Foam Texture");
        public static GUIContent foamNormalLabel = new GUIContent("Create Normals", "Generates bumps for the foam from the brightness of the foam texture.");
        public static GUIContent foamThresholdLabel = new GUIContent("Threshold", "How bright the foam texture has to be before foam shows. Higher values keep only its brightest parts.");
        public static GUIContent foamRoughnessLabel = new GUIContent("Roughness", "How rough the foam is.");
        public static GUIContent foamSwayStrengthLabel = new GUIContent("Sway Strength", "How far the foam moves with the ripples of the normal maps.");
        public static GUIContent foamSwayThresholdLabel = new GUIContent("Sway Threshold", "How thick the foam can get before it stops moving. Lower values keep more of the foam still, and values above 1 let even the thickest foam move a bit.");
        public static GUIContent laceTextureLabel = new GUIContent("Lace Texture", "A second foam texture, for the lace between the strands.");
        public static GUIContent laceThresholdLabel = new GUIContent("Threshold", "How bright the lace texture has to be before it shows. Higher values keep only its brightest parts.");
        public static GUIContent noiseTextureLabel = new GUIContent("Noise Texture");
        public static GUIContent foamNoiseLabel = new GUIContent("Noise Contribution", "How strongly the noise texture breaks up the foam.");
        public static GUIContent foamPowerLabel = new GUIContent("Power", "How quickly the foam fades away from the edge. Higher values give a thinner band of foam.");
        public static GUIContent foamEdgeStrengthLabel = new GUIContent("Strength", "How visible the foam is along the edges.");
        public static GUIContent crestFoamStrengthLabel = new GUIContent("Strength", "How much of the foam texture the folding crests show.");
        public static GUIContent crestFoamThresholdLabel = new GUIContent("Threshold", "How sharply a crest has to fold before it makes foam. Higher values keep it to the steepest, breaking crests.");
        public static GUIContent placedFoamSourceLabel = new GUIContent("Source", "Where the foam appears.\n\nMask:\nWhere the Foam Map is white.\n\nVertex Color:\nWhere the selected channel of the mesh's vertex colors is bright.");
        public static GUIContent foamMapLabel = new GUIContent("Foam Map");

        // Wetness
        public static GUIContent wetnessMapSizeLabel = new GUIContent("Map Size", "The resolution of the wetness map along its longer side. Larger sizes make sharper wet lines, but each step up uses 4 times the memory and costs more to update every frame. A square map uses about 4 MB at 256, 16 MB at 512, and 64 MB at 1024.");
        public static GUIContent wetnessDryingTimeLabel = new GUIContent("Drying Time", "How long surfaces take to dry after the water last leaves them, in seconds.");
        public static string wetnessInfo = "Turning this on adds a Wetness tab to Standard and Splat Mapping materials. Turn Wetness on in each material that should get wet.";

        // Flow Mapping
        public static GUIContent flowMapLabel = new GUIContent("Flow Map");
        public static GUIContent blendNoiseLabel = new GUIContent("Blend Noise", "A noise pattern that hides the repeating pulse in the flow.");
        public static GUIContent flowMapScaleLabel = new GUIContent("Flow Map Scale");
        public static GUIContent blendNoiseScaleLabel = new GUIContent("Blend Noise Scale");
        public static GUIContent blendNoiseSourceLabel = new GUIContent("Blend Noise Source");
        public static GUIContent normalMapsFlowLabel = new GUIContent("Normal Maps", "Moves the normal maps, or the flipbook, along the flow.");
        public static GUIContent baseColorFlowLabel = new GUIContent("Base Color", "Moves the base color map along the flow.");
        public static GUIContent roughnessFlowLabel = new GUIContent("Roughness", "Moves the roughness map along the flow.");
        public static GUIContent metallicFlowLabel = new GUIContent("Metallic", "Moves the metallic map along the flow.");
        public static GUIContent foamFlowLabel = new GUIContent("Foam", "Moves the foam and lace textures along the flow.");
        public static GUIContent emissionFlowLabel = new GUIContent("Emission", "Moves the emission map along the flow.");

        // Rain
        public static GUIContent rippleDensityLabel = new GUIContent("Ripple Density");
        public static GUIContent rippleSizeLabel = new GUIContent("Ripple Size");

        // Emission
        public static GUIContent emissTexLabel = new GUIContent("Emission Map", "Makes the surface glow by adding this color on top of the lighting.");
        public static GUIContent audioLinkLabel = new GUIContent("Audio Link", "Makes the emission react to music using AudioLink. For more info, check out https://github.com/llealloo/vrc-udon-audio-link.");

        // Light Volumes
        public static GUIContent additiveLightVolumeLabel = new GUIContent("Additive Volumes", "Enables additive light volumes, which add extra light on top of lightmapped water.");
        public static GUIContent roughnessMultiplierLabel = new GUIContent("Roughness Multiplier", "Multiplies the water's roughness in these reflections.");
        public static GUIContent applySpecularOcclusionLabel = new GUIContent("Apply Specular Occlusion", "Applies the water's Specular Occlusion to these reflections.");
        public static GUIContent opaqueLightsLabel = new GUIContent("Opaque Lights");
        public static GUIContent lightMeshLabel = new GUIContent("Mesh", "Light mesh data");
        public static GUIContent lightTex0Label = new GUIContent("Texture 0", "Light texture 0");
        public static GUIContent lightTex1Label = new GUIContent("Texture 1", "Light texture 1");
        public static GUIContent lightTex2Label = new GUIContent("Texture 2", "Light texture 2, intended for indirect light");
        public static GUIContent lightTex3Label = new GUIContent("Texture 3+", "Light texture 3 and above, intended for static lights");
        public static GUIContent lightmapSpecularLabel = new GUIContent("Lightmap Specular", "Adds a highlight from the main light direction of a directional lightmap. This requires Bakery's SH, RNM, or MonoSH mode, or Unity's Directional lightmaps.");
        public static GUIContent roughnessModifierLabel = new GUIContent("Roughness Modifier", "Raises or lowers the roughness of the lightmap specular highlight.");
        public static GUIContent lightVolumeSpecLabel = new GUIContent("Specular Highlights", "Specular highlights from the Light Volumes.\n\nCombined:\nOne highlight for all the volumes and lights together.\n\nPer Light:\nA highlight for each light. This costs more.");
        public static GUIContent lightVolumeBiasLabel = new GUIContent("Bias", "Offsets the sampling position of the Light Volumes, which helps stop light from leaking.");

        // Lightmap Settings
        public static GUIContent bakeryModeLabel = new GUIContent("Bakery Mode", "Bakery's directional lightmap modes. Match this to the directional mode used in your Bakery bake.");
        public static GUIContent waterMapSizeLabel = new GUIContent("Water Map Size", "The resolution of the water map along its longer side. Higher values will handle small objects better.");
        public static GUIContent lightmapUVDistortionLabel = new GUIContent("Lightmap UV Distortion");
        public static GUIContent lightmapStrengthLabel = new GUIContent("Lightmap Strength");
        public static GUIContent lightmapSaturationLabel = new GUIContent("Lightmap Saturation");
        public static GUIContent fogContributionLabel = new GUIContent("Fog Contribution");
        public static GUIContent bicubicLightmapLabel = new GUIContent("Bicubic Lightmap Sampling", "Samples lightmaps with bicubic filtering, which smooths low resolution shadows.");

        // Render Settings
        public static GUIContent queueOffsetLabel = new GUIContent("Render Queue Offset", "Offsets the render queue by this value.");
        public static GUIContent renderQueueLabel = new GUIContent("Render Queue:");
        public static GUIContent cullingLabel = new GUIContent("Culling", "Off:\nRenders both back and front faces at all times. Only use this if absolutely necessary.\n\nFront:\nCulls front faces, so only the back faces render.\n\nBack:\nCulls back faces, so only the front faces render.");
        public static GUIContent zWriteLabel = new GUIContent("ZWrite");
        public static GUIContent stencilReferenceLabel = new GUIContent("Stencil Reference");
    }
}
