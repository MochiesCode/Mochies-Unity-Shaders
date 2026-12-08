using UnityEngine;

namespace Mochie {

    // Labels and tooltips for Water's inspector
    static class WaterTips {

        // Shared tooltip text
        static string blurSamplesTip = "The most samples the blur takes. Weaker or more distant blurs take only as many as they need, so higher values only cost more when the blur is big on screen.";
        static string depthAwareBlurTip = "Uses the camera depth texture to keep sharp objects in front of the blur from smearing a blurred halo around themselves. Only opaque objects are in the depth texture, and it adds a texture read to every sample.";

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
        public static GUIContent maskLabel = new GUIContent("Mask", "Darker parts of the texture will reduce the masked effect, lighter parts will remain closer to base values.");
        public static GUIContent samplesLabel = new GUIContent("Samples", blurSamplesTip);
        public static GUIContent depthAwareLabel = new GUIContent("Depth Aware", depthAwareBlurTip);

        // Shader Variant
        public static GUIContent timeSourceLabel = new GUIContent("Time Source", "The clock for everything that moves with time, like scrolling, flipbooks, pulses and waves.\n\nUnity:\nStarts when each player loads the world, so every player sees the animations at a different point.\n\nVRChat:\nVRChat's network time, which every player in the instance shares, so the animations line up for everyone. In the editor outside of play mode, this is Unity's time.\n\nAudioLink:\nAudioLink's copy of the same network time, which it moves on smoothly every frame. Without an AudioLink in the world this is VRChat's.\n\nVRChat and AudioLink start over every hour, where effects that don't loop a whole number of times an hour jump once.");
        public static GUIContent blendingModeLabel = new GUIContent("Blending Mode");
        public static GUIContent waterTexCoordSpaceLabel = new GUIContent("Texture Coordinate Space", "UV:\nUses the regular UVs baked into the mesh data. Waves are applied in object space and will scale with the mesh.\n\nWorld:\nUses the world space coordinates of the mesh as UVs. Waves are also calculated in world space, so they line up across separate meshes and aren't affected by the scale of the object. Scaled up meshes need more vertices to hold the same wave detail.");
        public static GUIContent textureCoordinateScaleLabel = new GUIContent("Texture Coordinate Scale");

        // Base
        public static GUIContent baseColorLabel = new GUIContent("Base Color", "Unshaded base color.");
        public static GUIContent distortionStrengthLabel = new GUIContent("Distortion Strength");
        public static GUIContent opacityLabel = new GUIContent("Opacity");
        public static GUIContent roughnessLabel = new GUIContent("Roughness", "How rough or smooth the surface should look. Rougher surfaces scatter more light rather than directly reflecting it as a mirror image.");
        public static GUIContent metallicLabel = new GUIContent("Metallic", "How metallic a surface should look. Higher values will decrease visibility of base color in favor of reflective color to simulate the behavior of metal surfaces in real life. Lower values will look more akin to plastic.");
        public static GUIContent surfaceTintLabel = new GUIContent("Surface Tint");
        public static GUIContent depthTintLabel = new GUIContent("Depth Tint", "The color of the water itself: the fog, and the water the underside reflects outside Snell's window. Its alpha is how opaque the fog gets.");
        public static GUIContent snellsWindowLabel = new GUIContent("Snell's Window", "Bends the view through the underside like real water. Everything above gets squeezed into a circle overhead, and past its edge the surface reflects the water instead, in the Depth Tint, darkest just outside the window.");
        public static GUIContent snellsWindowBrightnessLabel = new GUIContent("Window Brightness", "How bright what's above looks through Snell's window, the sun in it too. Light coming into water squeezes into the window's narrower cone, which makes it 1.78 times brighter, the default. Higher values blow it out further, and light up the ripples facing it past its edge.");

        // Normal Maps
        public static GUIContent refractionStrengthLabel = new GUIContent("Refraction Strength", "How much the ripples and waves bend the view into the water, which shifts what's under them further the deeper the water is. 1 is real water's bend. 0 turns refraction off.");
        public static GUIContent stochasticLabel = new GUIContent("Stochastic Sampling", "Mixes three randomly offset copies of the texture so its tiling doesn't show. Reads the texture 3 times, or 6 times while it flows.");
        public static GUIContent normalMapLabel = new GUIContent("Normal Map", "Determines the behavior of light on the surface. Primarily used to fake small details or smooth bevels on sharp edges.");
        public static GUIContent normalMapModeLabel = new GUIContent("Mode", "Textures:\nBlends two scrolling normal maps.\n\nFlipbook:\nPlays the frames of a normal map texture array in a loop.");
        public static GUIContent normalMapFlipbookLabel = new GUIContent("Flipbook", "A texture array of normal maps, one frame per slice.");
        public static GUIContent flipbookScaleLabel = new GUIContent("Scale", "How many times the flipbooks repeat. The normal map and wave flipbooks share it, so they line up.");
        public static GUIContent flipbookSpeedLabel = new GUIContent("Speed", "Frames per second.");

        // Specularity
        public static GUIContent specularOcclusionLabel = new GUIContent("Specular Occlusion", "Darkens reflections where the lightmap is darkest, like under a dock or deep inside a building. The water's highlights also fade out in the lightmap's shade. Opaque water without a lightmap uses the sun's realtime shadows instead.");
        public static GUIContent sunlightThresholdLabel = new GUIContent("Sunlight Threshold", "The lightmap brightness range baked sunlight fades in across. Specular Occlusion treats the water as shaded at the min or darker and sunlit at the max or brighter.");
        public static GUIContent reflSourceLabel =new GUIContent("Source", "Where the reflections come from.\n\nEnvironment:\nThe world's reflection probes.\n\nCubemap:\nA cubemap you provide.\n\nMirror:\nReal VRChat mirror reflections, from a VRChat mirror that uses this shader as its custom shader.");
        public static GUIContent cubemapLabel = new GUIContent("Cubemap");
        public static GUIContent mirrorNormalSwizzleLabel = new GUIContent("Normal Swizzle", "Determines the axis of offset when applying the normal maps to mirror based reflections. If reflections look broken or incorrect, try each of these options to see which matches the orientation of your surface.");
        public static GUIContent ssrLabel = new GUIContent("Screen Space Reflections", "Screen Space Reflections create reflections on surfaces based on what's visible on screen.");
        public static GUIContent ssrEdgeFadeLabel = new GUIContent("Edge Fade", "The distance from the edge of the screen at which screenspace reflections will fade out. This helps mask edges where there is no screen information.");
        public static GUIContent ssrStepsLabel = new GUIContent("Steps", "How many times each reflection ray checks for a hit along its way. Fewer steps are faster, but thin objects get missed and the edges of reflections get noisier, most of all far away.");
        public static GUIContent enableInVRLabel = new GUIContent("Enable in VR");
        public static string mirrorWarning = "Mirror mode requires a VRChat mirror component with this shader selected in the custom shader field. It also requires the mesh be facing forwards on the local Z axis (see default unity quad for example). Lastly, this incurs the same performance cost as any other VRChat mirror, use it very sparingly.";

        // Depth Effects
        public static GUIContent causticsDispersionLabel = new GUIContent("Dispersion", "How far apart the colors of the light come to a focus, which tints the edges of the bright lines. Real water does this a little.");
        public static GUIContent causticsSwayLabel = new GUIContent("Wave Sway", "How far the waves move the caustics around. 1 is physically accurate.");
        public static GUIContent lightDirectionLabel = new GUIContent("Light Direction", "Lights the whole water as if the realtime light came from this direction, pointing toward it, and the water map bakes for it. Off, the water follows the scene's realtime or baked sun, and this direction only stands in when there's neither.");
        public static GUIContent fogDistanceLabel = new GUIContent("Distance", "How far through the water, in meters, until the fog covers half of what's behind it. It halves again every Distance, until it covers everything at 8 times Distance. The sunlight coming down through the water fades with it too, half as fast.");
        public static GUIContent fogGradientLabel = new GUIContent("Gradient", "How much darker the fog is looking down into the deep, and brighter looking up from under the water. Higher values make deep water darker.");
        public static GUIContent absorptionColorLabel = new GUIContent("Color", "The color white light turns after going Distance through the water. Real water takes out red first, then green, so what's deeper turns blue-green and darker.");
        public static GUIContent absorptionDistanceLabel = new GUIContent("Distance", "How far light goes through the water to turn the Color, in meters. Shorter is murkier water.");
        public static GUIContent absorptionDepthLabel = new GUIContent("Depth", "How much deeper things get colored and darkened too, since the light reaching them came down through the water first. At 1 it counts the whole way down from the surface.");
        public static GUIContent waterDepthLabel = new GUIContent("Depth", "How deep the water is below its surface, in meters. The underwater effect reaches this far down. Make the underwater mesh again after changing it.");
        public static GUIContent sunGlowLabel = new GUIContent("Sun Glow", "How bright the sunlight the water scatters toward you is, in the Depth Tint. Water scatters it mostly the way it was going, so it glows around the sun, brightest right next to it. It dims as the sun gets low, and fades the deeper you are, sooner with a shorter fog Distance.");
        public static GUIContent shadeLabel =new GUIContent("Shade", "How much darker the fog gets in the sun's shadows, like under a pier or a boat. 0 keeps the fog the same everywhere. The shadows need a water map baked for the scene's sun.");

        // Waves
        public static GUIContent edgeCalmLabel = new GUIContent("Edge Calm", "How far from the water's edge the waves calm down, in meters, so they don't clip through shores, piers and other objects through the surface. 0 turns it off. Reads the water map.");
        public static GUIContent waveMaskLabel = new GUIContent("Wave Mask", "Calms the waves where the chosen channel is dark.");
        public static GUIContent subsurfaceLabel = new GUIContent("Subsurface", "Sunlight shining through the crests of the waves.");
        public static GUIContent subsurfaceThresholdLabel = new GUIContent("Threshold", "How far down the waves the glow reaches.");
        public static GUIContent waveWarpStrengthLabel = new GUIContent("Warp Strength", "Bends wave crests with low frequency noise to break up repeating patterns.");
        public static GUIContent warpScaleLabel = new GUIContent("Warp Scale");
        public static GUIContent warpSpeedLabel = new GUIContent("Warp Speed");
        public static GUIContent waveFlipbookLabel = new GUIContent("Flipbook", "A texture array of displacement frames, added on top of the waves. Red moves the surface along the texture's x, green along its y and blue up, each from 0.5.");

        // Foam
        public static GUIContent foamTextureLabel = new GUIContent("Foam Texture");
        public static GUIContent foamNormalLabel = new GUIContent("Create Normals", "Automatically generates normals for the foam based on the grayscale value of the foam texture.");
        public static GUIContent foamThresholdLabel = new GUIContent("Threshold", "How bright the foam texture has to be before foam shows. Higher values keep only its brightest parts.");
        public static GUIContent foamRoughnessLabel = new GUIContent("Roughness", "How rough the foam should be when calculating reflections and specular highlights.");
        public static GUIContent foamSwayStrengthLabel = new GUIContent("Sway Strength", "How far thin foam moves with the normal maps.");
        public static GUIContent foamSwayThresholdLabel = new GUIContent("Sway Threshold", "How thick the foam can get before it stops moving. Lower values keep more of the foam still, and values above 1 let even the thickest foam move.");
        public static GUIContent laceTextureLabel = new GUIContent("Lace Texture", "A second foam texture, for the lace between the strands. Where both show, the brighter one wins.");
        public static GUIContent laceThresholdLabel = new GUIContent("Threshold", "How bright the lace texture has to be before it shows. Higher values keep only its brightest parts.");
        public static GUIContent noiseTextureLabel = new GUIContent("Noise Texture");
        public static GUIContent foamNoiseLabel = new GUIContent("Noise Contribution", "How strongly the noise texture breaks up the foam.");
        public static GUIContent foamPowerLabel = new GUIContent("Power", "How quickly the foam fades away from the edge. Higher values give a thinner band of foam.");
        public static GUIContent foamEdgeStrengthLabel = new GUIContent("Strength", "How visible the foam is along the edges.");
        public static GUIContent crestFoamStrengthLabel = new GUIContent("Strength", "How much of the foam texture the folding crests of the waves show. A gentle fold leaves its brightest strands, a hard one fills in solid.");
        public static GUIContent crestFoamThresholdLabel = new GUIContent("Threshold", "How sharply a crest has to fold before it makes foam. Higher values keep it to the steepest, breaking crests.");
        public static GUIContent placedFoamSourceLabel = new GUIContent("Source", "Where the placed foam goes.\n\nMask:\nWhere the Foam Map is white.\n\nVertex Color:\nWhere a channel of the mesh's vertex colors is bright.");
        public static GUIContent foamMapLabel = new GUIContent("Foam Map");

        // Wetness
        public static GUIContent wetnessMapSizeLabel = new GUIContent("Map Size", "How many texels the wetness map has along its longer side. More gives sharper wet lines over a big area. Each step up takes 4 times the memory: about 4 MB at 256, 16 MB at 512 and 64 MB at 1024 for a square map, and costs more to update every frame.");
        public static GUIContent wetnessDryingTimeLabel = new GUIContent("Drying Time", "How long surfaces take to dry after the water last leaves them, in seconds, fading from wet to dry over that time. Waves that keep washing over a surface keep it wet.");
        public static string wetnessInfo = "Turning this on adds a Wetness tab to Standard and Splat Mapping materials. Turn Wetness on in each material that should get wet.";

        // Flow Mapping
        public static GUIContent flowMapLabel = new GUIContent("Flow Map");
        public static GUIContent blendNoiseLabel = new GUIContent("Blend Noise", "Each normal map (and some other textures) are sampled twice with different uvs. This texture will determine the pattern for blending between the two samples.");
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
        public static GUIContent emissTexLabel = new GUIContent("Emission Map", "Adds extra color value after all lighting calculations to simulate an emissive effect.");
        public static GUIContent audioLinkLabel = new GUIContent("Audio Link", "Audio link integration. For more info check out https://github.com/llealloo/vrc-udon-audio-link.");

        // Light Volumes
        public static GUIContent additiveLightVolumeLabel = new GUIContent("Additive Volumes", "Enables additive light volumes. See Light Volumes documentation for more info.");
        public static GUIContent roughnessMultiplierLabel = new GUIContent("Roughness Multiplier", "Scales the water's roughness for these lights' reflections.");
        public static GUIContent applySpecularOcclusionLabel = new GUIContent("Apply Specular Occlusion", "Darkens these lights' reflections with the water's Specular Occlusion.");
        public static GUIContent opaqueLightsLabel = new GUIContent("Opaque Lights");
        public static GUIContent lightMeshLabel = new GUIContent("Mesh", "Light mesh data");
        public static GUIContent lightTex0Label = new GUIContent("Texture 0", "Light texture 0");
        public static GUIContent lightTex1Label = new GUIContent("Texture 1", "Light texture 1");
        public static GUIContent lightTex2Label = new GUIContent("Texture 2", "Light texture 2, intended for indirect light");
        public static GUIContent lightTex3Label = new GUIContent("Texture 3+", "Light texture 3 and above, intended for static lights");
        public static GUIContent lightmapSpecularLabel = new GUIContent("Lightmap Specular", "Adds a highlight from the directional lightmap's main light direction. Needs a directional lightmap: Bakery SH, RNM or MonoSH, or Unity's Directional mode.");
        public static GUIContent lightVolumeSpecLabel = new GUIContent("Specular Highlights", "Specular highlights derived from VRC Light Volumes.\n\nCombined:\nOne highlight for all the lights.\n\nPer Light:\nA highlight for each light. Costs more.");
        public static GUIContent lightVolumeBiasLabel = new GUIContent("Bias", "Offsets the sampling position of the light volume to help avoid light leaking.");

        // Lightmap Settings
        public static GUIContent bakeryModeLabel = new GUIContent("Bakery Mode", "Support for the third party lightmapping software Bakery. See Bakery documentation for further details.");
        public static GUIContent waterMapSizeLabel = new GUIContent("Water Map Size", "How many texels the water map has along its longer side. It holds the shadows the scene casts into the water and how much of the sky the water sees. Higher values provides better resolution for handling small objects in volumetrics.");
        public static GUIContent lightmapUVDistortionLabel = new GUIContent("Lightmap UV Distortion");
        public static GUIContent lightmapStrengthLabel = new GUIContent("Lightmap Strength");
        public static GUIContent lightmapSaturationLabel = new GUIContent("Lightmap Saturation");
        public static GUIContent fogContributionLabel = new GUIContent("Fog Contribution");
        public static GUIContent bicubicLightmapLabel = new GUIContent("Bicubic Lightmap Sampling", "Samples lightmaps using bicubic filtering to hide aliasing on shadows. Provides a smooth gradient on otherwise low resolution shadows.");

        // Render Settings
        public static GUIContent queueOffsetLabel = new GUIContent("Render Queue Offset", "Offsets the render queue by this value.");
        public static GUIContent renderQueueLabel = new GUIContent("Render Queue:");
        public static GUIContent cullingLabel = new GUIContent("Culling", "Off:\nRenders both back and front faces at all times. Only use this if absolutely necessary.\n\nFront:\nCulls front faces, only displaying back faces.\n\nBack:\nCulls back faces, only displaying front faces.");
        public static GUIContent zWriteLabel = new GUIContent("ZWrite");
        public static GUIContent stencilReferenceLabel = new GUIContent("Stencil Reference");
    }
}
