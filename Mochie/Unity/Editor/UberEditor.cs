using System.Reflection;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace Mochie {

    class GradientObject : ScriptableObject {
        public Gradient gradient = new Gradient();
    }

    internal class UberEditor : ShaderGUI, IBuildTargetSyncCallback {

        static FoldoutStates foldouts = new FoldoutStates();
        Toggles toggles = new Toggles(new string[] {
                "Shader Variant",
                "Base",
                "Textures",
                "Shading", 
                "Masks", 
                "Lighting",
                "Shadows",
                "Reflections",
                "Specular Highlights",
                "Subsurface Scattering",
                "Matcap",
                "Basic Rim",
                "Roughness Filter",
                "Normals",
                "Emission",
                "Pulse",
                "Light Reactivity",
                "Filtering",
                "UV Distortion",
                "Outline",
                "Special Features",
                "Distance Fade",
                "Dissolve",
                "Screenspace",
                "Clones",
                "Clones ",
                "Glitch",
                "Shatter Culling",
                "Wireframe",
                "Flipbook",
                "Occlusion Filter",
                "Height Filter",
                "Primary Layer",
                "Secondary Layer",
                "Environment Rim",
                "Smoothness Filter",
                "Metallic Filter",
                "Render Settings",
                "Curvature Filter",
                "Primary Maps",
                "Detail Maps",
                "Primary Matcap",
                "Secondary Matcap",
                "General",
                "Diffuse Shading",
                "Realtime Light",
                "Baked Light",
                "Toon Ramp",
                "Realtime",
                "Render Settings/General",
                "Near Clipping",
                "Stencil",
                "Masks ",
                "Refraction",
                "Vertex Manipulation",
                "Refraction Mask",
                "Reflection Mask",
                "Specular Mask",
                "Specular Blend Mask",
                "Env. Rim Mask",
                "Matcap Mask",
                "Matcap Blend Mask",
                "Aniso Blend Mask",
                "Subsurface Mask",
                "Rim Mask",
                "Detail Mask",
                "Shadow Mask",
                "Diffuse Mask",
                "Filter Mask",
                "Color Mask",
                "Emission Mask",
                "Emission Pulse Mask",
                "Outline Thickness Mask",
                "Base Color Dissolve",
                "Audio Link",
                "Emission ",
                "Rim",
                "Dissolve ",
                "Base Color Dissolve ",
                "Vertex Manipulation ",
                "Triangle Offset",
                "Wireframe ",
                "Iridescence",
                "UV Distortion ",
                "Outline ",
                // "Visualizers",
                "Oscilloscope",
                "Primary Matcap",
                "Secondary Matcap",
                "Light Volumes",
                "Debug"
        }, 1, "Uber-Shader", new Dictionary<string, string> {
                { "Primary Matcap", "matcap" },
                { "Secondary Matcap", "matcap" },
                { "Primary Layer", "flipbook" },
                { "Secondary Layer", "flipbook" },
                { "Emission ", "audio-link" },
                { "Base Color Dissolve ", "audio-link" },
                { "UV Distortion ", "audio-link" },
                { "Outline ", "audio-link" },
                { "Vertex Manipulation ", "audio-link" },
                { "Dissolve ", "audio-link" },
                { "Triangle Offset", "triangle-offset-" },
                { "Wireframe ", "wireframe-" },
                { "Special Features", "special-features-" },
                { "Render Settings/General", "general-1" },
        });

        private GradientObject gradientObj;
        private SerializedProperty colorGradient;
        private SerializedObject serializedGradient;
        private EditorWindow gradientWindow;
        private Texture2D rampTex;

        private GradientObject iridescenceGradientObj;
        private SerializedProperty iridescenceColorGradient;
        private SerializedObject iridescenceSerializedGradient;
        private EditorWindow iridescenceGradientWindow;
        private Texture2D iridescenceRampTex;

        static readonly int blendingLabelPos = 111;

        string versionLabel = "v1.38";
        // β
        
        MaterialProperty _RenderMode = null; 
        MaterialProperty _CullingMode = null;
        MaterialProperty _QueueOffset = null;
        MaterialProperty _BlendMode = null;
        MaterialProperty _TimeSource = null;
        MaterialProperty _Cutoff = null; 
        MaterialProperty _SoftenEdgeToggle = null;
        MaterialProperty _SoftenEdge = null;
        MaterialProperty _SoftenEdgeBias = null;
        MaterialProperty _DistanceFadeToggle = null;
        MaterialProperty _DistanceFadeMode = null;
        MaterialProperty _DistanceFadeMax = null;
        MaterialProperty _DistanceFadeMin = null;
        MaterialProperty _ClipRimColor = null;
        MaterialProperty _ClipRimWidth = null;
        MaterialProperty _ClipRimStr = null;
        MaterialProperty _Color = null; 
        MaterialProperty _MainTex = null; 
        MaterialProperty _MirrorTex = null;
        MaterialProperty _MainTexScroll = null;
        MaterialProperty _DetailScroll = null;
        MaterialProperty _RimScroll = null;
        MaterialProperty _MirrorBehavior = null;
        MaterialProperty _FilterMask = null;
        MaterialProperty _Saturation = null; 
        MaterialProperty _RealtimeSpec = null;
        MaterialProperty _Contrast = null; 
        MaterialProperty _RGB = null;
        MaterialProperty _Hue = null;
        MaterialProperty _Filtering= null;
        MaterialProperty _TeamFiltering = null;
        MaterialProperty _AutoShift = null;
        MaterialProperty _AutoShiftSpeed = null;
        MaterialProperty _Brightness = null;
        MaterialProperty _PostFiltering = null;
        MaterialProperty _HDR = null;
        MaterialProperty _Invert = null;
        MaterialProperty _DistortUVMap = null;
        MaterialProperty _DistortUVStr = null;
        MaterialProperty _DistortUVScroll = null;
        MaterialProperty _DistortUVMask = null;
        MaterialProperty _DistortMainUV = null;
        MaterialProperty _DistortEmissUV = null;
        MaterialProperty _DistortEmissUV2 = null;
        MaterialProperty _DistortDetailUV = null;
        MaterialProperty _DistortRimUV = null;
        MaterialProperty _MainTexCube0 = null;
        MaterialProperty _CubeMode = null;
        MaterialProperty _CubeBlend = null;
        MaterialProperty _CubeRotate0 = null;
        MaterialProperty _AutoRotate0 = null;
        MaterialProperty _CubeColor0 = null;
        MaterialProperty _CubeBlendMode = null;
        MaterialProperty _CubeBlendMask = null;
        MaterialProperty _UnlitMatcap = null;
        MaterialProperty _Spritesheet = null;
        MaterialProperty _SpritesheetPos = null;
        MaterialProperty _SpritesheetScale = null;
        MaterialProperty _SpritesheetRot = null;
        MaterialProperty _RowsColumns = null;
        MaterialProperty _ManualScrub = null;
        MaterialProperty _ScrubPos = null;
        MaterialProperty _FPS = null;
        MaterialProperty _EnableSpritesheet = null;
        MaterialProperty _SpritesheetCol = null;
        MaterialProperty _FrameClipOfs = null;
        MaterialProperty _UnlitSpritesheet = null;
        MaterialProperty _UnlitSpritesheet1 = null;
        MaterialProperty _SpritesheetBlending = null;
        MaterialProperty _Spritesheet1 = null;
        MaterialProperty _SpritesheetPos1 = null;
        MaterialProperty _SpritesheetScale1 = null;
        MaterialProperty _SpritesheetRot1 = null;
        MaterialProperty _RowsColumns1 = null;
        MaterialProperty _ManualScrub1 = null;
        MaterialProperty _IndirectAO = null;
        MaterialProperty _ScrubPos1 = null;
        MaterialProperty _FPS1 = null;
        MaterialProperty _EnableSpritesheet1 = null;
        MaterialProperty _SpritesheetCol1 = null;
        MaterialProperty _FrameClipOfs1 = null;
        MaterialProperty _SpritesheetBlending1 = null;
        MaterialProperty _UseAlphaMask = null;
        MaterialProperty _AlphaMask = null;
        MaterialProperty _AOFiltering = null;
        MaterialProperty _AOLightness = null;
        MaterialProperty _AOIntensity = null;
        MaterialProperty _AOContrast = null;
        MaterialProperty _HeightFiltering = null;
        MaterialProperty _HeightLightness = null;
        MaterialProperty _HeightIntensity = null;
        MaterialProperty _HeightContrast = null;
        MaterialProperty _AOTint = null;
        MaterialProperty _AOTintTex = null;
        MaterialProperty _ShadowToggle = null;
        MaterialProperty _ShadowConditions = null;
        MaterialProperty _ShadowMode = null;
        MaterialProperty _ShadowTint = null;
        MaterialProperty _SmoothnessMap = null;
        MaterialProperty _PreviewSmooth = null;
        MaterialProperty _SmoothLightness = null;
        MaterialProperty _SmoothIntensity = null;
        MaterialProperty _SmoothContrast = null;
        MaterialProperty _SmoothnessFiltering = null;
        MaterialProperty _SharpSpecStr = null;
        MaterialProperty _DirectAO = null;
        MaterialProperty _DistortionToggle = null;
        MaterialProperty _DistortionStyle = null;
        MaterialProperty _NoiseScale = null;
        MaterialProperty _NoiseSpeed = null;
        MaterialProperty _NoiseOctaves = null;
        MaterialProperty _PBRWorkflow = null;
        MaterialProperty _StaticLightDirToggle = null;
        MaterialProperty _StaticLightDir = null;
        MaterialProperty _BumpScale = null; 
        MaterialProperty _BumpMap = null; 
        MaterialProperty _Metallic = null; 
        MaterialProperty _MetallicGlossMap = null;
        MaterialProperty _Glossiness = null; 
        MaterialProperty _GlossMapScale = null;
        MaterialProperty _SpecCol = null;
        MaterialProperty _SpecGlossMap = null;
        MaterialProperty _OcclusionStrength = null; 
        MaterialProperty _OcclusionMap = null;
        MaterialProperty _Parallax = null;
        MaterialProperty _ParallaxMap = null; 
        MaterialProperty _ReflCube = null;
        MaterialProperty _DetailMask = null;
        MaterialProperty _DetailAlbedoMap = null;
        MaterialProperty _DetailNormalMapScale = null;
        MaterialProperty _DetailNormalMap = null;
        MaterialProperty _SpecularToggle = null;
        MaterialProperty _Specular = null;
        MaterialProperty _ReflectionsToggle = null;
        MaterialProperty _Reflections = null;
        MaterialProperty _MatcapToggle = null;
        MaterialProperty _Matcap = null;
        MaterialProperty _MatcapStr = null;
        MaterialProperty _MatcapColor = null;
        MaterialProperty _MatcapBlending = null;
        MaterialProperty _MatcapBlending1 = null;
        MaterialProperty _Matcap1 = null;
        MaterialProperty _MatcapColor1 = null;
        MaterialProperty _MatcapStr1 = null;
        MaterialProperty _MatcapBlendMask = null;
        MaterialProperty _DiffuseMask = null;
        MaterialProperty _PackedMap = null;
        MaterialProperty _MetallicChannel = null;
        MaterialProperty _RoughnessChannel = null;
        MaterialProperty _OcclusionChannel = null;
        MaterialProperty _RoughnessFiltering = null;
        MaterialProperty _RoughContrast = null;
        MaterialProperty _RoughLightness = null;
        MaterialProperty _RoughIntensity = null;
        MaterialProperty _MetallicFiltering = null;
        MaterialProperty _MetallicContrast = null;
        MaterialProperty _MetallicLightness = null;
        MaterialProperty _MetallicIntensity = null;
        MaterialProperty _MetallicRemapMin = null;
        MaterialProperty _MetallicRemapMax = null;
        MaterialProperty _PreviewMetallic = null;
        MaterialProperty _VLightCont = null;
        MaterialProperty _LightSaturation = null;
        MaterialProperty _LightingModel = null;
        MaterialProperty _MinBrightness = null;
        MaterialProperty _MaxBrightness = null;
        MaterialProperty _SubsurfaceMask = null;
        MaterialProperty _UnlitMatcap1 = null;
        MaterialProperty _Alpha = null;
        MaterialProperty _SSRSteps = null;
        MaterialProperty _EdgeFade = null;
        MaterialProperty _SSR = null;
        MaterialProperty _VRSSR = null;
        MaterialProperty _AttenSmoothing = null;
        MaterialProperty _MatcapMask = null;
        MaterialProperty _PreviewAO = null;
        MaterialProperty _PreviewRough = null;
        MaterialProperty _PreviewHeight = null;
        MaterialProperty _ZWrite = null;
        MaterialProperty _RippleFrequency = null;
        MaterialProperty _RippleAmplitude = null;
        MaterialProperty _RippleStrength = null;
        MaterialProperty _RippleContinuity = null;
        MaterialProperty _ReflStepping = null;
        MaterialProperty _ReflSteps = null;
        MaterialProperty _PackedMask2 = null;
        MaterialProperty _AnisoStr = null;
        MaterialProperty _MatcapUseRough1 = null;
        MaterialProperty _MatcapRough1 = null;
        MaterialProperty _StencilToggle = null;
        MaterialProperty _StencilRef = null;
        MaterialProperty _StencilPass = null;
        MaterialProperty _StencilFail = null;
        MaterialProperty _StencilZFail = null;
        MaterialProperty _StencilCompare = null;
        MaterialProperty _OutlineStencilPass = null;
        MaterialProperty _OutlineStencilCompare = null;
        MaterialProperty _ZTest = null;
        MaterialProperty _NonlinearSHToggle = null;
        MaterialProperty _SHStr = null;
        MaterialProperty _ColorPreservation = null;
        MaterialProperty _ClearCoat = null;
        MaterialProperty _ReflectionMask = null;
        MaterialProperty _ReflectionStr = null;	
        MaterialProperty _DisneyDiffuse = null;
        MaterialProperty _SharpSpecular = null;
        MaterialProperty _SpecularMask = null;
        MaterialProperty _SpecStr = null; 
        MaterialProperty _ShadowRamp = null;
        MaterialProperty _RampWidth0 = null;
        MaterialProperty _RampWidth1 = null;
        MaterialProperty _RampWeight = null;
        MaterialProperty _ShadowMask = null;
        MaterialProperty _ShadowStr = null; 
        MaterialProperty _DirectCont = null;
        MaterialProperty _IndirectCont = null;
        MaterialProperty _RTDirectCont = null;
        MaterialProperty _RTIndirectCont = null;
        MaterialProperty _AnisoAngleY = null;
        MaterialProperty _AnisoLayerY = null;
        MaterialProperty _AnisoLayerStr = null;
        MaterialProperty _ReflCol = null;
        MaterialProperty _InterpMask = null;
        MaterialProperty _AnisoLerp = null;
        MaterialProperty _MaskingToggle = null;
        MaterialProperty _MaskingMode = null;
        MaterialProperty _PackedMask0 = null;
        MaterialProperty _PackedMask1 = null;
        MaterialProperty _ToonRampToggle = null;
        MaterialProperty _AttenSmoothingNormalMap = null;
        MaterialProperty _RealtimeShadowToggle = null;
        MaterialProperty _DirShadowStr = null;
        MaterialProperty _DirShadowToon = null;
        MaterialProperty _PointShadowStr = null;
        MaterialProperty _PointShadowToon = null;
        MaterialProperty _SpotShadowStr = null;
        MaterialProperty _SpotShadowToon = null;
        MaterialProperty _ClampAdditive = null;
        MaterialProperty _HardenNormals = null;
        MaterialProperty _RampPos = null;
        MaterialProperty _AnisoSteps = null;
        MaterialProperty _DistortMatcap0 = null;
        MaterialProperty _DistortMatcap1 = null;
        MaterialProperty _LightingBasedIOR = null;
        MaterialProperty _OutlineMult = null;
        MaterialProperty _DissolveClones = null;
        MaterialProperty _ShatterClones = null;
        MaterialProperty _DFClones = null;
        MaterialProperty _WFClones = null;
        MaterialProperty _GlitchClones = null;
        MaterialProperty _UseVertexColor = null;
        MaterialProperty _EmissionToggle = null;
        MaterialProperty _EmissionColor = null; 
        MaterialProperty _EmissionMap = null; 
        MaterialProperty _EmissMask = null; 
        MaterialProperty _PulseToggle = null;
        MaterialProperty _PulseWaveform = null;
        MaterialProperty _PulseSpeed = null;
        MaterialProperty _PulseStr = null;
        MaterialProperty _EmissScroll = null;
        MaterialProperty _EmissUVSet = null;
        MaterialProperty _EmissUVSet2 = null;
        MaterialProperty _EmissRotSpeed = null;
        MaterialProperty _EmissRotSpeed2 = null;
        MaterialProperty _EmissBlending = null;
        MaterialProperty _EmissBlending2 = null;
        MaterialProperty _Crossfade = null;
        MaterialProperty _ReactToggle = null; 
        MaterialProperty _CrossMode = null; 
        MaterialProperty _ReactThresh = null;
        MaterialProperty _PulseMask = null;
        MaterialProperty _RimLighting = null;
        MaterialProperty _RimBlending = null;
        MaterialProperty _RimMask = null;
        MaterialProperty _RimCol = null; 
        MaterialProperty _RimTex = null;
        MaterialProperty _RimStr = null; 
        MaterialProperty _RimWidth = null; 
        MaterialProperty _RimEdge = null;
        MaterialProperty _UnlitRim = null;
        MaterialProperty _EnvironmentRim = null;
        MaterialProperty _ERimBlending = null;
        MaterialProperty _ERimTint = null; 
        MaterialProperty _ERimStr = null; 
        MaterialProperty _ERimWidth = null; 
        MaterialProperty _ERimEdge = null;
        MaterialProperty _ERimUseRough = null;
        MaterialProperty _ERimRoughness = null;
        MaterialProperty _ApplyOutlineLighting = null;
        MaterialProperty _ApplyOutlineEmiss = null;
        MaterialProperty _ApplyAlbedoTint = null;
        MaterialProperty _OutlineThicc = null; 
        MaterialProperty _OutlineCol = null;
        MaterialProperty _OutlineTex = null;
        MaterialProperty _OutlineScroll = null;
        MaterialProperty _OutlineMask = null;
        MaterialProperty _OutlineRange = null;
        MaterialProperty _TeamColorMask = null;
        MaterialProperty _TeamColor0 = null;
        MaterialProperty _TeamColor1 = null;
        MaterialProperty _TeamColor2 = null;
        MaterialProperty _TeamColor3 = null;
        MaterialProperty _GlitchToggle = null;
        MaterialProperty _ShatterToggle = null;
        MaterialProperty _WireframeToggle = null;
        MaterialProperty _Instability = null;
        MaterialProperty _GlitchFrequency = null;
        MaterialProperty _GlitchIntensity = null;
        MaterialProperty _ShatterSpread = null;
        MaterialProperty _ShatterMax = null;
        MaterialProperty _ShatterMin = null;
        MaterialProperty _ShatterCull = null;
        MaterialProperty _WFColor = null;
        MaterialProperty _WFFill = null;
        MaterialProperty _WFVisibility = null;
        MaterialProperty _WFMode = null;
        MaterialProperty _EntryPos = null;
        MaterialProperty _SaturateEP = null;
        MaterialProperty _Screenspace = null;
        MaterialProperty _Position = null;
        MaterialProperty _Rotation = null;
        MaterialProperty _Range = null;
        MaterialProperty _DissolveAmount = null;
        MaterialProperty _DissolveTex = null;
        MaterialProperty _DissolveRimCol = null;
        MaterialProperty _DissolveRimWidth = null;
        MaterialProperty _DissolveScroll0 = null;
        MaterialProperty _DissolveBlendSpeed = null;
        MaterialProperty _DissolveBlending = null;
        MaterialProperty _DissolveMask = null;
        MaterialProperty _CloneToggle = null;
        MaterialProperty _ClonePattern = null;
        MaterialProperty _Clone1 = null;
        MaterialProperty _Clone2 = null;
        MaterialProperty _Clone3 = null;
        MaterialProperty _Clone4 = null;
        MaterialProperty _Clone5 = null;
        MaterialProperty _Clone6 = null;
        MaterialProperty _Clone7 = null;
        MaterialProperty _Clone8 = null;
        MaterialProperty _Visibility = null;
        MaterialProperty _ERimMask = null;
        MaterialProperty _DissolveToggle = null;
        MaterialProperty _DissolveStyle = null;
        MaterialProperty _DissolveNoiseScale = null;
        MaterialProperty _GeomDissolveAmount = null;
        MaterialProperty _GeomDissolveAxis = null;
        MaterialProperty _GeomDissolveAxisFlip = null;
        MaterialProperty _GeomDissolveWidth = null;
        MaterialProperty _GeomDissolveClip = null;
        MaterialProperty _GeomDissolveSpread = null;
        MaterialProperty _GeomDissolveWireframe = null;
        MaterialProperty _ManualSpecBright = null;
        MaterialProperty _GeomDissolveClamp = null;
        MaterialProperty _GeomDissolveFilter = null;
        MaterialProperty _ReflUseRough = null;
        MaterialProperty _ReflRough = null;
        MaterialProperty _SpecUseRough = null;
        MaterialProperty _SpecRough = null;
        MaterialProperty _SpecBorder = null;
        MaterialProperty _SpecBlur = null;
        MaterialProperty _MatcapUseRough = null;
        MaterialProperty _MatcapRough = null;
        MaterialProperty _UVSec = null;
        MaterialProperty _DetailRoughnessMap = null;
        MaterialProperty _DetailRoughBlending = null;
        MaterialProperty _DetailRoughStrength = null;
        MaterialProperty _HeightChannel = null;
        MaterialProperty _EnablePackedHeight = null;
        MaterialProperty _PackedMask3 = null;
        MaterialProperty _SpritesheetBrightness = null;
        MaterialProperty _SpritesheetBrightness1 = null;
        MaterialProperty _Refraction = null;
        MaterialProperty _RefractionOpac = null;
        MaterialProperty _UnlitRefraction = null;
        MaterialProperty _RefractionIOR = null;
        MaterialProperty _RefractionMask = null;
        MaterialProperty _RefractionCA = null;
        MaterialProperty _RefractionCAStr = null;
        MaterialProperty _RefractionTint = null;
        MaterialProperty _GSAA = null;
        MaterialProperty _FlipBackfaceNormals = null;
        MaterialProperty _DissolvePoint0 = null;
        MaterialProperty _DissolvePoint1 = null;
        MaterialProperty _VertexExpansion = null;
        MaterialProperty _VertexExpansionClamp = null;
        MaterialProperty _VertexRounding = null;
        MaterialProperty _VertexRoundingPrecision = null;
        MaterialProperty _VertexManipMask = null;
        MaterialProperty _UseSpritesheetAlpha = null;
        MaterialProperty _VertexManipulationToggle = null;
        MaterialProperty _RefractionMaskScroll = null;
        MaterialProperty _SpecBiasOverrideToggle = null;
        MaterialProperty _SpecBiasOverride = null;
        MaterialProperty _SpritesheetMode0 = null;
        MaterialProperty _SpritesheetMode1 = null;
        MaterialProperty _Flipbook0 = null;
        MaterialProperty _Flipbook1 = null;
        MaterialProperty _Flipbook0Scroll = null;
        MaterialProperty _Flipbook1Scroll = null;
        MaterialProperty _Flipbook0ClipEdge = null;
        MaterialProperty _Flipbook1ClipEdge = null;
        MaterialProperty _EmissIntensity = null;
        MaterialProperty _MatcapCenter = null;
        MaterialProperty _MatcapCenter1 = null;

        MaterialProperty _EnableMaskTransform = null;
        MaterialProperty _ReflectionMaskScroll = null;
        MaterialProperty _SpecularMaskScroll = null;
        MaterialProperty _ERimMaskScroll = null;
        MaterialProperty _MatcapMaskScroll = null;
        MaterialProperty _MatcapBlendMaskScroll = null;
        MaterialProperty _InterpMaskScroll = null;
        MaterialProperty _SubsurfaceMaskScroll = null;
        MaterialProperty _RimMaskScroll = null;
        MaterialProperty _DetailMaskScroll = null;
        MaterialProperty _ShadowMaskScroll = null;
        MaterialProperty _DiffuseMaskScroll = null;
        MaterialProperty _FilterMaskScroll = null;
        MaterialProperty _EmissMaskScroll = null;
        MaterialProperty _EmissPulseMaskScroll = null; 
        MaterialProperty _RefractionDissolveMask = null;
        MaterialProperty _RefractionDissolveMaskScroll = null;
        MaterialProperty _RefractionDissolveMaskStr = null;
        MaterialProperty _OutlineMaskScroll = null;
        MaterialProperty _IgnoreFilterMask = null;
        MaterialProperty _DitheredShadows = null;
        MaterialProperty _DetailOcclusionMap = null;
        MaterialProperty _DetailOcclusionBlending = null;
        MaterialProperty _DetailOcclusionStrength = null;
        MaterialProperty _DetailAlbedoBlending = null;
        MaterialProperty _DetailAlbedoStrength = null;
        MaterialProperty _NearClip = null;
        MaterialProperty _NearClipMask = null;
        MaterialProperty _NearClipToggle = null;
        MaterialProperty _BCDissolveToggle = null;
        MaterialProperty _BCNoiseTex = null;
        MaterialProperty _BCDissolveStr = null;
        MaterialProperty _BCRimWidth = null;
        MaterialProperty _BCRimCol = null;
        MaterialProperty _MainTex2 = null;
        MaterialProperty _BCColor = null;
        MaterialProperty _AlphaMaskChannel = null;
        MaterialProperty _AudioLinkToggle = null;
        MaterialProperty _AudioLinkEmissionMultiplier = null;
        MaterialProperty _AudioLinkRimMultiplier = null;
        MaterialProperty _AudioLinkRimWidth = null;
        MaterialProperty _AudioLinkDissolveMultiplier = null;
        MaterialProperty _AudioLinkBCDissolveMultiplier = null;
        MaterialProperty _AudioLinkVertManipMultiplier = null;
        MaterialProperty _AudioLinkEmissionBand = null;
        MaterialProperty _AudioLinkRimBand = null;
        MaterialProperty _AudioLinkDissolveBand = null;
        MaterialProperty _AudioLinkBCDissolveBand = null;
        MaterialProperty _AudioLinkVertManipBand = null;
        MaterialProperty _AudioLinkRimPulse = null;
        MaterialProperty _AudioLinkRimPulseWidth = null;
        MaterialProperty _AudioLinkRimPulseSharp = null;
        MaterialProperty _AudioLinkTriOffsetMask = null;
        MaterialProperty _AudioLinkTriOffsetBand = null;
        MaterialProperty _AudioLinkTriOffsetStrength = null;
        MaterialProperty _AudioLinkTriOffsetMaskScroll = null;
        MaterialProperty _AudioLinkTriOffsetCoords = null;
        MaterialProperty _AudioLinkTriOffsetSize = null;
        MaterialProperty _AudioLinkWireframeMask = null;
        MaterialProperty _AudioLinkWireframeBand = null;
        MaterialProperty _AudioLinkWireframeStrength = null;
        MaterialProperty _AudioLinkWireframeMaskScroll = null;
        MaterialProperty _AudioLinkWireframeCoords = null;
        MaterialProperty _AudioLinkWireframeSize = null;
        MaterialProperty _AudioLinkWireframeColor = null;
        MaterialProperty _AudioLinkWireframeStartPos = null;
        MaterialProperty _AudioLinkWireframeEndPos = null;
        MaterialProperty _AudioLinkTriOffsetStartPos = null;
        MaterialProperty _AudioLinkTriOffsetEndPos = null;
        MaterialProperty _AudioLinkWireframeMode = null;
        MaterialProperty _AudioLinkTriOffsetMode = null;
        MaterialProperty _AudioLinkStrength = null;
        MaterialProperty _DetailShadowMap = null;
        MaterialProperty _RoughRemapMin = null;
        MaterialProperty _RoughRemapMax = null;
        MaterialProperty _SmoothRemapMin = null;
        MaterialProperty _SmoothRemapMax = null;
        MaterialProperty _AORemapMin = null;
        MaterialProperty _AORemapMax = null;
        MaterialProperty _HeightRemapMin = null;
        MaterialProperty _HeightRemapMax = null;
        MaterialProperty _Subsurface = null;
        MaterialProperty _ScatterBaseColorTint = null;
        MaterialProperty _ThicknessMap = null;
        MaterialProperty _ThicknessMapPower = null;
        MaterialProperty _ScatterTex = null;
        MaterialProperty _ScatterCol = null;
        MaterialProperty _ScatterAmbient = null;
        MaterialProperty _ScatterIntensity = null;
        MaterialProperty _ScatterPow = null;
        MaterialProperty _ScatterDist = null;
        MaterialProperty _ScatterWrap = null;
        MaterialProperty _ScatterShadow = null;
        MaterialProperty _ScatterDirectionality = null;
        MaterialProperty _Hide = null;
        MaterialProperty _AudioLinkRemapMin = null;
        MaterialProperty _AudioLinkRemapMax = null;
        MaterialProperty _AudioLinkRemapEmissionMin = null;
        MaterialProperty _AudioLinkRemapEmissionMax = null;
        MaterialProperty _AudioLinkRemapRimMin = null;
        MaterialProperty _AudioLinkRemapRimMax = null;
        MaterialProperty _AudioLinkRemapDissolveMin = null;
        MaterialProperty _AudioLinkRemapDissolveMax = null;
        MaterialProperty _AudioLinkRemapBCDissolveMin = null;
        MaterialProperty _AudioLinkRemapBCDissolveMax = null;
        MaterialProperty _AudioLinkRemapVertManipMin = null;
        MaterialProperty _AudioLinkRemapVertManipMax = null;
        MaterialProperty _AudioLinkRemapTriOffsetMin = null;
        MaterialProperty _AudioLinkRemapTriOffsetMax = null;
        MaterialProperty _AudioLinkRemapWireframeMin = null;
        MaterialProperty _AudioLinkRemapWireframeMax = null;
        MaterialProperty _AudioLinkUVDistortionBand = null;
        MaterialProperty _AudioLinkUVDistortionMultiplier = null;
        MaterialProperty _AudioLinkRemapUVDistortionMin = null;
        MaterialProperty _AudioLinkRemapUVDistortionMax = null; 
        MaterialProperty _AudioLinkRemapRimPulseMin = null;
        MaterialProperty _AudioLinkRemapRimPulseMax = null;
        MaterialProperty _Iridescence = null;
        MaterialProperty _IridescenceStrength = null;
        MaterialProperty _IridescenceWidth = null;
        MaterialProperty _IridescenceEdge = null;
        MaterialProperty _IridescenceMask = null;
        MaterialProperty _RefractionBlur = null;
        MaterialProperty _RefractionBlurStrength = null;
        MaterialProperty _RefractionBlurRough = null;
        MaterialProperty _RefractionBlurSamples = null;
        MaterialProperty _RefractionBlurDepthAware = null;
        MaterialProperty _AddCont = null;
        MaterialProperty _AudioLinkOutlineBand = null;
        MaterialProperty _AudioLinkOutlineMultiplier = null;
        MaterialProperty _AudioLinkRemapOutlineMin = null;
        MaterialProperty _AudioLinkRemapOutlineMax = null;
        MaterialProperty _ParallaxOffset = null;
        MaterialProperty _ParallaxSteps = null;
        MaterialProperty _ParallaxRefineSteps = null;
        MaterialProperty _ParallaxFalloff = null;
        MaterialProperty _ParallaxMinRange = null;
        MaterialProperty _ParallaxMaxRange = null;
        MaterialProperty _WriteDepth = null;
        MaterialProperty _VertexRotation = null;
        MaterialProperty _VertexRotationSpeed = null;
        MaterialProperty _VertexWave = null;
        MaterialProperty _VertexWaveScale = null;
        MaterialProperty _VertexWaveSpeed = null;
        MaterialProperty _VertexWorldLock = null;
        MaterialProperty _VertexPosition = null;
        MaterialProperty _VertexClock = null;
        MaterialProperty _UseOutlineTexAlpha = null;
        MaterialProperty _MatcapNormal0 = null;
        MaterialProperty _MatcapNormal0Str = null;
        MaterialProperty _MatcapNormal0Scroll = null;
        MaterialProperty _MatcapNormal0Mix = null;
        MaterialProperty _MatcapNormal1 = null;
        MaterialProperty _MatcapNormal1Str = null;
        MaterialProperty _MatcapNormal1Scroll = null;
        MaterialProperty _MatcapNormal1Mix = null;
        MaterialProperty _Tonemapping = null;
        MaterialProperty _MainTexRot = null;
        MaterialProperty _DetailRot = null;
        MaterialProperty _VertexColor = null;
        MaterialProperty _FresnelToggle = null;
        MaterialProperty _FresnelStrength = null;
        MaterialProperty _OscilloscopeStrength = null;
        MaterialProperty _OscilloscopeCol = null;
        MaterialProperty _OscilloscopeScale = null;
        MaterialProperty _OscilloscopeOffset = null;
        MaterialProperty _OscilloscopeRot = null;
        MaterialProperty _OscilloscopeMarginLR = null;
        MaterialProperty _OscilloscopeMarginTB = null;
        MaterialProperty _EmissionMap2 = null;
        MaterialProperty _EmissionColor2 = null;
        MaterialProperty _EmissScroll2 = null;
        MaterialProperty _EmissIntensity2 = null;
        MaterialProperty _AlphaStrength = null;
        MaterialProperty _WireframeTransparency = null;
        MaterialProperty _DetailMetallicBlending = null;
        MaterialProperty _DetailMetallic = null;
        MaterialProperty _DetailMetallicStrength = null;
        MaterialProperty _UseShadowsForLREmiss = null;
        MaterialProperty _HueMode = null;
        MaterialProperty _MonoTint = null;
        MaterialProperty _LitCubemap = null;
        MaterialProperty _IridescenceMode = null;
        MaterialProperty _IridescenceRamp = null;

        // Light Volumes
        MaterialProperty _LightVolumesToggle = null;
        MaterialProperty _LightVolumeStrength = null;
        MaterialProperty _LightVolumeSpecularity = null;
        MaterialProperty _LightVolumeSpecularityStrength = null;
        MaterialProperty _LightVolumeBias = null;

        MaterialProperty _VRCFallback = null;
        MaterialProperty _NaNLmao = null;

        BindingFlags bindingFlags = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.Static;

        const string GeometrySuffix = " (Geometry)";

        MaterialEditor m_me;
        public override void OnMaterialPreviewGUI(MaterialEditor materialEditor, Rect r, GUIStyle background){
            MGUI.DoAsyncPreview(materialEditor, r, background);
        }

        public override void OnMaterialInteractivePreviewGUI(MaterialEditor materialEditor, Rect r, GUIStyle background){
            MGUI.DoAsyncPreview(materialEditor, r, background);
        }

        public override void OnGUI(MaterialEditor materialEditor, MaterialProperty[] props) {
            TabMaterialEditor me = new TabMaterialEditor(materialEditor);
            
            m_me = me;
            Material mat = (Material)me.target;

            // Find properties
            bool proProperties = MGUI.IsProVersion(mat);
            foreach (var property in GetType().GetFields(bindingFlags)){
                if (property.FieldType == typeof(MaterialProperty)){
                    property.SetValue(this, FindProperty(property.Name, props, proProperties));
                }
            }

            // For shadow ramp gradient editor
            if (gradientObj == null){
                gradientObj = GradientObject.CreateInstance<GradientObject>();
                serializedGradient = new SerializedObject(gradientObj);
                colorGradient = serializedGradient.FindProperty("gradient");
                rampTex = new Texture2D(128, 16);
                GradientToTexture(ref rampTex);
            }

            // For iridescence ramp gradient editor
            if (iridescenceGradientObj == null){
                iridescenceGradientObj = GradientObject.CreateInstance<GradientObject>();
                iridescenceSerializedGradient = new SerializedObject(iridescenceGradientObj);
                iridescenceColorGradient = iridescenceSerializedGradient.FindProperty("gradient");
                iridescenceRampTex = new Texture2D(128, 16);
                IridescenceGradientToTexture(ref iridescenceRampTex);
            }

            // Using this to mercilessly murder verts when necessary (must be 0)
            _NaNLmao.floatValue = 0.0f;

            float blendMode = _BlendMode.floatValue;
            float workflow = _PBRWorkflow.floatValue;
            float renderMode = _RenderMode.floatValue;
            float cubeMode = _CubeMode.floatValue;

            // Check name of shader to determine if certain properties should be displayed
            bool isTransparent = blendMode >= 4;
            bool isCutout = blendMode > 0 && blendMode < 4;
            bool isUberPro = MGUI.IsProVersion(mat);
            bool isOutline = MGUI.IsOutline(mat);
            bool mobile = MGUI.IsMobileBuildTarget();

            // Add mat to foldout dictionary if it isn't in there yet
            if (!foldouts.ContainsKey(mat))
                foldouts.Add(mat, toggles);
                
            foreach (var obj in _BlendMode.targets)
                ApplyMaterialSettings((Material)obj);

            bool[] usedGrabPass = me.targets.Select(target => UsesGrabPass((Material)target)).ToArray();

            foreach (Material target in me.targets){
                if (target.GetInt("_MaterialResetCheck") == 0){
                    target.SetInt("_MaterialResetCheck", 1);
                    ApplyMaterialSettings(target);
                    SetBlendMode(target);
                }
            }

            Texture2D standardIcon = (Texture2D)Resources.Load("StandardIcon", typeof(Texture2D));
            GUIContent standardButtonContent = new GUIContent(standardIcon, "Applies property values that match the look of Unity's Standard shader.");

            string headerText = "UBER";
            if (isUberPro && isOutline)
                headerText = "UBER PRO OUTLINE";
            else if (isUberPro && !isOutline)
                headerText = "UBER PRO";
            else if (!isUberPro && isOutline)
                headerText = "UBER OUTLINE";

            Rect header = MGUI.DoHeader(headerText);

            List<string> depthFeatures = new List<string>();
            if (IsSSREnabled(mat))
                depthFeatures.Add("Screen Space Reflections");
            if (IsRefractionEnabled(mat) && _RefractionBlur.floatValue == 1 && _RefractionBlurDepthAware.floatValue == 1)
                depthFeatures.Add("Depth Aware Refraction Blur");
            MGUI.DepthLightButton(header, depthFeatures);

            // -----------------
            // Shader Variant
            // -----------------
            Foldouts.DoFoldout(foldouts, mat, "Shader Variant", 2, Foldouts.Style.StandardButton);
            if (Foldouts.DoFoldoutButton(MGUI.collapseLabel, 11)) Toggles.CollapseFoldouts(mat, foldouts, 2);
            if (Foldouts.DoFoldoutButton(standardButtonContent, -13)) DoStandardLighting(mat);
            if (Foldouts.BeginFoldout(foldouts, mat, "Shader Variant")) {
                MGUI.PropertyGroupParent(()=>{
                    MGUI.PropertyGroup(()=>{
                        me.ShaderProperty(_RenderMode, Tips.shadingLabel);
                        me.ShaderProperty(_MirrorBehavior, Tips.mirrorBehaviorLabel);
                        me.ShaderProperty(_TimeSource, Tips.timeSourceLabel);
                        EditorGUI.BeginChangeCheck();
                        me.ShaderProperty(_BlendMode, Tips.blendModeLabel);
                        if (EditorGUI.EndChangeCheck())
                            foreach (Material target in me.targets)
                                SetBlendMode(target);
                    });
                    if (isCutout || isTransparent){
                        MGUI.PropertyGroup(()=>{
                            me.ShaderProperty(_UseAlphaMask, Tips.useAlphaMaskLabel);
                            me.ShaderProperty(_AlphaStrength, Tips.alphaStrengthLabel);
                            if (blendMode == 1){
                                me.ShaderProperty(_Cutoff, Tips.cutoutLabel);
                                MGUI.ToggleSlider(me, Tips.softenEdgeLabel, _SoftenEdgeToggle, _SoftenEdge);
                                if (_SoftenEdgeToggle.floatValue == 1)
                                    me.ShaderProperty(_SoftenEdgeBias, Tips.softenEdgeBiasLabel);
                            }
                        });
                    }
                });
            }
            Foldouts.EndFoldout();

            // -----------------
            // Base Settings
            // -----------------
            if (Foldouts.DoFoldout(foldouts, mat, "Base", Foldouts.Style.Standard)) {
                MGUI.PropertyGroupParent(()=>{
                    MGUI.PropertyGroup(()=>{
                        switch((int)cubeMode){

                            // Tex Only
                            case 0:
                                me.TexturePropertySingleLine(Tips.baseColorAlphaLabel, _MainTex, _Color, _CubeMode);
                                MGUI.TexPropLabel(Tips.mainTextureTypeLabel, 88, true);
                                if (_MirrorBehavior.floatValue == 2)
                                    me.TexturePropertySingleLine(Tips.mirrorTexLabel, _MirrorTex);
                                MGUI.TextureSOScroll(me, _MainTex, _MainTexScroll);
                                me.ShaderProperty(_MainTexRot, Tips.rotationLabel);
                                break;
                            
                            // Cubemap Only
                            case 1: 
                                me.TexturePropertySingleLine(Tips.cubemapLabel, _MainTexCube0, _CubeColor0, _CubeMode);
                                MGUI.TexPropLabel(Tips.mainTextureTypeLabel, 88, true);
                                MGUI.Vector3Field(_CubeRotate0, Tips.rotationLabel, false);
                                me.ShaderProperty(_AutoRotate0, Tips.autoRotateLabel);
                                break;
                            
                            // Tex and Cubemap
                            case 2: 
                                me.TexturePropertySingleLine(Tips.baseColorAlphaLabel, _MainTex, _Color, _CubeMode);
                                MGUI.TexPropLabel(Tips.mainTextureTypeLabel, 88, true);
                                if (_MirrorBehavior.floatValue == 2)
                                    me.TexturePropertySingleLine(Tips.mirrorTexLabel, _MirrorTex);
                                MGUI.TextureSOScroll(me, _MainTex, _MainTexScroll);
                                me.ShaderProperty(_MainTexRot, Tips.rotationLabel);

                                me.TexturePropertySingleLine(Tips.blendLabel, _CubeBlendMask, _CubeBlendMask.textureValue ? null : _CubeBlend);

                                me.TexturePropertySingleLine(Tips.cubemapLabel, _MainTexCube0, _CubeColor0, _CubeBlendMode);
                                MGUI.TexPropLabel(Tips.blendingLabel, blendingLabelPos, true);
                                MGUI.Vector3Field(_CubeRotate0, Tips.rotationLabel, false);
                                me.ShaderProperty(_AutoRotate0, Tips.autoRotateLabel);
                                break;
                            default: break;
                        }
                        if (_UseAlphaMask.floatValue == 1 && (isCutout || isTransparent)){
                            me.TexturePropertySingleLine(Tips.alphaMaskLabel, _AlphaMask, _AlphaMaskChannel);
                            MGUI.TextureSO(me, _AlphaMask);
                        }
                        me.ShaderProperty(_VertexColor, Tips.vertexColorLabel);
                    });
                });
            }
            Foldouts.EndFoldout();

            // -----------------
            // Textures
            // -----------------
            if (renderMode == 1){
                bool canPack = workflow == 0;
                Foldouts.DoFoldout(foldouts, mat, "Textures", canPack ? 1 : 0, Foldouts.Style.StandardButton);
                if (Foldouts.DoFoldoutButton(MGUI.packLabel, 11, canPack)) DoPackTextures(me);
                if (Foldouts.BeginFoldout(foldouts, mat, "Textures")) {
                    MGUI.Space6();
                    if (Foldouts.DoFoldout(foldouts, mat, "Primary Maps", Foldouts.Style.Thin)) {
                        MGUI.PropertyGroupParent(()=>{
                            MGUI.PropertyGroup(()=>{
                                me.ShaderProperty(_PBRWorkflow, Tips.uberWorkflowLabel);
                            });
                            MGUI.PropertyGroup(() => {
                                me.TexturePropertySingleLine(Tips.normalMapLabel, _BumpMap, _BumpMap.textureValue ? _BumpScale : null);
                                switch ((int)workflow){

                                    // Metallic
                                    case 0:
                                        me.TexturePropertySingleLine(Tips.metallicLabel, _MetallicGlossMap, _MetallicGlossMap.textureValue ? null : _Metallic);
                                        me.TexturePropertySingleLine(Tips.roughnessLabel, _SpecGlossMap, _SpecGlossMap.textureValue ? null : _Glossiness);
                                        MGUI.sRGBWarning(_SpecGlossMap);
                                        break;

                                    // Specular (RGB)
                                    case 1: 
                                        me.TexturePropertySingleLine(Tips.specularTexLabel, _SpecGlossMap, _SpecCol);
                                        me.TexturePropertySingleLine(Tips.smoothnessLabel, _SmoothnessMap, _GlossMapScale);
                                        break;

                                    // Specular (RGBA)
                                    case 2: 
                                        me.TexturePropertySingleLine(Tips.specularTexLabel, _SpecGlossMap, _SpecCol);
                                        me.ShaderProperty(_GlossMapScale, Tips.smoothnessLabel, 2);
                                        break;

                                    // Packed
                                    case 3:
                                        me.TexturePropertySingleLine(Tips.packedTexLabel, _PackedMap);
                                        MGUI.sRGBWarning(_PackedMap);
                                        break;
                                    
                                    default: break;
                                }
                                if (workflow < 3)
                                    me.TexturePropertySingleLine(Tips.occlusionLabel, _OcclusionMap, _OcclusionMap.textureValue ? _OcclusionStrength : null);
                                if (workflow < 3){
                                    me.TexturePropertySingleLine(Tips.heightMapLabel, _ParallaxMap, _ParallaxMap.textureValue ? _Parallax : null);
                                    if (_ParallaxMap.textureValue){
                                        me.ShaderProperty(_ParallaxOffset, Tips.heightOffsetLabel, 2);
                                        me.ShaderProperty(_ParallaxSteps, Tips.heightStepsLabel, 2);
                                        me.ShaderProperty(_ParallaxRefineSteps, Tips.heightRefineStepsLabel, 2);
                                        me.ShaderProperty(_ParallaxFalloff, Tips.heightFalloffLabel, 2);
                                        if (_ParallaxFalloff.floatValue == 1){
                                            me.ShaderProperty(_ParallaxMinRange, Tips.minRangeLabel, 2);
                                            me.ShaderProperty(_ParallaxMaxRange, Tips.maxRangeLabel, 2);
                                        }
                                        me.ShaderProperty(_WriteDepth, Tips.writeDepthLabel, 2);
                                    }
                                }
                            });
                            if (workflow == 3){
                                MGUI.PropertyGroup(() => {
                                    me.ShaderProperty(_MetallicChannel, Tips.metallicChannelLabel);
                                    me.ShaderProperty(_RoughnessChannel, Tips.roughnessChannelLabel);
                                    me.ShaderProperty(_OcclusionChannel, Tips.occlusionChannelLabel);
                                    me.ShaderProperty(_HeightChannel, Tips.heightChannelLabel);
                                });
                                MGUI.PropertyGroup(() => {
                                    me.ShaderProperty(_OcclusionStrength, Tips.occlusionPackedLabel);
                                    MGUI.ToggleSlider(me, Tips.heightMapPackedLabel, _EnablePackedHeight, _Parallax);
                                    if (_EnablePackedHeight.floatValue > 0){
                                        me.ShaderProperty(_ParallaxOffset, Tips.heightOffsetLabel);
                                        me.ShaderProperty(_ParallaxSteps, Tips.heightStepsLabel);
                                        me.ShaderProperty(_ParallaxRefineSteps, Tips.heightRefineStepsLabel);
                                        me.ShaderProperty(_ParallaxFalloff, Tips.heightFalloffLabel);
                                        if (_ParallaxFalloff.floatValue == 1){
                                            me.ShaderProperty(_ParallaxMinRange, Tips.minRangeLabel);
                                            me.ShaderProperty(_ParallaxMaxRange, Tips.maxRangeLabel);
                                        }
                                        me.ShaderProperty(_WriteDepth, Tips.writeDepthLabel);
                                    }
                                });
                            }
                        });
                    }
                    Foldouts.EndFoldout();

                    if (Foldouts.DoFoldout(foldouts, mat, "Detail Maps", Foldouts.Style.Thin)) {
                        MGUI.PropertyGroupParent(()=>{
                            MGUI.PropertyGroup(()=>{
                                me.ShaderProperty(_UVSec, Tips.uvSetLabel);
                            });
                            MGUI.PropertyGroup(() => {
                                bool usingDetRough = _DetailRoughnessMap.textureValue;
                                bool usingDetOcc = _DetailOcclusionMap.textureValue;
                                bool usingDetAlbedo = _DetailAlbedoMap.textureValue;
                                bool usingDetNormal = _DetailNormalMap.textureValue;
                                bool usingDetMetal = _DetailMetallic.textureValue;
                                me.TexturePropertySingleLine(Tips.baseColorLabel, _DetailAlbedoMap, usingDetAlbedo ? _DetailAlbedoStrength : null, usingDetAlbedo ? _DetailAlbedoBlending : null);
                                me.TexturePropertySingleLine(Tips.normalMapLabel, _DetailNormalMap, usingDetNormal ? _DetailNormalMapScale : null);
                                if (workflow == 0 || workflow >= 3){
                                    me.TexturePropertySingleLine(Tips.metallicLabel, _DetailMetallic, usingDetMetal ? _DetailMetallicStrength : null, usingDetMetal ? _DetailMetallicBlending : null);
                                    me.TexturePropertySingleLine(Tips.roughnessLabel, _DetailRoughnessMap, usingDetRough ? _DetailRoughStrength : null, usingDetRough ? _DetailRoughBlending : null);
                                }
                                me.TexturePropertySingleLine(Tips.occlusionLabel, _DetailOcclusionMap, usingDetOcc ? _DetailOcclusionStrength : null, usingDetOcc ? _DetailOcclusionBlending : null);

                                if (usingDetAlbedo || usingDetNormal || usingDetRough || usingDetOcc || usingDetMetal) {
                                    MGUI.TextureSOScroll(me, _DetailAlbedoMap, _DetailScroll);
                                    me.ShaderProperty(_DetailRot, Tips.rotationLabel);
                                }
                            });
                        });
                    }
                    Foldouts.EndFoldout();

                    // Masking
                    if (Foldouts.DoFoldout(foldouts, mat, me, _MaskingToggle, "Masks", Foldouts.Style.ThinToggle)) {
                        MGUI.PropertyGroupParent(()=>{
                            MGUI.ToggleGroup(_MaskingToggle.floatValue == 0);
                            if (_MaskingMode.floatValue != 1){
                                MGUI.PropertyGroup(() => {
                                    me.ShaderProperty(_MaskingMode, Tips.modeLabel);
                                    me.ShaderProperty(_EnableMaskTransform, Tips.enableMaskTransformLabel);
                                    me.TexturePropertySingleLine(Tips.reflLabel, _ReflectionMask);
                                    MGUI.TextureSOScroll(me, _ReflectionMask, _ReflectionMaskScroll, _ReflectionMask.textureValue && _EnableMaskTransform.floatValue == 1);
                                    me.TexturePropertySingleLine(Tips.specLabel, _SpecularMask);
                                    MGUI.TextureSOScroll(me, _SpecularMask, _SpecularMaskScroll, _SpecularMask.textureValue && _EnableMaskTransform.floatValue == 1);
                                    me.TexturePropertySingleLine(Tips.anisoBlendLabel, _InterpMask); 
                                    MGUI.TextureSOScroll(me, _InterpMask, _InterpMaskScroll, _InterpMask.textureValue && _EnableMaskTransform.floatValue == 1);
                                    me.TexturePropertySingleLine(Tips.primaryMatcapLabel, _MatcapMask);
                                    MGUI.TextureSOScroll(me, _MatcapMask, _MatcapMaskScroll, _MatcapMask.textureValue && _EnableMaskTransform.floatValue == 1);
                                    me.TexturePropertySingleLine(Tips.secondaryMatcapLabel, _MatcapBlendMask);
                                    MGUI.TextureSOScroll(me, _MatcapBlendMask, _MatcapBlendMaskScroll, _MatcapBlendMask.textureValue && _EnableMaskTransform.floatValue == 1);
                                    me.TexturePropertySingleLine(Tips.shadowLabel, _ShadowMask);
                                    MGUI.TextureSOScroll(me, _ShadowMask, _ShadowMaskScroll, _ShadowMask.textureValue && _EnableMaskTransform.floatValue == 1);
                                    me.TexturePropertySingleLine(Tips.basicRimLabel, _RimMask);
                                    MGUI.TextureSOScroll(me, _RimMask, _RimMaskScroll, _RimMask.textureValue && _EnableMaskTransform.floatValue == 1);
                                    me.TexturePropertySingleLine(Tips.eRimLabel, _ERimMask);
                                    MGUI.TextureSOScroll(me, _ERimMask, _ERimMaskScroll, _ERimMask.textureValue && _EnableMaskTransform.floatValue == 1);
                                    me.TexturePropertySingleLine(Tips.diffuseLabel, _DiffuseMask);
                                    MGUI.TextureSOScroll(me, _DiffuseMask, _DiffuseMaskScroll, _DiffuseMask.textureValue && _EnableMaskTransform.floatValue == 1);
                                    me.TexturePropertySingleLine(Tips.subsurfLabel, _SubsurfaceMask);
                                    MGUI.TextureSOScroll(me, _SubsurfaceMask, _SubsurfaceMaskScroll, _SubsurfaceMask.textureValue && _EnableMaskTransform.floatValue == 1);
                                    me.TexturePropertySingleLine(Tips.detailMapsLabel, _DetailMask);
                                    MGUI.TextureSOScroll(me, _DetailMask, _DetailMaskScroll, _DetailMask.textureValue && _EnableMaskTransform.floatValue == 1);
                                    me.TexturePropertySingleLine(Tips.emissLabel, _EmissMask);
                                    MGUI.TextureSOScroll(me, _EmissMask, _EmissMaskScroll, _EmissMask.textureValue && _EnableMaskTransform.floatValue == 1);
                                    me.TexturePropertySingleLine(Tips.emissPulseLabel, _PulseMask);
                                    MGUI.TextureSOScroll(me, _PulseMask, _EmissPulseMaskScroll, _PulseMask.textureValue && _EnableMaskTransform.floatValue == 1);
                                    me.TexturePropertySingleLine(Tips.filterLabel, _FilterMask);
                                    MGUI.TextureSOScroll(me, _FilterMask, _FilterMaskScroll, _FilterMask.textureValue && _EnableMaskTransform.floatValue == 1);	
                                    if (!mobile){
                                        me.TexturePropertySingleLine(Tips.refractLabel, _RefractionMask);
                                        MGUI.TextureSOScroll(me, _RefractionMask, _RefractionMaskScroll, _RefractionMask.textureValue && _EnableMaskTransform.floatValue == 1);
                                    }
                                    if (isOutline){
                                        me.TexturePropertySingleLine(Tips.olThickLabel, _OutlineMask);
                                        MGUI.TextureSOScroll(me, _OutlineMask, _OutlineMaskScroll, _OutlineMask.textureValue && _EnableMaskTransform.floatValue == 1);
                                    }
                                });
                            }
                            else if (_MaskingMode.floatValue == 1){
                                MGUI.PropertyGroup(() => {
                                    me.ShaderProperty(_MaskingMode, Tips.modeLabel);
                                    me.TexturePropertySingleLine(Tips.mask1Label, _PackedMask0);
                                    GUILayout.Label("Red:	Reflections\nGreen:	Specular\nBlue:	Primary Matcap\nAlpha:	Secondary Matcap");
                                    MGUI.Space8();
                                    me.TexturePropertySingleLine(Tips.mask2Label, _PackedMask1);
                                    GUILayout.Label("Red:	Shadows\nGreen:	Diffuse Shading\nBlue:	Subsurface\nAlpha:	Detail Maps");
                                    MGUI.Space8();
                                    me.TexturePropertySingleLine(Tips.mask3Label, _PackedMask2);
                                    GUILayout.Label("Red:	Basic Rim\nGreen:	Environment Rim\nBlue:	Refraction\nAlpha:	Specular Blend");
                                    MGUI.Space8();
                                    me.TexturePropertySingleLine(Tips.mask4Label, _PackedMask3);
                                    GUILayout.Label("Red:	Emission\nGreen:	Emission Pulse\nBlue:	Filtering\nAlpha:	Outline Thickness");
                                });
                            }
                            MGUI.ToggleGroupEnd();
                        });
                    }
                    Foldouts.EndFoldout();
                    
                    if (workflow == 0 || workflow >= 3){

                        // Metallic Filtering
                        if (Foldouts.DoFoldout(foldouts, mat, me, _MetallicFiltering, "Metallic Filter", Foldouts.Style.ThinToggle)) {
                            MGUI.PropertyGroupParent(() => {
                                MGUI.ToggleGroup(_MetallicFiltering.floatValue == 0);
                                MGUI.PropertyGroup(()=>{
                                    me.ShaderProperty(_PreviewMetallic, Tips.previewLabel);
                                    MGUI.SliderMinMax01(_MetallicRemapMin, _MetallicRemapMax, Tips.remapLabel, 1);
                                    me.ShaderProperty(_MetallicLightness, Tips.lightnessLabel);
                                    me.ShaderProperty(_MetallicIntensity, Tips.intensityLabel);
                                    me.ShaderProperty(_MetallicContrast, Tips.contrastLabel);
                                });
                                MGUI.ToggleGroupEnd();
                            });
                        }
                        Foldouts.EndFoldout();

                        // Roughness Filtering
                        if (Foldouts.DoFoldout(foldouts, mat, me, _RoughnessFiltering, "Roughness Filter", Foldouts.Style.ThinToggle)) {
                            MGUI.PropertyGroupParent(() => {
                                MGUI.ToggleGroup(_RoughnessFiltering.floatValue == 0);
                                MGUI.PropertyGroup(()=>{
                                    me.ShaderProperty(_PreviewRough, Tips.previewLabel);
                                    MGUI.SliderMinMax01(_RoughRemapMin, _RoughRemapMax, Tips.remapLabel, 1);
                                    me.ShaderProperty(_RoughLightness, Tips.lightnessLabel);
                                    me.ShaderProperty(_RoughIntensity, Tips.intensityLabel);
                                    me.ShaderProperty(_RoughContrast, Tips.contrastLabel);
                                });
                                MGUI.ToggleGroupEnd();
                            });
                        }
                        Foldouts.EndFoldout();
                    }

                    // Smoothness Filtering (for specular)
                    else {
                        if (Foldouts.DoFoldout(foldouts, mat, me, _SmoothnessFiltering, "Smoothness Filter", Foldouts.Style.ThinToggle)) {
                            MGUI.PropertyGroupParent(() => {
                                MGUI.ToggleGroup(_SmoothnessFiltering.floatValue == 0);
                                MGUI.PropertyGroup(()=>{
                                    me.ShaderProperty(_PreviewSmooth, Tips.previewLabel);
                                    MGUI.SliderMinMax01(_SmoothRemapMin, _SmoothRemapMax, Tips.remapLabel, 1);
                                    me.ShaderProperty(_SmoothLightness, Tips.lightnessLabel);
                                    me.ShaderProperty(_SmoothIntensity, Tips.intensityLabel);
                                    me.ShaderProperty(_SmoothContrast, Tips.contrastLabel);
                                    
                                });
                                MGUI.ToggleGroupEnd();
                            });
                        }
                        Foldouts.EndFoldout();
                    }

                    
                    if (Foldouts.DoFoldout(foldouts, mat, me, _AOFiltering, "Occlusion Filter", Foldouts.Style.ThinToggle)) {
                        MGUI.PropertyGroupParent(() => {
                            MGUI.ToggleGroup(_AOFiltering.floatValue == 0);
                            MGUI.PropertyGroup(()=>{
                                me.ShaderProperty(_PreviewAO, Tips.previewLabel);
                                me.TexturePropertySingleLine(Tips.tintLabel, _AOTintTex, _AOTint);
                                MGUI.SliderMinMax01(_AORemapMin, _AORemapMax, Tips.remapLabel, 1);
                                me.ShaderProperty(_AOLightness, Tips.lightnessLabel);
                                me.ShaderProperty(_AOIntensity, Tips.intensityLabel);
                                me.ShaderProperty(_AOContrast, Tips.contrastLabel);
                                
                            });
                            MGUI.ToggleGroupEnd();
                        });
                    }
                    Foldouts.EndFoldout();

                    // Height Filtering
                    if (Foldouts.DoFoldout(foldouts, mat, me, _HeightFiltering, "Height Filter", Foldouts.Style.ThinToggle)) {
                        MGUI.PropertyGroupParent(() => {
                            MGUI.ToggleGroup(_HeightFiltering.floatValue == 0);
                            MGUI.PropertyGroup(()=>{
                                me.ShaderProperty(_PreviewHeight, Tips.previewLabel);
                                MGUI.SliderMinMax01(_HeightRemapMin, _HeightRemapMax, Tips.remapLabel, 1);
                                me.ShaderProperty(_HeightLightness, Tips.lightnessLabel);
                                me.ShaderProperty(_HeightIntensity, Tips.intensityLabel);
                                me.ShaderProperty(_HeightContrast, Tips.contrastLabel);
                            });
                            MGUI.ToggleGroupEnd();
                        });
                    }
                    Foldouts.EndFoldout();
                    
                    // Base Color Dissolve
                    if (Foldouts.DoFoldout(foldouts, mat, me, _BCDissolveToggle, "Base Color Dissolve", Foldouts.Style.ThinToggle)) {
                        MGUI.PropertyGroupParent(() => {
                            MGUI.ToggleGroup(_BCDissolveToggle.floatValue == 0);
                            MGUI.PropertyGroup(()=>{
                                me.TexturePropertySingleLine(Tips.baseColor2Label, _MainTex2, _BCColor);
                                MGUI.TextureSO(me, _MainTex2, _MainTex2.textureValue);
                                me.TexturePropertySingleLine(Tips.dissolveTexLabel, _BCNoiseTex, _BCDissolveStr);
                                MGUI.TextureSO(me, _BCNoiseTex, _BCNoiseTex.textureValue);
                                me.ShaderProperty(_BCRimCol, Tips.rimColorLabel);
                                me.ShaderProperty(_BCRimWidth, Tips.rimWidthLabel);
                            });
                            MGUI.ToggleGroupEnd();
                        });
                    }
                    Foldouts.EndFoldout();
                    MGUI.Space6();
                }
                Foldouts.EndFoldout();

                // -----------------
                // Shading
                // -----------------

                if (Foldouts.DoFoldout(foldouts, mat, "Shading", Foldouts.Style.Standard)) {
                    MGUI.Space6();

                    // Lighting
                    if (Foldouts.DoFoldout(foldouts, mat, "Lighting", Foldouts.Style.Thin)) {
                        bool openLit = _LightingModel.floatValue == 1;
                        MGUI.Space2();
                        if (Foldouts.DoFoldout(foldouts, mat, "General", Foldouts.Style.ThinShort)) {
                            MGUI.PropertyGroupParent(()=>{
                                MGUI.PropertyGroup(()=>{
                                    me.ShaderProperty(_LightingModel, Tips.lightingModelLabel);
                                    me.ShaderProperty(_LightSaturation, Tips.lightSaturationLabel);
                                    if (openLit){
                                        me.ShaderProperty(_DisneyDiffuse, Tips.disneyDiffuseLabel);
                                        me.ShaderProperty(_MinBrightness, Tips.minBrightnessLabel);
                                        me.ShaderProperty(_MaxBrightness, Tips.maxBrightnessLabel);
                                    }
                                    MGUI.Vector3FieldToggle(Tips.staticLightDirToggleLabel, _StaticLightDirToggle, _StaticLightDir);
                                    me.ShaderProperty(_ColorPreservation, Tips.colorPreservationLabel);
                                    MGUI.ToggleGroup(!_OcclusionMap.textureValue && workflow != 3);
                                    me.ShaderProperty(_DirectAO, Tips.directAOLabel);
                                    me.ShaderProperty(_IndirectAO, Tips.indirectAOLabel);
                                    MGUI.ToggleGroupEnd();
                                    if (!_OcclusionMap.textureValue && workflow < 3){
                                        GUILayout.Space(-32);
                                        GUIStyle f = new GUIStyle(EditorStyles.boldLabel);
                                        f.fontSize = 10;
                                        Rect r = EditorGUILayout.GetControlRect();
                                        r.x += EditorGUIUtility.labelWidth+21f;
                                        GUI.Label(r, "Requires Occlusion Map", f);
                                        MGUI.Space10();
                                    }
                                });
                            });
                        }
                        Foldouts.EndFoldout();

                        if (!openLit){
                            if (Foldouts.DoFoldout(foldouts, mat, "Diffuse Shading", Foldouts.Style.ThinShort)) {
                                MGUI.PropertyGroupParent(()=>{
                                    MGUI.PropertyGroup(()=>{
                                        me.ShaderProperty(_DisneyDiffuse, Tips.disneyDiffuseLabel);
                                        me.ShaderProperty(_SHStr, Tips.shStrLabel);
                                        MGUI.ToggleGroup(_SHStr.floatValue == 0);
                                        me.ShaderProperty(_NonlinearSHToggle, Tips.nonlinearSHToggleLabel);
                                        MGUI.ToggleGroupEnd();
                                    });
                                });
                            }
                            Foldouts.EndFoldout();
                        }

                        if (Foldouts.DoFoldout(foldouts, mat, "Realtime Light", Foldouts.Style.ThinShort)) {
                            MGUI.PropertyGroupParent(()=>{
                                MGUI.PropertyGroup(()=>{
                                    if (!openLit){
                                        me.ShaderProperty(_RTDirectCont, Tips.rtDirectContLabel);
                                        me.ShaderProperty(_RTIndirectCont, Tips.rtIndirectContLabel);
                                    }
                                    me.ShaderProperty(_VLightCont, Tips.vLightContLabel);
                                    me.ShaderProperty(_AddCont, Tips.addContLabel);
                                    me.ShaderProperty(_ClampAdditive, Tips.clampAdditiveLabel);
                                });
                            });
                        }
                        Foldouts.EndFoldout();

                        if (!openLit){
                            if (Foldouts.DoFoldout(foldouts, mat, "Baked Light", Foldouts.Style.ThinShort)) {
                                MGUI.PropertyGroupParent(()=>{
                                    MGUI.PropertyGroup(()=>{
                                        me.ShaderProperty(_DirectCont, Tips.directContLabel);
                                        me.ShaderProperty(_IndirectCont, Tips.indirectContLabel);
                                    });
                                });
                            }
                            Foldouts.EndFoldout();
                        }
                        MGUI.Space2();
                    }
                    Foldouts.EndFoldout();

                    // Shadows
                    if (Foldouts.DoFoldout(foldouts, mat, me, _ShadowToggle, "Shadows", Foldouts.Style.ThinToggle)) {
                        MGUI.ToggleGroup(_ShadowToggle.floatValue == 0);
                        MGUI.PropertyGroupParent(()=>{
                            MGUI.PropertyGroup(()=>{
                                me.ShaderProperty(_ShadowConditions, Tips.shadowConditionsLabel);
                            });
                        });
                        if (Foldouts.DoFoldout(foldouts, mat, me, _ToonRampToggle, "Toon Ramp", Foldouts.Style.ThinShortToggle)) {
                            MGUI.PropertyGroupParent(()=>{
                                MGUI.ToggleGroup(_ToonRampToggle.floatValue == 0);
                                MGUI.PropertyGroup(()=>{
                                    me.ShaderProperty(_ShadowMode, Tips.modeLabel);
                                    me.ShaderProperty(_ShadowStr, Tips.strengthLabel);
                                    me.ShaderProperty(_DitheredShadows, Tips.ditheringLabel);
                                    me.TexturePropertySingleLine(Tips.detailShadowMapLabel, _DetailShadowMap);
                                });
                                if (_ShadowMode.floatValue == 0){
                                    MGUI.PropertyGroup(()=>{
                                        me.ShaderProperty(_ShadowTint, Tips.tintLabel);
                                        me.ShaderProperty(_RampWidth0, Tips.ramp1Label);
                                        me.ShaderProperty(_RampWidth1, Tips.ramp2Label);
                                        me.ShaderProperty(_RampWeight, Tips.rampBlendLabel);
                                        me.ShaderProperty(_RampPos, Tips.offsetLabel);
                                    });
                                }
                                else if (_ShadowMode.floatValue == 1){
                                    MGUI.PropertyGroup(() => {
                                        me.TexturePropertySingleLine(Tips.shadowRampLabel, _ShadowRamp);
                                        GUILayout.Space(-19);
                                        EditorGUI.BeginChangeCheck();
                                        EditorGUILayout.PropertyField(colorGradient, Tips.blankLabel);
                                        if (EditorGUI.EndChangeCheck()){
                                            serializedGradient.ApplyModifiedProperties();
                                            GradientToTexture(ref rampTex);
                                        }
                                        if (MGUI.SimpleButton("Apply", MGUI.GetPropertyWidth(), EditorGUIUtility.labelWidth)){
                                            byte[] encodedTex = rampTex.EncodeToPNG();
                                            string rampPath = TexturePacker.GetSavePath(mat, "_ShadowRamp");
                                            MGUI.WriteBytes(encodedTex, rampPath);
                                            AssetDatabase.ImportAsset(rampPath);

                                            TextureImporter importer = (TextureImporter) AssetImporter.GetAtPath(rampPath);
                                            importer.wrapMode = TextureWrapMode.Clamp;
                                            importer.mipmapEnabled = false;
                                            importer.SaveAndReimport();

                                            _ShadowRamp.textureValue = (Texture)EditorGUIUtility.Load(rampPath);
                                        }
                                    });
                                }
                                MGUI.ToggleGroupEnd();
                            });
                        }
                        Foldouts.EndFoldout();

                        if (Foldouts.DoFoldout(foldouts, mat, me, _RealtimeShadowToggle, "Realtime", Foldouts.Style.ThinShortToggle)) {
                            MGUI.PropertyGroupParent(()=>{
                                MGUI.ToggleGroup(_RealtimeShadowToggle.floatValue == 0);
                                MGUI.PropertyGroup( () => {
                                    me.ShaderProperty(_DirShadowStr, Tips.dirShadowsLabel);
                                    me.ShaderProperty(_PointShadowStr, Tips.pointShadowsLabel);
                                    me.ShaderProperty(_SpotShadowStr, Tips.spotShadowsLabel);
                                });
                                MGUI.PropertyGroup( () => {
                                    MGUI.ToggleGroup(_ToonRampToggle.floatValue == 0);
                                    me.ShaderProperty(_DirShadowToon, Tips.dirToonRampLabel);
                                    me.ShaderProperty(_PointShadowToon, Tips.pointToonRampLabel);
                                    me.ShaderProperty(_SpotShadowToon, Tips.spotToonRampLabel);
                                    MGUI.ToggleGroupEnd();
                                    me.ShaderProperty(_AttenSmoothing, Tips.attenSmoothingLabel);
                                    if (_AttenSmoothing.floatValue == 1)
                                        me.ShaderProperty(_AttenSmoothingNormalMap, Tips.attenSmoothingNormalMapLabel);
                                });
                                MGUI.ToggleGroupEnd();
                            });
                        }
                        Foldouts.EndFoldout();
                        MGUI.ToggleGroupEnd();
                        MGUI.Space2();
                    }
                    Foldouts.EndFoldout();

                    // Reflections
                    if (Foldouts.DoFoldout(foldouts, mat, me, _ReflectionsToggle, "Reflections", Foldouts.Style.ThinToggle)) {
                        // SSR goes over either reflection mode, and mobile build targets compile it out
                        bool hasSSR = !mobile;
                        MGUI.PropertyGroupParent(() => {
                            MGUI.ToggleGroup(_ReflectionsToggle.floatValue == 0);
                            MGUI.PropertyGroup(()=>{
                                me.ShaderProperty(_Reflections, Tips.modeLabel);
                                me.TexturePropertySingleLine(_Reflections.floatValue == 0 ? Tips.fallbackCubemapLabel : Tips.cubemapLabel, _ReflCube, _LitCubemap);
                                MGUI.TexPropLabel(Tips.litCubemapLabel, 100, false);
                                me.ShaderProperty(_ReflCol, Tips.tintLabel);
                                me.ShaderProperty(_ReflectionStr, Tips.strengthLabel);
                                MGUI.ToggleFloat(me, Tips.useFresnelLabel, _FresnelToggle, _FresnelStrength);
                                MGUI.ToggleSlider(me, Tips.manualRoughnessLabel, _ReflUseRough, _ReflRough);
                                MGUI.ToggleIntSlider(me, Tips.steppingLabel, _ReflStepping, _ReflSteps);
                                me.ShaderProperty(_LightingBasedIOR, Tips.lightingBasedIORLabel);
                                if (hasSSR){
                                    MGUI.ToggleSlider(me, Tips.ssrLabel, _SSR, _Alpha);
                                    if (_SSR.floatValue == 1){
                                        MGUI.PropertyGroup(()=>{
                                            me.ShaderProperty(_EdgeFade, Tips.ssrEdgeFadeLabel);
                                            me.ShaderProperty(_SSRSteps, Tips.ssrStepsLabel);
                                            me.ShaderProperty(_VRSSR, Tips.enableInVRLabel);
                                        });
                                    }
                                }
                            });
                            MGUI.ToggleGroupEnd();
                        });
                        if (hasSSR && _SSR.floatValue == 1){
                            if (mat.renderQueue < 2501)
                                MGUI.DisplayInfo("SSR requires a render queue of 2501 or above to function correctly.");
                            MGUI.DisplayInfo("SSR can only be used on 1 material per scene/avatar.\n\nIt is also VERY expensive, please use it sparingly!");
                        }
                    }
                    Foldouts.EndFoldout();

                    // Specular Highlights
                    if (Foldouts.DoFoldout(foldouts, mat, me, _SpecularToggle, "Specular Highlights", Foldouts.Style.ThinToggle)) {
                        if (_Specular.floatValue == 2){
                            MGUI.Space6();
                            MGUI.DisplayInfo("Note: Use the Specular Blend mask in the masks tab to interpolate between GGX and Anisotropic");
                            MGUI.Space6();
                        }
                        MGUI.PropertyGroupParent(() => {
                            MGUI.ToggleGroup(_SpecularToggle.floatValue == 0);
                            MGUI.PropertyGroup(()=>{
                                me.ShaderProperty(_Specular, Tips.modeLabel);
                                me.ShaderProperty(_SpecCol, Tips.tintLabel);
                                if (_Specular.floatValue == 0){
                                    me.ShaderProperty(_SpecStr, Tips.strengthLabel);
                                    MGUI.ToggleSlider(me, Tips.manualRoughnessLabel, _SpecUseRough, _SpecRough);
                                    MGUI.ToggleSlider(me, Tips.specBiasOverrideLabel, _SpecBiasOverrideToggle, _SpecBiasOverride);
                                    MGUI.ToggleIntSlider(me, Tips.steppingLabel, _SharpSpecular, _SharpSpecStr);
                                    MGUI.SpaceN1();
                                    me.ShaderProperty(_RealtimeSpec, Tips.realtimeSpecLabel);
                                }
                                else if (_Specular.floatValue == 1){
                                    me.ShaderProperty(_AnisoStr, Tips.strengthLabel);
                                    me.ShaderProperty(_RealtimeSpec, Tips.realtimeSpecLabel);
                                    MGUI.ToggleIntSlider(me, Tips.steppingLabel, _SharpSpecular, _AnisoSteps);
                                    MGUI.SpaceN1();
                                }
                                else if (_Specular.floatValue == 3){
                                    me.ShaderProperty(_SpecStr, Tips.strengthLabel);
                                    me.ShaderProperty(_SpecBorder, Tips.specBorderLabel);
                                    me.ShaderProperty(_SpecBlur, Tips.specBlurLabel);
                                    MGUI.ToggleSlider(me, Tips.manualRoughnessLabel, _SpecUseRough, _SpecRough);
                                    me.ShaderProperty(_RealtimeSpec, Tips.realtimeSpecLabel);
                                }
                                else {
                                    me.ShaderProperty(_SpecStr, Tips.ggxStrengthLabel);
                                    me.ShaderProperty(_AnisoStr, Tips.anisoStrengthLabel);
                                    me.ShaderProperty(_RealtimeSpec, Tips.realtimeSpecLabel);
                                    me.ShaderProperty(_ManualSpecBright, Tips.manualSpecBrightLabel);
                                    me.ShaderProperty(_SharpSpecular, Tips.steppingLabel);
                                    if (_SharpSpecular.floatValue == 1){
                                        me.ShaderProperty(_SharpSpecStr, Tips.ggxStepsLabel);
                                        me.ShaderProperty(_AnisoSteps, Tips.anisoStepsLabel);
                                    }
                                }
                                if (_Specular.floatValue != 2){
                                    me.ShaderProperty(_ManualSpecBright, Tips.manualSpecBrightLabel);
                                }
                                if (_Specular.floatValue == 1 || _Specular.floatValue == 2){
                                    MGUI.PropertyGroup(() => {
                                        MGUI.SpaceN2();
                                        me.ShaderProperty(_AnisoAngleY, Tips.layer1ThicknessLabel);
                                        me.ShaderProperty(_AnisoLayerY, Tips.layer2ThicknessLabel);
                                        me.ShaderProperty(_AnisoLayerStr, Tips.layerBlendLabel);
                                        me.ShaderProperty(_AnisoLerp, Tips.lerpBlendLabel);
                                        MGUI.SpaceN2();
                                    });
                                    MGUI.PropertyGroup(() => {
                                        MGUI.SpaceN2();
                                        me.ShaderProperty(_RippleStrength, Tips.hairStrengthLabel);
                                        me.ShaderProperty(_RippleFrequency, Tips.hairDensityLabel);
                                        me.ShaderProperty(_RippleAmplitude, Tips.hairIntensityLabel);
                                        me.ShaderProperty(_RippleContinuity, Tips.hairContinuityLabel);
                                        MGUI.SpaceN2();
                                    });
                                }
                            });
                            MGUI.ToggleGroupEnd();
                        });
                    }
                    Foldouts.EndFoldout();

                    // Matcap
                    if (Foldouts.DoFoldout(foldouts, mat, me, _MatcapToggle, "Matcap", Foldouts.Style.ThinToggle)) {
                        MGUI.ToggleGroup(_MatcapToggle.floatValue == 0);
                        MGUI.Space2();
                        if (Foldouts.DoFoldout(foldouts, mat, "Primary Matcap", Foldouts.Style.ThinShort)) {
                            MGUI.PropertyGroupParent(() => {
                                MGUI.PropertyGroup(() => {
                                    me.TexturePropertySingleLine(Tips.matcapLabel, _Matcap, _MatcapColor, _MatcapBlending);
                                    MGUI.TexPropLabel(Tips.blendingLabel, blendingLabelPos, true);
                                    if (_Matcap.textureValue){
                                        MGUI.TextureSO(me, _Matcap);
                                    };
                                    me.TexturePropertySingleLine(Tips.matcapNormalLabel, _MatcapNormal0, _MatcapNormal0Str);
                                    if (_MatcapNormal0.textureValue){
                                        MGUI.TextureSOScroll(me, _MatcapNormal0, _MatcapNormal0Scroll);
                                    };
                                    MGUI.ToggleGroup(_MatcapNormal0.textureValue == false);
                                    me.ShaderProperty(_MatcapNormal0Mix, Tips.matcapNormalMixLabel);
                                    MGUI.ToggleGroupEnd();
                                    MGUI.SpaceN2();
                                });
                                MGUI.PropertyGroup(() => {
                                    MGUI.SpaceN2();
                                    me.ShaderProperty(_MatcapStr, Tips.strengthLabel);
                                    MGUI.ToggleSlider(me, Tips.manualRoughnessLabel, _MatcapUseRough, _MatcapRough);

                                    me.ShaderProperty(_UnlitMatcap, Tips.unlitLabel);
                                    me.ShaderProperty(_MatcapCenter, Tips.noDepthInVRLabel);
                                    MGUI.SpaceN2();
                                });
                            });
                        }
                        Foldouts.EndFoldout();

                        if (Foldouts.DoFoldout(foldouts, mat, "Secondary Matcap", Foldouts.Style.ThinShort)) {
                            MGUI.PropertyGroupParent(()=>{
                                MGUI.PropertyGroup(() => {
                                    me.TexturePropertySingleLine(Tips.matcapLabel, _Matcap1, _MatcapColor1, _MatcapBlending1);
                                    MGUI.TexPropLabel(Tips.blendingLabel, blendingLabelPos, true);
                                    if (_Matcap1.textureValue){
                                        MGUI.TextureSO(me, _Matcap1);
                                    }
                                    me.TexturePropertySingleLine(Tips.matcapNormalLabel, _MatcapNormal1, _MatcapNormal1Str);
                                    if (_MatcapNormal1.textureValue){
                                        MGUI.TextureSOScroll(me, _MatcapNormal1, _MatcapNormal1Scroll);
                                    };
                                    MGUI.ToggleGroup(_MatcapNormal1.textureValue == false);
                                    me.ShaderProperty(_MatcapNormal1Mix, Tips.matcapNormalMixLabel);
                                    MGUI.ToggleGroupEnd();
                                    MGUI.SpaceN2();
                                });
                                MGUI.PropertyGroup(() => {
                                    MGUI.SpaceN2();
                                    me.ShaderProperty(_MatcapStr1, Tips.strengthLabel);
                                    MGUI.ToggleSlider(me, Tips.manualRoughnessLabel, _MatcapUseRough1, _MatcapRough1);
                                    me.ShaderProperty(_UnlitMatcap1, Tips.unlitLabel);
                                    me.ShaderProperty(_MatcapCenter1, Tips.noDepthInVRLabel);
                                    MGUI.ToggleGroupEnd();
                                    MGUI.SpaceN2();
                                });
                            });
                        }
                        Foldouts.EndFoldout();
                        MGUI.ToggleGroupEnd();
                        MGUI.Space2();
                    }
                    Foldouts.EndFoldout();

                    // Subsurface Scattering
                    if (Foldouts.DoFoldout(foldouts, mat, me, _Subsurface, "Subsurface Scattering", Foldouts.Style.ThinToggle)) {
                        MGUI.PropertyGroupParent(() => {
                            MGUI.ToggleGroup(_Subsurface.floatValue == 0);
                            MGUI.PropertyGroup(()=>{
                                me.TexturePropertySingleLine(Tips.thicknessMapLabel, _ThicknessMap, _ThicknessMapPower);
                                me.TexturePropertySingleLine(Tips.colorLabel, _ScatterTex, _ScatterCol, _ScatterBaseColorTint);
                                MGUI.TexPropLabel(Tips.baseColorTintLabel, 150, true);
                                me.ShaderProperty(_ScatterWrap, Tips.scatterWrapLabel);
                            });
                            MGUI.PropertyGroup(()=>{
                                me.ShaderProperty(_ScatterIntensity, Tips.scatterDirectLabel);
                                me.ShaderProperty(_ScatterAmbient, Tips.scatterAmbientLabel);
                                me.ShaderProperty(_ScatterShadow, Tips.scatterShadowLabel);
                                me.ShaderProperty(_ScatterDirectionality, Tips.scatterDirectionalityLabel);
                                if (_ScatterDirectionality.floatValue > 0){
                                    me.ShaderProperty(_ScatterPow, Tips.scatterPowLabel);
                                    me.ShaderProperty(_ScatterDist, Tips.scatterDistLabel);
                                }
                            });
                            MGUI.ToggleGroupEnd();
                        });
                    }
                    Foldouts.EndFoldout();

                    // Rim
                    if (Foldouts.DoFoldout(foldouts, mat, me, _RimLighting, "Basic Rim", Foldouts.Style.ThinToggle)) {
                        MGUI.PropertyGroupParent(() => {
                            MGUI.ToggleGroup(_RimLighting.floatValue == 0);
                            MGUI.PropertyGroup(()=>{
                                me.TexturePropertySingleLine(Tips.colorLabel, _RimTex, _RimCol, _RimBlending);
                                MGUI.TexPropLabel(Tips.blendingLabel, blendingLabelPos, true);
                                MGUI.TextureSOScroll(me, _RimTex, _RimScroll, _RimTex.textureValue);
                                me.ShaderProperty(_RimStr, Tips.strengthLabel);
                                me.ShaderProperty(_RimWidth, Tips.widthLabel);
                                me.ShaderProperty(_RimEdge, Tips.sharpnessLabel);
                                me.ShaderProperty(_UnlitRim, Tips.unlitLabel);
                            });
                            MGUI.ToggleGroupEnd();
                        });
                    }
                    Foldouts.EndFoldout();

                    // Environment Rim
                    if (Foldouts.DoFoldout(foldouts, mat, me, _EnvironmentRim, "Environment Rim", Foldouts.Style.ThinToggle)) {
                        MGUI.PropertyGroupParent(() => {
                            MGUI.ToggleGroup(_EnvironmentRim.floatValue == 0);
                            MGUI.PropertyGroup(()=>{
                                me.ShaderProperty(_ERimBlending, Tips.blendingLabel);
                                me.ShaderProperty(_ERimTint, Tips.tintLabel);
                                me.ShaderProperty(_ERimStr, Tips.strengthLabel);
                                me.ShaderProperty(_ERimWidth, Tips.widthLabel);
                                me.ShaderProperty(_ERimEdge, Tips.sharpnessLabel);
                                MGUI.ToggleSlider(me, Tips.manualRoughnessLabel, _ERimUseRough, _ERimRoughness);
                            });
                            MGUI.ToggleGroupEnd();
                        });
                    }
                    Foldouts.EndFoldout();

                    if (!mobile){
                        if (Foldouts.DoFoldout(foldouts, mat, me, _Refraction, "Refraction", Foldouts.Style.ThinToggle)) {
                            MGUI.PropertyGroupParent(()=>{
                                MGUI.ToggleGroup(_Refraction.floatValue == 0);
                                MGUI.PropertyGroup(() => {
                                    me.ShaderProperty(_RefractionTint, Tips.tintLabel);
                                    me.ShaderProperty(_RefractionIOR, Tips.iorLabel);
                                    me.ShaderProperty(_RefractionOpac, Tips.opacityLabel);
                                    MGUI.ToggleSlider(me, Tips.chromaticAberrationLabel, _RefractionCA, _RefractionCAStr);
                                    MGUI.ToggleSlider(me, Tips.blurLabel, _RefractionBlur, _RefractionBlurStrength);
                                    if (_RefractionBlur.floatValue != 0){
                                        me.ShaderProperty(_RefractionBlurSamples, Tips.samplesLabel);
                                        me.ShaderProperty(_RefractionBlurDepthAware, Tips.depthAwareLabel);
                                        me.ShaderProperty(_RefractionBlurRough, Tips.useRoughnessLabel);
                                    }
                                    me.ShaderProperty(_UnlitRefraction, Tips.unlitLabel);
                                
                                });
                                MGUI.PropertyGroup(() => {
                                    me.TexturePropertySingleLine(Tips.dissolveMaskLabel, _RefractionDissolveMask, _RefractionDissolveMaskStr);
                                    MGUI.TextureSOScroll(me, _RefractionDissolveMask, _RefractionDissolveMaskScroll);
                                });
                                MGUI.ToggleGroupEnd();
                            });
                        }
                        Foldouts.EndFoldout();
                    }

                    // Iridescence
                    if (Foldouts.DoFoldout(foldouts, mat, me, _Iridescence, "Iridescence", Foldouts.Style.ThinToggle)) {
                        MGUI.PropertyGroupParent(()=>{
                            MGUI.ToggleGroup(_Iridescence.floatValue == 0);
                            MGUI.PropertyGroup( () => {
                                me.ShaderProperty(_IridescenceMode, Tips.modeLabel);
                                me.TexturePropertySingleLine(Tips.maskLabel, _IridescenceMask);
                                if (_IridescenceMode.floatValue == 1){
                                    me.TexturePropertySingleLine(Tips.shadowRampLabel, _IridescenceRamp);
                                    GUILayout.Space(-19);
                                    EditorGUI.BeginChangeCheck();
                                    EditorGUILayout.PropertyField(iridescenceColorGradient, Tips.blankLabel);
                                    if (EditorGUI.EndChangeCheck()){
                                        iridescenceSerializedGradient.ApplyModifiedProperties();
                                        IridescenceGradientToTexture(ref iridescenceRampTex);
                                    }
                                    if (MGUI.SimpleButton("Apply", MGUI.GetPropertyWidth(), EditorGUIUtility.labelWidth)){
                                        byte[] iridescenceEncodedTex = iridescenceRampTex.EncodeToPNG();
                                        string iridescenceRampPath = TexturePacker.GetSavePath(mat, "_IridescenceRamp");
                                        MGUI.WriteBytes(iridescenceEncodedTex, iridescenceRampPath);
                                        AssetDatabase.ImportAsset(iridescenceRampPath);
                                        
                                        TextureImporter importer = (TextureImporter) AssetImporter.GetAtPath(iridescenceRampPath);
                                        importer.wrapMode = TextureWrapMode.Clamp;
                                        importer.mipmapEnabled = false;
                                        importer.SaveAndReimport();
                                        
                                        _IridescenceRamp.textureValue = (Texture)EditorGUIUtility.Load(iridescenceRampPath);
                                    }
                                }
                                me.ShaderProperty(_IridescenceStrength, Tips.strengthLabel);
                                if (_IridescenceMode.floatValue == 0){
                                    me.ShaderProperty(_IridescenceWidth, Tips.widthLabel);
                                    me.ShaderProperty(_IridescenceEdge, Tips.sharpnessLabel);
                                }
                            });
                            MGUI.ToggleGroupEnd();
                        });
                    }
                    Foldouts.EndFoldout();

                    // Normals
                    if (Foldouts.DoFoldout(foldouts, mat, "Normals", Foldouts.Style.Thin)) {
                        MGUI.PropertyGroupParent(() => {
                            MGUI.PropertyGroup(()=>{
                                me.ShaderProperty(_HardenNormals, Tips.hardEdgesLabel);
                                me.ShaderProperty(_ClearCoat, Tips.clearCoatLabel);
                                me.ShaderProperty(_GSAA, Tips.gsaaLabel);
                                me.ShaderProperty(_FlipBackfaceNormals, Tips.uberFlipBackfaceNormalsLabel);
                            });
                        });
                    }
                    Foldouts.EndFoldout();

                    // Light volumes
                    if (Foldouts.DoFoldout(foldouts, mat, me, _LightVolumesToggle, "Light Volumes", Foldouts.Style.ThinToggle)) {
                        MGUI.ToggleGroup(_LightVolumesToggle.floatValue == 0);
                        MGUI.PropertyGroupParent(() => {
                            MGUI.PropertyGroup(() => {
                                me.ShaderProperty(_LightVolumeStrength, Tips.strengthLabel);
                                MGUI.PopupFloat(me, Tips.lightVolumeSpecModeLabel, _LightVolumeSpecularity, _LightVolumeSpecularityStrength, Tips.lightVolumeSpecModes);
                                me.ShaderProperty(_LightVolumeBias, Tips.lightVolumeBiasLabel);
                            });
                        });
                        MGUI.ToggleGroupEnd();
                    }
                    Foldouts.EndFoldout();
                    MGUI.Space6();
                }
                Foldouts.EndFoldout();
            }
            else {
                if (Foldouts.DoFoldout(foldouts, mat, me, _MaskingToggle, "Masks ", Foldouts.Style.StandardToggle)) {
                    MGUI.PropertyGroupParent(()=>{
                        MGUI.ToggleGroup(_MaskingToggle.floatValue == 0);
                        if (_MaskingMode.floatValue != 1){
                            MGUI.PropertyGroup(() => {
                                me.ShaderProperty(_MaskingMode, Tips.modeLabel);
                                me.TexturePropertySingleLine(Tips.emissLabel, _EmissMask);
                                me.TexturePropertySingleLine(Tips.emissPulseLabel, _PulseMask);
                                me.TexturePropertySingleLine(Tips.filterLabel, _FilterMask);	
                                me.TexturePropertySingleLine(Tips.olThickLabel, _OutlineMask);
                            });
                        }
                        else if (_MaskingMode.floatValue == 1){
                            MGUI.PropertyGroup(() => {
                                me.ShaderProperty(_MaskingMode, Tips.modeLabel);
                                me.TexturePropertySingleLine(Tips.packedMaskLabel, _PackedMask3);
                                GUILayout.Label("Red:	Emission\nGreen:	Emission Pulse\nBlue:	Filtering\nAlpha:	Outline Thickness");
                            });
                        }
                        MGUI.ToggleGroupEnd();
                    });
                }
                Foldouts.EndFoldout();
            }
            
            // -----------------
            // Emission
            // -----------------
            if (Foldouts.DoFoldout(foldouts, mat, me, _EmissionToggle, "Emission", Foldouts.Style.StandardToggle)) {
                MGUI.ToggleGroup(_EmissionToggle.floatValue == 0);
                MGUI.PropertyGroupParent(()=>{
                    MGUI.PropertyGroup(() => {
                        me.TexturePropertySingleLine(Tips.emissTexLabel, _EmissionMap, _EmissionColor, _EmissIntensity);
                        MGUI.TexPropLabel(Tips.intensityLabel, 111, true);
                        me.ShaderProperty(_EmissBlending, Tips.blendingLabel);
                        me.ShaderProperty(_EmissUVSet, Tips.uvSetLabel);
                        MGUI.TextureSOScroll(me, _EmissionMap, _EmissScroll);
                        me.ShaderProperty(_EmissRotSpeed, Tips.rotationSpeedLabel);
                    });
                    MGUI.PropertyGroup(() => {
                        me.TexturePropertySingleLine(Tips.emissTexLabel, _EmissionMap2, _EmissionColor2, _EmissIntensity2);
                        MGUI.TexPropLabel(Tips.intensityLabel, 111, true);
                        me.ShaderProperty(_EmissBlending2, Tips.blendingLabel);
                        me.ShaderProperty(_EmissUVSet2, Tips.uvSetLabel);
                        MGUI.TextureSOScroll(me, _EmissionMap2, _EmissScroll2);
                        me.ShaderProperty(_EmissRotSpeed2, Tips.rotationSpeedLabel);
                    });
                });
                if (Foldouts.DoFoldout(foldouts, mat, me, _ReactToggle, "Light Reactivity", Foldouts.Style.ThinToggle)) {
                    MGUI.PropertyGroupParent(()=>{
                        MGUI.ToggleGroup(_ReactToggle.floatValue == 0);
                        MGUI.PropertyGroup(() => {
                            me.ShaderProperty(_UseShadowsForLREmiss, Tips.includeShadowsLabel);
                            me.ShaderProperty(_CrossMode, Tips.crossModeLabel);
                            MGUI.ToggleGroup(_CrossMode.floatValue == 0);
                            me.ShaderProperty(_ReactThresh, Tips.reactThreshLabel);
                            me.ShaderProperty(_Crossfade, Tips.crossFadeLabel);
                            MGUI.ToggleGroupEnd();
                        });
                        MGUI.ToggleGroupEnd();
                    });
                }
                Foldouts.EndFoldout();

                if (Foldouts.DoFoldout(foldouts, mat, me, _PulseToggle, "Pulse", Foldouts.Style.ThinToggle)) {
                    MGUI.PropertyGroupParent(()=>{
                        MGUI.ToggleGroup(_PulseToggle.floatValue == 0);
                        MGUI.PropertyGroup(() => {
                            me.ShaderProperty(_PulseWaveform, Tips.waveformLabel);
                            me.ShaderProperty(_PulseStr, Tips.strengthLabel);
                            me.ShaderProperty(_PulseSpeed, Tips.speedLabel);
                        });
                        MGUI.ToggleGroupEnd();
                    });
                }
                Foldouts.EndFoldout();
                MGUI.ToggleGroupEnd();
                MGUI.Space6();
            }
            Foldouts.EndFoldout();
                
            // -----------------
            // Filters
            // -----------------
            if (Foldouts.DoFoldout(foldouts, mat, me, _Filtering, "Filtering", Foldouts.Style.StandardToggle)) {
                MGUI.PropertyGroupParent(()=>{
                    MGUI.ToggleGroup(_Filtering.floatValue == 0);
                    MGUI.PropertyGroup(() => {
                        me.ShaderProperty(_TeamFiltering, Tips.colorMaskingLabel);
                        me.ShaderProperty(_PostFiltering, Tips.postFilteringLabel);
                        me.ShaderProperty(_Invert, Tips.invertLabel);
                        
                    });
                    MGUI.PropertyGroup(()=>{
                        me.ShaderProperty(_HueMode, Tips.hueModeLabel);
                        me.ShaderProperty(_MonoTint, Tips.monoTintLabel);
                        me.ShaderProperty(_AutoShift, Tips.autoHueShiftLabel);
                        if (_AutoShift.floatValue == 0)
                            me.ShaderProperty(_Hue, Tips.hueLabel);
                        else
                            me.ShaderProperty(_AutoShiftSpeed, Tips.shiftSpeedLabel);
                    });
                    MGUI.PropertyGroup(() => {
                        me.ShaderProperty(_Tonemapping, Tips.tonemappingLabel);
                        MGUI.Vector3FieldRGB(_RGB, Tips.rgbMultiplierLabel);
                        me.ShaderProperty(_Saturation, Tips.saturationLabel);
                        me.ShaderProperty(_Brightness, Tips.brightnessLabel);
                        me.ShaderProperty(_Contrast, Tips.contrastLabel);
                        me.ShaderProperty(_HDR, Tips.hdrLabel);
                    });
                    if (_TeamFiltering.floatValue == 1){
                        MGUI.PropertyGroup(() => {
                            me.TexturePropertySingleLine(Tips.colorMaskLabel, _TeamColorMask);
                            me.ShaderProperty(_TeamColor0, Tips.redChannelLabel);
                            me.ShaderProperty(_TeamColor1, Tips.greenChannelLabel);
                            me.ShaderProperty(_TeamColor2, Tips.blueChannelLabel);
                            me.ShaderProperty(_TeamColor3, Tips.alphaChannelLabel);
                        });
                    }
                    MGUI.ToggleGroupEnd();
                });
            }
            Foldouts.EndFoldout();

            // -----------------
            // Flipbook
            // -----------------
            if (Foldouts.DoFoldout(foldouts, mat, "Flipbook", Foldouts.Style.Standard)) {
                MGUI.Space6();
                if (Foldouts.DoFoldout(foldouts, mat, me, _EnableSpritesheet, "Primary Layer", Foldouts.Style.ThinToggle)) {
                    MGUI.PropertyGroupParent(()=>{
                        MGUI.ToggleGroup(_EnableSpritesheet.floatValue == 0);
                        MGUI.PropertyGroup(() => {
                            me.ShaderProperty(_SpritesheetMode0, Tips.modeLabel);
                            if (_SpritesheetMode0.floatValue == 1)
                                me.TexturePropertySingleLine(Tips.spriteSheetLabel, _Spritesheet, _SpritesheetCol, _SpritesheetBlending);
                            else
                                me.TexturePropertySingleLine(Tips.flipbookAssetLabel, _Flipbook0, _SpritesheetCol, _SpritesheetBlending);
                            MGUI.TexPropLabel(Tips.blendingLabel, blendingLabelPos, true);
                            me.ShaderProperty(_SpritesheetBrightness, Tips.brightnessLabel);
                            me.ShaderProperty(_UnlitSpritesheet, Tips.unlitLabel);
                            me.ShaderProperty(_UseSpritesheetAlpha, Tips.useAlphaLabel);
                            if (_SpritesheetMode0.floatValue == 1){
                                MGUI.Vector2Field(_RowsColumns, Tips.columnsRowsLabel);
                                MGUI.Vector2Field(_FrameClipOfs, Tips.frameSizeLabel);
                            }
                            else {
                                me.ShaderProperty(_Flipbook0ClipEdge, Tips.clipEdgeLabel);
                            }
                            MGUI.Vector2Field(_SpritesheetPos, Tips.positionLabel);
                            MGUI.Vector2Field(_SpritesheetScale, Tips.scaleLabel);
                            MGUI.Vector2Field(_Flipbook0Scroll, Tips.scrollingLabel);
                            me.ShaderProperty(_SpritesheetRot, Tips.rotationLabel);
                            MGUI.ToggleGroup(_ManualScrub.floatValue == 1);
                            me.ShaderProperty(_FPS, Tips.speedLabel);
                            MGUI.ToggleGroupEnd();
                            float frameCount0 = (_RowsColumns.vectorValue.x * _RowsColumns.vectorValue.y)-1;
                            if (_SpritesheetMode0.floatValue == 0 && _Flipbook0.textureValue){
                                Texture2DArray t2da0 = (Texture2DArray)_Flipbook0.textureValue;
                                frameCount0 = t2da0.depth;
                            }
                            MGUI.CustomToggleSlider(Tips.frameLabel, _ManualScrub, _ScrubPos, 0f, frameCount0);
                            if (_ManualScrub.floatValue == 1 && _RowsColumns.vectorValue.x == 0 && _RowsColumns.vectorValue.y == 0 && _SpritesheetMode0.floatValue == 1)
                                MGUI.DisplayWarning("Manual frame scrubbing will not behave correctly when rows and columns are both set to 0.");
                        });
                        MGUI.ToggleGroupEnd();
                    });
                }
                Foldouts.EndFoldout();

                if (Foldouts.DoFoldout(foldouts, mat, me, _EnableSpritesheet1, "Secondary Layer", Foldouts.Style.ThinToggle)) {
                    MGUI.PropertyGroupParent(()=>{
                        MGUI.ToggleGroup(_EnableSpritesheet1.floatValue == 0);
                        MGUI.PropertyGroup(() => {
                            me.ShaderProperty(_SpritesheetMode1, Tips.modeLabel);
                            if (_SpritesheetMode1.floatValue == 1)
                                me.TexturePropertySingleLine(Tips.spriteSheetLabel, _Spritesheet1, _SpritesheetCol1, _SpritesheetBlending1);
                            else
                                me.TexturePropertySingleLine(Tips.flipbookAssetLabel, _Flipbook1, _SpritesheetCol1, _SpritesheetBlending1);
                            MGUI.TexPropLabel(Tips.blendingLabel, blendingLabelPos, true);
                            me.ShaderProperty(_SpritesheetBrightness1, Tips.brightnessLabel);
                            me.ShaderProperty(_UnlitSpritesheet1, Tips.unlitLabel);
                            me.ShaderProperty(_UseSpritesheetAlpha, Tips.useAlphaLabel);
                            if (_SpritesheetMode1.floatValue == 1){
                                MGUI.Vector2Field(_RowsColumns1, Tips.columnsRowsLabel);
                                MGUI.Vector2Field(_FrameClipOfs1, Tips.frameSizeLabel);
                            }
                            else {
                                me.ShaderProperty(_Flipbook1ClipEdge, Tips.clipEdgeLabel);
                            }
                            MGUI.Vector2Field(_SpritesheetPos1, Tips.positionLabel);
                            MGUI.Vector2Field(_SpritesheetScale1, Tips.scaleLabel);
                            MGUI.Vector2Field(_Flipbook1Scroll, Tips.scrollingLabel);
                            me.ShaderProperty(_SpritesheetRot1, Tips.rotationLabel);
                            MGUI.ToggleGroup(_ManualScrub1.floatValue == 1);
                            me.ShaderProperty(_FPS1, Tips.speedLabel);
                            MGUI.ToggleGroupEnd();
                            float frameCount1 = (_RowsColumns1.vectorValue.x * _RowsColumns1.vectorValue.y)-1;
                            if (_SpritesheetMode1.floatValue == 0 && _Flipbook1.textureValue){
                                Texture2DArray t2da1 = (Texture2DArray)_Flipbook1.textureValue;
                                frameCount1 = t2da1.depth;
                            }
                            MGUI.CustomToggleSlider(Tips.frameLabel, _ManualScrub1, _ScrubPos1, 0f, frameCount1);
                            if (_ManualScrub1.floatValue == 1 && _RowsColumns1.vectorValue.x == 0 && _RowsColumns1.vectorValue.y == 0 && _SpritesheetMode1.floatValue == 1)
                                MGUI.DisplayWarning("Manual frame scrubbing will not behave correctly when rows and columns are both set to 0.");
                            
                            
                        });
                        MGUI.ToggleGroupEnd();
                    });
                }
                Foldouts.EndFoldout();
                MGUI.Space6();
            }
            Foldouts.EndFoldout();

            // -----------------
            // Outline
            // -----------------
            if (isOutline){
                if (Foldouts.DoFoldout(foldouts, mat, "Outline", Foldouts.Style.Standard)) {
                    MGUI.PropertyGroupParent(()=>{
                        if (isTransparent || blendMode == 3){
                            MGUI.Space2();
                            MGUI.DisplayError("Requires Opaque, Cutout, or Dithered blending mode to function.");
                            MGUI.Space6();
                        }
                        MGUI.ToggleGroup(isTransparent || blendMode == 3);
                        MGUI.PropertyGroup(() => {
                            me.ShaderProperty(_ApplyOutlineLighting, Tips.applyOutlineLightingLabel);
                            MGUI.ToggleGroup(_EmissionToggle.floatValue == 0);
                            me.ShaderProperty(_ApplyOutlineEmiss, Tips.applyOutlineEmissLabel);
                            MGUI.ToggleGroupEnd();
                            me.ShaderProperty(_ApplyAlbedoTint, Tips.applyAlbedoTintLabel);
                            EditorGUI.BeginChangeCheck();
                            me.ShaderProperty(_StencilToggle, Tips.stencilModeLabel);
                            if (EditorGUI.EndChangeCheck()){
                                if (_StencilToggle.floatValue == 0)
                                    DoAdvancedReset();
                                else {
                                    foreach (Material target in me.targets)
                                        ApplyOutlineStencilConfig(target);
                                }
                            }
                            me.ShaderProperty(_IgnoreFilterMask, Tips.ignoreFilterMaskLabel);
                            me.ShaderProperty(_UseVertexColor, Tips.useVertexColorLabel);
                        });
                        MGUI.PropertyGroup(() => {
                            me.TexturePropertySingleLine(Tips.colorLabel, _OutlineTex, _OutlineCol, (blendMode == 1 || blendMode == 2) && _OutlineTex.textureValue ? _UseOutlineTexAlpha : null);
                            if ((blendMode == 1 || blendMode == 2) && _OutlineTex.textureValue){
                                MGUI.TexPropLabel(Tips.useAlphaLabel, 115, true);
                            }
                            MGUI.TextureSOScroll(me, _OutlineTex, _OutlineScroll, _OutlineTex.textureValue);
                            me.ShaderProperty(_OutlineMult, Tips.thicknessLabel);
                            me.ShaderProperty(_OutlineThicc, Tips.multiplierLabel);
                            me.ShaderProperty(_OutlineRange, Tips.outlineRangeLabel);
                        });
                        MGUI.ToggleGroupEnd();
                    });
                }
                Foldouts.EndFoldout();
            }

            // -----------------
            // UV Distortion
            // -----------------
            if (Foldouts.DoFoldout(foldouts, mat, me, _DistortionToggle, "UV Distortion", Foldouts.Style.StandardToggle)) {
                MGUI.PropertyGroupParent(()=>{
                    MGUI.ToggleGroup(_DistortionToggle.floatValue == 0);
                    MGUI.PropertyGroup(() => {
                        me.ShaderProperty(_DistortionStyle, Tips.modeLabel);
                        me.ShaderProperty(_DistortMainUV, Tips.mainLabel);
                        me.ShaderProperty(_DistortDetailUV, Tips.detailLabel);
                        me.ShaderProperty(_DistortEmissUV, Tips.primaryEmissLabel);
                        me.ShaderProperty(_DistortEmissUV2, Tips.secondaryEmissLabel);
                        me.ShaderProperty(_DistortRimUV, Tips.rimLabel);
                        me.ShaderProperty(_DistortMatcap0, Tips.primaryMatcapLabel);
                        me.ShaderProperty(_DistortMatcap1, Tips.secondaryMatcapLabel);
                    });
                    if (_DistortionStyle.floatValue == 0){
                        MGUI.PropertyGroup(() => {
                            me.TexturePropertySingleLine(Tips.maskLabel, _DistortUVMask);
                            me.TexturePropertySingleLine(Tips.normalMapLabel, _DistortUVMap, _DistortUVMap.textureValue ? _DistortUVStr : null);
                            MGUI.TextureSOScroll(me, _DistortUVMap, _DistortUVScroll);
                        });	
                    }
                    else if (_DistortionStyle.floatValue == 1) {
                        MGUI.PropertyGroup(() => {
                            me.TexturePropertySingleLine(Tips.maskLabel, _DistortUVMask);
                            me.ShaderProperty(_NoiseOctaves, Tips.octavesLabel);
                            me.ShaderProperty(_DistortUVStr, Tips.strengthLabel);
                            me.ShaderProperty(_NoiseSpeed, Tips.speedLabel);
                            MGUI.Vector2Field(_NoiseScale, Tips.scaleLabel);
                        });
                    }
                    MGUI.ToggleGroupEnd();
                });
            }
            Foldouts.EndFoldout();

            // -----------------
            // Vertex Manip
            // -----------------
            if (Foldouts.DoFoldout(foldouts, mat, me, _VertexManipulationToggle, "Vertex Manipulation", Foldouts.Style.StandardToggle)) {
                MGUI.PropertyGroupParent(()=>{
                MGUI.ToggleGroup(_VertexManipulationToggle.floatValue == 0);
                MGUI.PropertyGroup(() => {
                    me.TexturePropertySingleLine(Tips.vertexMaskLabel, _VertexManipMask);
                });
                MGUI.PropertyGroup(() => {
                    MGUI.Vector3Field(_VertexExpansion, Tips.expansionLabel, false);
                    me.ShaderProperty(_VertexExpansionClamp, Tips.clampDirectionLabel);
                });
                MGUI.PropertyGroup(() => {
                    me.ShaderProperty(_VertexRounding, Tips.positionRoundingLabel);
                    me.ShaderProperty(_VertexRoundingPrecision, Tips.precisionLabel);
                });
                MGUI.PropertyGroup(() => {
                    MGUI.Vector3Field(_VertexRotation, Tips.rotationLabel, false);
                    MGUI.Vector3Field(_VertexRotationSpeed, Tips.rotationSpeedLabel, false);
                    MGUI.Vector3Field(_VertexPosition, Tips.positionLabel, false);
                    me.ShaderProperty(_VertexClock, Tips.clockHandLabel);
                    me.ShaderProperty(_VertexWorldLock, Tips.vertexWorldLockLabel);
                });
                MGUI.PropertyGroup(() => {
                    MGUI.Vector3Field(_VertexWave, Tips.vertexWaveLabel, false);
                    me.ShaderProperty(_VertexWaveScale, Tips.vertexWaveScaleLabel);
                    me.ShaderProperty(_VertexWaveSpeed, Tips.vertexWaveSpeedLabel);
                });
                MGUI.ToggleGroupEnd();
                });
            }
            Foldouts.EndFoldout();

            // -----------------
            // Audio Link
            // -----------------
            if (Foldouts.DoFoldout(foldouts, mat, me, _AudioLinkToggle, "Audio Link", Foldouts.Style.StandardToggle)) {
                MGUI.PropertyGroupParent(()=>{
                    MGUI.PropertyGroup(()=>{
                        me.ShaderProperty(_AudioLinkStrength, Tips.strengthLabel);
                        MGUI.ToggleGroup(_AudioLinkToggle.floatValue == 0);
                        MGUI.SliderMinMax(_AudioLinkRemapMin, _AudioLinkRemapMax, 0f, 2f, Tips.remapLabel, 0);
                    });
                });

                if (Foldouts.DoFoldout(foldouts, mat, "Oscilloscope", Foldouts.Style.Thin)) {
                    MGUI.PropertyGroupParent(() => {
                        MGUI.PropertyGroup(() => {
                            me.ShaderProperty(_OscilloscopeStrength, Tips.strengthLabel);
                            me.ShaderProperty(_OscilloscopeCol, Tips.colorLabel);
                            MGUI.Vector2Field(_OscilloscopeMarginLR, Tips.marginLeftRightLabel);
                            MGUI.Vector2Field(_OscilloscopeMarginTB, Tips.marginTopBottomLabel);
                            MGUI.Vector2Field(_OscilloscopeScale, Tips.scaleLabel);
                            MGUI.Vector2Field(_OscilloscopeOffset, Tips.offsetLabel);
                            me.ShaderProperty(_OscilloscopeRot, Tips.rotationLabel);
                        });
                    });
                }
                Foldouts.EndFoldout();

                if (Foldouts.DoFoldout(foldouts, mat, "Emission ", Foldouts.Style.Thin)) {
                    MGUI.PropertyGroupParent(() => {
                        MGUI.PropertyGroup(() => {
                            me.ShaderProperty(_AudioLinkEmissionBand, Tips.bandLabel);
                            me.ShaderProperty(_AudioLinkEmissionMultiplier, Tips.strengthLabel);
                            MGUI.SliderMinMax(_AudioLinkRemapEmissionMin, _AudioLinkRemapEmissionMax, 0f, 2f, Tips.remapLabel, 1);
                        });
                    });
                }
                Foldouts.EndFoldout();

                if (Foldouts.DoFoldout(foldouts, mat, "Rim", Foldouts.Style.Thin)) {
                    MGUI.PropertyGroupParent(() => {
                        MGUI.PropertyGroup(() => {
                            me.ShaderProperty(_AudioLinkRimBand, Tips.bandLabel);
                            me.ShaderProperty(_AudioLinkRimMultiplier, Tips.strengthLabel);
                            MGUI.SliderMinMax(_AudioLinkRemapRimMin, _AudioLinkRemapRimMax, 0f, 2f, Tips.remapLabel, 1);
                            me.ShaderProperty(_AudioLinkRimWidth, Tips.widthLabel);
                        });
                        MGUI.PropertyGroup(() => {
                            me.ShaderProperty(_AudioLinkRimPulse, Tips.pulseStrengthLabel);
                            MGUI.SliderMinMax(_AudioLinkRemapRimPulseMin, _AudioLinkRemapRimPulseMax, 0f, 2f, Tips.pulseRemapLabel, 1);
                            me.ShaderProperty(_AudioLinkRimPulseWidth, Tips.pulseWidthLabel);
                            me.ShaderProperty(_AudioLinkRimPulseSharp, Tips.pulseSharpnessLabel);
                        });
                    });
                }
                Foldouts.EndFoldout();

                if (Foldouts.DoFoldout(foldouts, mat, "Base Color Dissolve ", Foldouts.Style.Thin)) {
                    MGUI.PropertyGroupParent(() => {
                        MGUI.PropertyGroup(() => {
                            me.ShaderProperty(_AudioLinkBCDissolveBand, Tips.bandLabel);
                            me.ShaderProperty(_AudioLinkBCDissolveMultiplier, Tips.strengthLabel);
                            MGUI.SliderMinMax(_AudioLinkRemapBCDissolveMin, _AudioLinkRemapBCDissolveMax, 0f, 2f, Tips.remapLabel, 1);
                        });
                    });
                }
                Foldouts.EndFoldout();
                
                if (Foldouts.DoFoldout(foldouts, mat, "UV Distortion ", Foldouts.Style.Thin)) {
                    MGUI.PropertyGroupParent(() => {
                        MGUI.PropertyGroup(() => {
                            me.ShaderProperty(_AudioLinkUVDistortionBand, Tips.bandLabel);
                            me.ShaderProperty(_AudioLinkUVDistortionMultiplier, Tips.strengthLabel);
                            MGUI.SliderMinMax(_AudioLinkRemapUVDistortionMin, _AudioLinkRemapUVDistortionMax, 0f, 2f, Tips.remapLabel, 1);
                        });
                    });
                }
                Foldouts.EndFoldout();

                if (isOutline){
                    if (Foldouts.DoFoldout(foldouts, mat, "Outline ", Foldouts.Style.Thin)) {
                        MGUI.PropertyGroupParent(() => {
                            MGUI.PropertyGroup(() => {
                                me.ShaderProperty(_AudioLinkOutlineBand, Tips.bandLabel);
                                me.ShaderProperty(_AudioLinkOutlineMultiplier, Tips.strengthLabel);
                                MGUI.SliderMinMax(_AudioLinkRemapOutlineMin, _AudioLinkRemapOutlineMax, 0f, 2f, Tips.remapLabel, 1);
                            });
                        });
                    }
                    Foldouts.EndFoldout();
                }

                if (isUberPro){
                    if (Foldouts.DoFoldout(foldouts, mat, "Vertex Manipulation ", Foldouts.Style.Thin)) {
                        MGUI.PropertyGroupParent(() => {
                            MGUI.PropertyGroup(() => {
                                me.ShaderProperty(_AudioLinkVertManipBand, Tips.bandLabel);
                                me.ShaderProperty(_AudioLinkVertManipMultiplier, Tips.strengthLabel);
                                MGUI.SliderMinMax(_AudioLinkRemapVertManipMin, _AudioLinkRemapVertManipMax, 0f, 2f, Tips.remapLabel, 1);
                            });
                        });
                    }
                    Foldouts.EndFoldout();

                    
                    if (Foldouts.DoFoldout(foldouts, mat, "Dissolve ", Foldouts.Style.Thin)) {
                        MGUI.PropertyGroupParent(() => {
                            MGUI.PropertyGroup(() => {
                                me.ShaderProperty(_AudioLinkDissolveBand, Tips.bandLabel);
                                me.ShaderProperty(_AudioLinkDissolveMultiplier, Tips.strengthLabel);
                                MGUI.SliderMinMax(_AudioLinkRemapDissolveMin, _AudioLinkRemapDissolveMax, 0f, 2f, Tips.remapLabel, 1);
                            });
                        });
                    }
                    Foldouts.EndFoldout();

                    if (Foldouts.DoFoldout(foldouts, mat, "Triangle Offset", Foldouts.Style.Thin)) {
                        MGUI.PropertyGroupParent(() => {
                            MGUI.PropertyGroup( () => {
                                me.ShaderProperty(_AudioLinkTriOffsetBand, Tips.bandLabel);
                                me.ShaderProperty(_AudioLinkTriOffsetMode, Tips.modeLabel);
                                me.ShaderProperty(_AudioLinkTriOffsetCoords, Tips.axisLabel);
                                me.TexturePropertySingleLine(Tips.maskLabel, _AudioLinkTriOffsetMask);
                                MGUI.TextureSOScroll(me, _AudioLinkTriOffsetMask, _AudioLinkTriOffsetMaskScroll, _AudioLinkTriOffsetMask.textureValue);
                            });
                            MGUI.PropertyGroup(() => {
                                me.ShaderProperty(_AudioLinkTriOffsetStrength, Tips.strengthLabel);
                                MGUI.SliderMinMax(_AudioLinkRemapTriOffsetMin, _AudioLinkRemapTriOffsetMax, 0f, 2f, Tips.remapLabel, 1);
                                me.ShaderProperty(_AudioLinkTriOffsetStartPos, Tips.startPositionLabel);
                                me.ShaderProperty(_AudioLinkTriOffsetEndPos, Tips.endPositionLabel);
                                me.ShaderProperty(_AudioLinkTriOffsetSize, Tips.sizeLabel);
                            });
                        });
                    }
                    Foldouts.EndFoldout();

                    if (Foldouts.DoFoldout(foldouts, mat, "Wireframe ", Foldouts.Style.Thin)) {
                        MGUI.PropertyGroupParent(() => {
                            MGUI.PropertyGroup( () => {
                                me.ShaderProperty(_AudioLinkWireframeBand, Tips.bandLabel);
                                me.ShaderProperty(_AudioLinkWireframeMode, Tips.modeLabel);
                                me.ShaderProperty(_AudioLinkWireframeCoords, Tips.axisLabel);
                                me.TexturePropertySingleLine(Tips.maskLabel, _AudioLinkWireframeMask);
                                MGUI.TextureSOScroll(me, _AudioLinkWireframeMask, _AudioLinkWireframeMaskScroll, _AudioLinkWireframeMask.textureValue);
                            });
                            MGUI.PropertyGroup( () => {
                                me.ShaderProperty(_AudioLinkWireframeStrength, Tips.strengthLabel);
                                MGUI.SliderMinMax(_AudioLinkRemapWireframeMin, _AudioLinkRemapWireframeMax, 0f, 2f, Tips.remapLabel, 1);
                                me.ShaderProperty(_AudioLinkWireframeStartPos, Tips.startPositionLabel);
                                me.ShaderProperty(_AudioLinkWireframeEndPos, Tips.endPositionLabel);
                                me.ShaderProperty(_AudioLinkWireframeSize, Tips.sizeLabel);
                                me.ShaderProperty(_AudioLinkWireframeColor, Tips.colorLabel);
                            });
                        });
                    }
                    Foldouts.EndFoldout();
                    MGUI.Space6();
                }
                MGUI.ToggleGroupEnd();
            }
            Foldouts.EndFoldout();

            // -----------------
            // Pro Features
            // -----------------
            if (isUberPro){
                
                if (Foldouts.DoFoldout(foldouts, mat, "Special Features", Foldouts.Style.Standard)) {
                    MGUI.Space6();
                    if (Foldouts.DoFoldout(foldouts, mat, me, _DistanceFadeToggle, "Distance Fade", Foldouts.Style.ThinToggle)) {
                        MGUI.PropertyGroupParent(()=>{
                            MGUI.ToggleGroup(_DistanceFadeToggle.floatValue == 0);
                            MGUI.DisplayInfo("Requires non-opaque blending mode to function.");
                            MGUI.PropertyGroup(() => {
                                me.ShaderProperty(_DistanceFadeMode, Tips.modeLabel);
                                me.ShaderProperty(_DFClones, Tips.clonesOnlyLabel);
                                if (_DistanceFadeMode.floatValue != 1){
                                    me.ShaderProperty(_DistanceFadeMin, Tips.rangeLabel);
                                    me.ShaderProperty(_ClipRimColor, Tips.rimColorLabel);
                                    me.ShaderProperty(_ClipRimStr, Tips.intensityLabel);
                                    me.ShaderProperty(_ClipRimWidth, Tips.widthLabel);
                                }
                                else {
                                    me.ShaderProperty(_DistanceFadeMin, Tips.minRangeLabel); 
                                    me.ShaderProperty(_DistanceFadeMax, Tips.maxRangeLabel);
                                }
                            });
                            MGUI.ToggleGroupEnd();
                        });
                    }
                    Foldouts.EndFoldout();

                    if (Foldouts.DoFoldout(foldouts, mat, me, _DissolveToggle, "Dissolve", Foldouts.Style.ThinToggle)) {
                        MGUI.PropertyGroupParent(()=>{
                            MGUI.ToggleGroup(_DissolveToggle.floatValue == 0);
                            MGUI.DisplayInfo("Texture and simplex dissolve require a non-opaque blending mode to function.");
                            MGUI.PropertyGroup(() => {
                                me.ShaderProperty(_DissolveStyle, Tips.modeLabel);
                                if (_DissolveStyle.floatValue < 2){
                                    me.ShaderProperty(_DissolveAmount, Tips.strengthLabel);
                                }
                                else {
                                    me.ShaderProperty(_GeomDissolveAxis, Tips.axisLabel);
                                    if (_GeomDissolveAxis.floatValue <= 2)
                                        me.ShaderProperty(_GeomDissolveAxisFlip, Tips.invertAxisLabel);
                                    me.ShaderProperty(_GeomDissolveWireframe, Tips.applyWireframeLabel);
                                    me.ShaderProperty(_GeomDissolveClamp, Tips.clampOffsetDirectionLabel);
                                    MGUI.ToggleGroup(_CloneToggle.floatValue == 0);
                                    me.ShaderProperty(_DissolveClones, Tips.clonesOnlyLabel);
                                    MGUI.ToggleGroupEnd();
                                    me.ShaderProperty(_GeomDissolveAmount, Tips.clipPositionLabel);
                                    me.ShaderProperty(_GeomDissolveWidth, Tips.falloffSizeLabel);
                                    if (_GeomDissolveAxis.floatValue > 2){
                                        MGUI.Vector3Field(_DissolvePoint0, Tips.point1Label, false);
                                        MGUI.Vector3Field(_DissolvePoint1, Tips.point2Label, false);
                                    }
                                    MGUI.Vector3Field(_GeomDissolveSpread, Tips.offsetAmountLabel, false);
                                    me.ShaderProperty(_GeomDissolveClip, Tips.offsetClipLabel);
                                    me.ShaderProperty(_GeomDissolveFilter, Tips.offsetFilterLabel);
                                }

                                if (_DissolveStyle.floatValue < 2){
                                    if (_DissolveStyle.floatValue == 0)
                                        MGUI.ToggleSlider(me, Tips.flowLabel, _DissolveBlending, _DissolveBlendSpeed);
                                    else if (_DissolveStyle.floatValue == 1){
                                        me.ShaderProperty(_DissolveBlendSpeed, Tips.generationSpeedLabel);
                                        MGUI.Vector3Field(_DissolveNoiseScale, Tips.noiseScaleLabel, false);
                                    }
                                    MGUI.ToggleGroup(_CloneToggle.floatValue == 0);
                                    me.ShaderProperty(_DissolveClones, Tips.clonesOnlyLabel);
                                    MGUI.ToggleGroupEnd();
                                    me.TexturePropertySingleLine(Tips.maskLabel, _DissolveMask);
                                    if (_DissolveStyle.floatValue == 0){
                                        me.TexturePropertySingleLine(Tips.dissolveTexLabel, _DissolveTex);
                                        MGUI.TextureSOScroll(me, _DissolveTex, _DissolveScroll0, _DissolveTex.textureValue);
                                    }
                                    me.ShaderProperty(_DissolveRimCol, Tips.rimColorLabel);
                                    me.ShaderProperty(_DissolveRimWidth, Tips.rimWidthLabel);
                                }
                            });
                            MGUI.ToggleGroupEnd();
                        });
                    }
                    Foldouts.EndFoldout();
                    
                    // Screenspace
                    if (Foldouts.DoFoldout(foldouts, mat, me, _Screenspace, "Screenspace", Foldouts.Style.ThinToggle)) {
                        MGUI.PropertyGroupParent(()=>{
                            MGUI.ToggleGroup(_Screenspace.floatValue == 0);
                            MGUI.PropertyGroup(() => {
                                me.ShaderProperty(_Range, Tips.rangeLabel);
                                MGUI.Vector3Field(_Position, Tips.positionLabel, false);
                                if (!_Position.hasMixedValue){
                                    Vector3 v = _Position.vectorValue;
                                    v.z = Mathf.Clamp(v.z, 0, 10000);
                                    _Position.vectorValue = v;
                                }
                                MGUI.Vector3Field(_Rotation, Tips.rotationLabel, false);
                                MGUI.DoResetButton(_Position, _Rotation, new Vector4(0,0,0.25f,0), new Vector4(0,0,0,0));
                            });
                            MGUI.ToggleGroupEnd();
                        });
                    }
                    Foldouts.EndFoldout();

                    // Clones
                    if (Foldouts.DoFoldout(foldouts, mat, me, _CloneToggle, "Clones", Foldouts.Style.ThinToggle)) {
                        MGUI.PropertyGroupParent(()=>{
                            MGUI.ToggleGroup(_CloneToggle.floatValue == 0);
                            MGUI.PropertyGroup(() => {
                                me.ShaderProperty(_Visibility, Tips.enableLabel);
                                MGUI.Vector3Field(_EntryPos, Tips.offsetDirectionLabel, false);
                                me.ShaderProperty(_SaturateEP, Tips.clampOffsetDirectionLabel);
                                EditorGUI.BeginChangeCheck();
                                me.ShaderProperty(_ClonePattern, Tips.patternPresetLabel);
                                if (EditorGUI.EndChangeCheck())
                                    ApplyClonePositions();
                                bool positionsFoldout = Foldouts.DoSmallFoldout(foldouts, mat, me, "Clones ");
                                if (positionsFoldout){
                                    MGUI.PropertyGroup(() => {
                                        MGUI.Vector3FieldToggleW(Tips.clone1Label, (int)_Clone1.vectorValue.w, _Clone1);
                                        MGUI.Vector3FieldToggleW(Tips.clone2Label, (int)_Clone2.vectorValue.w, _Clone2);
                                        MGUI.Vector3FieldToggleW(Tips.clone3Label, (int)_Clone3.vectorValue.w, _Clone3);
                                        MGUI.Vector3FieldToggleW(Tips.clone4Label, (int)_Clone4.vectorValue.w, _Clone4);
                                        MGUI.Vector3FieldToggleW(Tips.clone5Label, (int)_Clone5.vectorValue.w, _Clone5);
                                        MGUI.Vector3FieldToggleW(Tips.clone6Label, (int)_Clone6.vectorValue.w, _Clone6);
                                        MGUI.Vector3FieldToggleW(Tips.clone7Label, (int)_Clone7.vectorValue.w, _Clone7);
                                        MGUI.Vector3FieldToggleW(Tips.clone8Label, (int)_Clone8.vectorValue.w, _Clone8);
                                        MGUI.SpaceN4();
                                    });
                                }
                            });
                            MGUI.ToggleGroupEnd();
                        });
                    }
                    Foldouts.EndFoldout();

                    // Glitch
                    if (Foldouts.DoFoldout(foldouts, mat, me, _GlitchToggle, "Glitch", Foldouts.Style.ThinToggle)) {
                        MGUI.PropertyGroupParent(()=>{
                            MGUI.PropertyGroup(() => {
                                MGUI.ToggleGroup(_GlitchToggle.floatValue == 0);
                                MGUI.ToggleGroup(_CloneToggle.floatValue == 0);
                                me.ShaderProperty(_GlitchClones, Tips.clonesOnlyLabel);
                                MGUI.ToggleGroupEnd();
                                me.ShaderProperty(_Instability, Tips.instabilityLabel);
                                me.ShaderProperty(_GlitchIntensity, Tips.intensityLabel);
                                me.ShaderProperty(_GlitchFrequency, Tips.frequencyLabel);
                                MGUI.ToggleGroupEnd();
                            });
                        });
                    }
                    Foldouts.EndFoldout();

                    // Shatter Culling
                    if (Foldouts.DoFoldout(foldouts, mat, me, _ShatterToggle, "Shatter Culling", Foldouts.Style.ThinToggle)) {
                        MGUI.PropertyGroupParent(()=>{
                            MGUI.ToggleGroup(_ShatterToggle.floatValue == 0);
                            MGUI.PropertyGroup(() => {
                                MGUI.ToggleGroup(_CloneToggle.floatValue == 0);
                                me.ShaderProperty(_ShatterClones, Tips.clonesOnlyLabel);
                                MGUI.ToggleGroupEnd();
                                me.ShaderProperty(_ShatterSpread, Tips.spreadLabel);
                                me.ShaderProperty(_ShatterMin, Tips.minRangeLabel);
                                me.ShaderProperty(_ShatterMax, Tips.maxRangeLabel);
                                me.ShaderProperty(_ShatterCull, Tips.cullingRangeLabel);
                            });
                            MGUI.ToggleGroupEnd();
                        });
                    }
                    Foldouts.EndFoldout();

                    // Wireframe
                    if (Foldouts.DoFoldout(foldouts, mat, me, _WireframeToggle, "Wireframe", Foldouts.Style.ThinToggle)) {
                        MGUI.PropertyGroupParent(()=>{
                            MGUI.ToggleGroup(_WireframeToggle.floatValue == 0);
                            MGUI.PropertyGroup(() => {
                                MGUI.ToggleGroup(_CloneToggle.floatValue == 0);
                                me.ShaderProperty(_WFClones, Tips.clonesOnlyLabel);
                                MGUI.ToggleGroupEnd();
                                me.ShaderProperty(_WFMode, Tips.patternLabel);
                                me.ShaderProperty(_WFColor, Tips.colorLabel);
                                me.ShaderProperty(_WFVisibility, Tips.wireOpacityLabel);
                                me.ShaderProperty(_WFFill, Tips.fillOpacityLabel);
                                if (isTransparent)
                                    me.ShaderProperty(_WireframeTransparency, Tips.useAlphaLabel);
                            });
                            MGUI.ToggleGroupEnd();
                        });
                    }
                    Foldouts.EndFoldout();
                    MGUI.Space6();
                    MGUI.DisplayInfo("Clones, Glitch, Shatter Culling, Wireframe, Geometry dissolve and AudioLink's Triangle Offset and Wireframe need a geometry shader, which costs more, so the material only uses one while they're on. Uploads also use it where an animation turns Glitch, Shatter Culling, Wireframe or AudioLink's Triangle Offset or Wireframe on.");
                    #if UNITY_2022_1_OR_NEWER
                    if (mat.parent != null && UsesGeometryShader(mat) && !MGUI.IsGeometryShader(mat))
                        MGUI.DisplayInfo("Material variants use their parent's shader, so these only show in the editor while the parent material has one of them on. Uploads use the geometry shader for this material either way.");
                    #endif
                }
                Foldouts.EndFoldout();
            }

            // -----------------
            // Rendering
            // -----------------
            if (Foldouts.DoFoldout(foldouts, mat, "Render Settings", Foldouts.Style.Standard)) {
                MGUI.Space6();
                if (Foldouts.DoFoldout(foldouts, mat, "Render Settings/General", Foldouts.Style.Thin)) {
                    MGUI.PropertyGroupParent(()=>{
                        MGUI.PropertyGroup(()=>{
                            if (!_QueueOffset.hasMixedValue)
                                _QueueOffset.floatValue = (int)_QueueOffset.floatValue;
                            me.ShaderProperty(_QueueOffset, Tips.queueOffsetLabel);
                            MGUI.SpaceN1();
                            MGUI.DummyProperty(Tips.renderQueueLabel, mat.renderQueue.ToString());
                            me.ShaderProperty(_CullingMode, Tips.cullingLabel);
                            me.ShaderProperty(_ZWrite, Tips.zWriteLabel);
                            me.ShaderProperty(_ZTest, Tips.zTestLabel);
                            me.EnableInstancingField();
                            EditorGUI.BeginChangeCheck();
                            me.ShaderProperty(_VRCFallback, Tips.fallbackShaderLabel);
                            if (EditorGUI.EndChangeCheck())
                                foreach (Material target in me.targets)
                                    SetFallback(target);
                            me.ShaderProperty(_Hide, Tips.invisibleLabel);
                        });
                    });
                }
                Foldouts.EndFoldout();

                if (Foldouts.DoFoldout(foldouts, mat, "Near Clipping", Foldouts.Style.Thin)) {
                    MGUI.PropertyGroupParent(()=>{
                        MGUI.PropertyGroup(()=>{
                            me.ShaderProperty(_NearClipToggle, Tips.nearClipLabel);
                            MGUI.Space4();
                            MGUI.ToggleGroup(_NearClipToggle.floatValue == 0);
                            me.TexturePropertySingleLine(Tips.maskLabel, _NearClipMask);
                            me.ShaderProperty(_NearClip, Tips.rangeLabel);
                            MGUI.ToggleGroupEnd();
                        });
                    });
                }
                Foldouts.EndFoldout();

                if (Foldouts.DoFoldout(foldouts, mat, "Stencil", Foldouts.Style.Thin)) {
                    MGUI.PropertyGroupParent(()=>{
                        MGUI.PropertyGroup(()=>{
                            me.ShaderProperty(_StencilRef, Tips.referenceValueLabel);
                            me.ShaderProperty(_StencilPass, Tips.passOperationLabel);
                            me.ShaderProperty(_StencilFail, Tips.failOperationLabel);
                            me.ShaderProperty(_StencilZFail, Tips.zFailOperationLabel);
                            me.ShaderProperty(_StencilCompare, Tips.compareFunctionLabel);
                            if (isOutline){
                                MGUI.ToggleGroup(_StencilToggle.floatValue == 0);
                                if (MGUI.SimpleButton("Reapply Outline Configuration", MGUI.GetPropertyWidth(), EditorGUIUtility.labelWidth)){
                                    foreach (Material target in me.targets)
                                        ApplyOutlineStencilConfig(target);
                                }
                                MGUI.ToggleGroupEnd();
                            }
                            if (MGUI.SimpleButton("Reset", MGUI.GetPropertyWidth(), EditorGUIUtility.labelWidth))
                                DoStencilReset();
                        });
                    });
                }
                Foldouts.EndFoldout();
                MGUI.Space6();
            }
            Foldouts.EndFoldout();

            for (int i = 0; i < usedGrabPass.Length; i++)
                UpdateGrabPassQueue((Material)me.targets[i], usedGrabPass[i]);

            MGUI.DoFooter(versionLabel, "Uber-Shader");

            if (Event.current.type != EventType.Layout){
                foreach (Material m in me.targets)
                    SwapGeometryShader(m);
            }
        }

        internal static bool UsesGeometryShader(Material mat){
            if (!MGUI.IsProVersion(mat))
                return false;
            bool audioLink = mat.GetInt("_AudioLinkToggle") == 1;
            return mat.GetInt("_CloneToggle") == 1
                || mat.GetInt("_GlitchToggle") == 1
                || mat.GetInt("_ShatterToggle") == 1
                || mat.GetInt("_WireframeToggle") == 1
                || (mat.GetInt("_DissolveToggle") == 1 && mat.GetInt("_DissolveStyle") == 2)
                || (audioLink && (mat.GetFloat("_AudioLinkTriOffsetStrength") > 0 || mat.GetFloat("_AudioLinkWireframeStrength") > 0));
        }

        static string GetGeometryPairName(string shaderName){
            if (shaderName.EndsWith(GeometrySuffix))
                return shaderName.Substring("Hidden/".Length, shaderName.Length - "Hidden/".Length - GeometrySuffix.Length);
            return "Hidden/" + shaderName + GeometrySuffix;
        }

        internal static bool HasGeometryCopy(Material mat){
            return mat.shader != null && mat.shader.name.StartsWith("Mochie/Uber Pro");
        }

        internal static Shader FindGeometryShader(Material mat){
            return HasGeometryCopy(mat) ? Shader.Find(GetGeometryPairName(mat.shader.name)) : null;
        }

        internal static readonly HashSet<string> AnimatedGeometryProperties = new HashSet<string> {
            "_GlitchToggle", "_ShatterToggle", "_WireframeToggle", "_AudioLinkTriOffsetStrength", "_AudioLinkWireframeStrength"
        };

        internal static bool AnimatesGeometry(Material mat, string property){
            return AnimatedGeometryProperties.Contains(property) && (!property.StartsWith("_AudioLink") || mat.IsKeywordEnabled("_AUDIOLINK_ON"));
        }

        void SwapGeometryShader(Material mat){
            if (!MGUI.IsProVersion(mat) || UsesGeometryShader(mat) == MGUI.IsGeometryShader(mat))
                return;
            #if UNITY_2022_1_OR_NEWER
            if (mat.parent != null)
                return;
            #endif
            Shader shader = Shader.Find(GetGeometryPairName(mat.shader.name));
            if (shader == null)
                return;
            Undo.RecordObject(mat, "Geometry Shader");
            AssignNewShaderToMaterial(mat, mat.shader, shader);
        }

        private void GradientToTexture(ref Texture2D tex){
            for (int x = 0; x < tex.width; x++){
                Color col = gradientObj.gradient.Evaluate((float)x / tex.width);
                for (int y = 0; y < tex.height; y++) tex.SetPixel(x, y, col);
            }
            tex.Apply();
        }

        private void IridescenceGradientToTexture(ref Texture2D tex){
            for (int x = 0; x < tex.width; x++){
                Color col = iridescenceGradientObj.gradient.Evaluate((float)x / tex.width);
                for (int y = 0; y < tex.height; y++) tex.SetPixel(x, y, col);
            }
            tex.Apply();
        }

        void SetKeyword(Material m, string keyword, bool state) {
            if (state)
                m.EnableKeyword(keyword);
            else
                m.DisableKeyword(keyword);
        }

        void DoPackTextures(MaterialEditor me){
            Material[] mats = TexturePacker.GetUnpacked(me.targets, "_PBRWorkflow");
            Undo.RecordObjects(mats, "Pack Textures");
            bool allPacked = true;
            foreach (Material target in mats)
                allPacked &= PackPBRTextures(target);
            if (allPacked){
                foreach (Material target in mats){
                    Undo.RecordObject(target, "Pack Textures");
                    target.SetInt("_PBRWorkflow", 3);
                    target.SetInt("_OcclusionChannel", 0);
                    target.SetInt("_RoughnessChannel", 1);
                    target.SetInt("_MetallicChannel", 2);
                    target.SetInt("_HeightChannel", 3);
                    target.SetInt("_EnablePackedHeight", target.GetTexture("_ParallaxMap") ? 1 : 0);
                    ApplyMaterialSettings(target);
                }
            }
            GUIUtility.ExitGUI();
        }

        static bool PackPBRTextures(Material mat){
            return TexturePacker.PackTextures(mat, "_PackedMap",
                new TexturePacker.Channel(mat.GetTexture("_OcclusionMap"), 1),
                new TexturePacker.Channel(mat.GetTexture("_SpecGlossMap"), 0, 1f, mat.GetFloat("_Glossiness")),
                new TexturePacker.Channel(mat.GetTexture("_MetallicGlossMap"), 0, 1f, mat.GetFloat("_Metallic")),
                new TexturePacker.Channel(mat.GetTexture("_ParallaxMap"), 0)
            ) != null;
        }

        static bool IsSSREnabled(Material mat){
            return mat.GetInt("_SSR") == 1 && mat.GetInt("_ReflectionsToggle") == 1 && mat.GetInt("_RenderMode") > 0;
        }

        static bool IsRefractionEnabled(Material mat){
            return mat.GetInt("_Refraction") == 1 && mat.GetInt("_RenderMode") > 0;
        }

        static bool UsesGrabPass(Material mat){
            return IsSSREnabled(mat) || IsRefractionEnabled(mat);
        }

        static void SetGrabPass(Material mat, bool mobile){
            mat.SetShaderPassEnabled("Always", UsesGrabPass(mat) && !mobile);
        }

        // Opaque materials draw after the others while they use the grab pass
        static void UpdateGrabPassQueue(Material mat, bool usedGrabPass){
            bool usesGrabPass = UsesGrabPass(mat);
            if (usesGrabPass == usedGrabPass || mat.GetInt("_BlendMode") != 0)
                return;
            int offset = 2501 - GetBaseQueue(0);
            if (usesGrabPass ? mat.renderQueue >= 2501 : mat.GetInt("_QueueOffset") != offset)
                return;
            Undo.RecordObject(mat, "Grab Pass Render Queue");
            mat.SetInt("_QueueOffset", usesGrabPass ? offset : 0);
            SetRenderQueue(mat);
        }

        public void SyncToBuildTarget(Material mat, bool mobile){
            SetGrabPass(mat, mobile);
        }

        void ApplyMaterialSettings(Material mat){
            bool isUberPro = MGUI.IsProVersion(mat);
            int renderMode = mat.GetInt("_RenderMode");
            int blendMode = mat.GetInt("_BlendMode");
            int cullingMode = mat.GetInt("_CullingMode");
            int cubeMode = mat.GetInt("_CubeMode");
            int maskingToggle = mat.GetInt("_MaskingToggle");
            int maskingMode = mat.GetInt("_MaskingMode");
            int distortToggle = mat.GetInt("_DistortionToggle");
            int distortMode = mat.GetInt("_DistortionStyle");
            int reflToggle = mat.GetInt("_ReflectionsToggle");
            int reflMode = mat.GetInt("_Reflections");
            int specToggle = mat.GetInt("_SpecularToggle");
            int specMode = mat.GetInt("_Specular");
            int filterToggle = mat.GetInt("_Filtering");
            int workflow = mat.GetInt("_PBRWorkflow");
            int pulseToggle = mat.GetInt("_PulseToggle");
            int emissToggle = mat.GetInt("_EmissionToggle");
            int dissolveToggle = isUberPro ? mat.GetInt("_DissolveToggle") : 0;
            int dissolveStyle = isUberPro ? mat.GetInt("_DissolveStyle") : 0;
            int matcapToggle = mat.GetInt("_MatcapToggle");
            int eRimToggle = mat.GetInt("_EnvironmentRim");
            int spriteToggle0 = mat.GetInt("_EnableSpritesheet");
            int spriteToggle1 = mat.GetInt("_EnableSpritesheet1");
            int postFilterToggle = mat.GetInt("_PostFiltering");
            int stencilToggle = mat.GetInt("_StencilToggle");
            int screenspace = mat.GetInt("_Screenspace");
            int cloneToggle = isUberPro ? mat.GetInt("_CloneToggle") : 0;
            int dissolveWireframe = isUberPro ? mat.GetInt("_GeomDissolveWireframe") : 0;
            int refracToggle = mat.GetInt("_Refraction");
            int caToggle = mat.GetInt("_RefractionCA");
            int vManipToggle = mat.GetInt("_VertexManipulationToggle");
            int maskTransToggle = mat.GetInt("_EnableMaskTransform");
            int bcDissToggle = mat.GetInt("_BCDissolveToggle");
            int audioLinkToggle = mat.GetInt("_AudioLinkToggle");
            int rimToggle = mat.GetInt("_RimLighting");
            int subsurfToggle = mat.GetInt("_Subsurface");
            int nearClipToggle = mat.GetInt("_NearClipToggle");
            int blurToggle = mat.GetInt("_RefractionBlur");
            bool reflFallback = mat.GetTexture("_ReflCube");
            bool matcapNormal0 = mat.GetTexture("_MatcapNormal0");
            bool matcapNormal1 = mat.GetTexture("_MatcapNormal1");
            bool isOutline = MGUI.IsOutline(mat);
            bool usingNormal = mat.GetTexture("_BumpMap");
            bool usingParallax = workflow < 3 ? mat.GetTexture("_ParallaxMap") : (mat.GetTexture("_PackedMap") && mat.GetInt("_EnablePackedHeight") == 1);
            bool usingDetail = mat.GetTexture("_DetailNormalMap");
            bool usingDetailRough = mat.GetTexture("_DetailRoughnessMap");
            bool usingDetailOcc = mat.GetTexture("_DetailOcclusionMap");
            bool usingDetailAlbedo = mat.GetTexture("_DetailAlbedoMap");
            bool usingDetailMetallic = mat.GetTexture("_DetailMetallic");

            // Setting floats based on render mode/texture presence/etc
            mat.SetInt("_IsCubeBlendMask", mat.GetTexture("_CubeBlendMask") ? 1 : 0);
            mat.SetInt("_UseSmoothMap", mat.GetTexture("_SmoothnessMap") && workflow == 1 ? 1 : 0);
            mat.SetInt("_UseMatcap1", mat.GetTexture("_Matcap1") ? 1 : 0);
            mat.SetInt("_ATM", blendMode == 1 ? 1 : 0);
            SetRenderQueue(mat);

            // Sync the outline stencil settings with base pass stencil settings when not using stencil mode
            if (isOutline && stencilToggle == 0){
                mat.SetFloat("_OutlineStencilRef", mat.GetFloat("_StencilRef"));
                mat.SetFloat("_OutlineStencilPass", mat.GetFloat("_StencilPass"));
                mat.SetFloat("_OutlineStencilFail", mat.GetFloat("_StencilFail"));
                mat.SetFloat("_OutlineStencilZFail", mat.GetFloat("_StencilZFail"));
                mat.SetFloat("_OutlineStencilCompare", mat.GetFloat("_StencilCompare"));
            }

            // Force backface culling off if using screenspace mesh
            if (isUberPro && screenspace == 1 && cullingMode != 0)
                mat.SetInt("_CullingMode", 0);

            // Outline should have culling disabled for stencils to look good at mask cutoff points
            if (stencilToggle == 1)
                mat.SetInt("_OutlineCulling", 0);
            else
                mat.SetInt("_OutlineCulling", 1);

            if (dissolveWireframe == 1 && isUberPro && dissolveToggle == 1 && dissolveStyle == 2)
                mat.SetInt("_WireframeToggle", 1);

            // Use metallic or specular map based on workflow choice
            if (workflow >= 3){
                mat.SetInt("_UseMetallicMap", 1);
                mat.SetInt("_UseSpecMap", 1);
            }
            else {
                mat.SetInt("_UseMetallicMap", mat.GetTexture("_MetallicGlossMap") ? 1 : 0);
                mat.SetInt("_UseSpecMap", mat.GetTexture("_SpecGlossMap") ? 1 : 0);
            }
            mat.SetInt("_UseOcclusionMap", mat.GetTexture("_OcclusionMap") ? 1 : 0);

            // Handling some jank with PBR filter preview options
            if (workflow != 1 && workflow != 2)
                mat.SetInt("_PreviewSmooth", 0);
            else
                mat.SetInt("_PreviewRough", 0);

            if (workflow >= 3 && mat.GetInt("_RoughnessFiltering") == 1 && mat.GetInt("_PreviewRough") == 1)
                mat.SetInt("_PackedRoughPreview", 1);
            else
                mat.SetInt("_PackedRoughPreview", 0);

            if (workflow >= 3){
                if (!mat.GetTexture("_PackedMap")){
                    mat.SetInt("_AOFiltering", 0);
                }
            }
            else {
                if (!mat.GetTexture("_OcclusionMap"))
                    mat.SetInt("_AOFiltering", 0);
            }

            // Toggle detail maps so strength params can be 1 by default without messing up lerps
            if (usingDetailAlbedo)
                mat.SetInt("_UsingDetailAlbedo", 1);
            else
                mat.SetInt("_UsingDetailAlbedo", 0);

            if (usingDetailRough)
                mat.SetInt("_UsingDetailRough", 1);
            else
                mat.SetInt("_UsingDetailRough", 0);

            if (usingDetailOcc)
                mat.SetInt("_UsingDetailOcclusion", 1);
            else
                mat.SetInt("_UsingDetailOcclusion", 0);
            
            if (usingDetailMetallic)
                mat.SetInt("_UsingDetailMetallic", 1);
            else
                mat.SetInt("_UsingDetailMetallic", 0);

            // Matcap normal maps
            if (matcapNormal0)
                mat.SetInt("_MatcapNormal0Toggle", 1);
            else
                mat.SetInt("_MatcapNormal0Toggle", 0);

            if (matcapNormal1)
                mat.SetInt("_MatcapNormal1Toggle", 1);
            else
                mat.SetInt("_MatcapNormal1Toggle", 0);

            bool prevAO = mat.GetInt("_AOFiltering") == 1 && mat.GetInt("_PreviewAO") == 1;
            bool prevRough = mat.GetInt("_RoughnessFiltering") == 1 && mat.GetInt("_PreviewRough") == 1;
            prevRough = prevRough && (workflow == 0 || workflow >= 3);
            bool prevSmooth = mat.GetInt("_SmoothnessFiltering") == 1 && mat.GetInt("_PreviewSmooth") == 1;
            prevSmooth = prevSmooth && (workflow == 1 || workflow == 2);
            bool prevHeight = mat.GetInt("_HeightFiltering") == 1 && mat.GetInt("_PreviewHeight") == 1;
            bool prevMetal = mat.GetInt("_MetallicFiltering") == 1 && mat.GetInt("_PreviewMetallic") == 1;
            prevMetal = prevMetal && (workflow == 0 || workflow >= 3); 

            // Begone grabpass
            bool ssrEnabled = IsSSREnabled(mat);
            bool refracEnabled = IsRefractionEnabled(mat);
            SetGrabPass(mat, MGUI.IsMobileBuildTarget());

            SetKeyword(mat, "_PACKED_WORKFLOW_ON", workflow >= 3 && renderMode > 0);
            SetKeyword(mat, "_SPECULAR_WORKFLOW_ON", (workflow == 1 || workflow == 2) && renderMode > 0);
            SetKeyword(mat, "_REFLECTIONS_ON", reflToggle == 1 && renderMode > 0);
            SetKeyword(mat, "_SPECULAR_ON", specToggle == 1 && renderMode > 0);
            SetKeyword(mat, "_CUBEMAP_ON", cubeMode == 1);
            SetKeyword(mat, "_CUBEMAP_COMBINED_ON",  cubeMode == 2);
            SetKeyword(mat, "_PACKED_MASKING_ON", maskingToggle == 1 && maskingMode == 1);
            SetKeyword(mat, "_SEPARATE_MASKING_ON", maskingToggle == 1 && maskingMode == 0);
            SetKeyword(mat, "_SHADING_ON", renderMode == 1);
            SetKeyword(mat, "_SPECULAR_ANISO_ON", specToggle == 1 && specMode == 1 && renderMode > 0);
            SetKeyword(mat, "_SPECULAR_COMBINED_ON", specToggle == 1 && specMode == 2 && renderMode > 0);
            SetKeyword(mat, "_SPECULAR_TOON_ON", specToggle == 1 && specMode == 3 && renderMode > 0);
            SetKeyword(mat, "_LIGHTVOLUMES_PERLIGHT_ON", specToggle == 1 && specMode != 3 && renderMode == 1 && mat.GetInt("_LightVolumesToggle") == 1 && mat.GetInt("_LightVolumeSpecularity") == 2);
            SetKeyword(mat, "_PBR_PREVIEW_ON", (prevAO || prevRough || prevSmooth || prevHeight || prevMetal) && renderMode > 0);
            SetKeyword(mat, "_UV_DISTORTION_ON", distortToggle == 1);
            SetKeyword(mat, "_UV_DISTORTION_NORMALMAP_ON", distortToggle == 1 && distortMode == 0);
            SetKeyword(mat, "_FILTERING_ON", filterToggle == 1);
            SetKeyword(mat, "_POST_FILTERING_ON", filterToggle == 1 && postFilterToggle == 1);
            SetKeyword(mat, "_DETAIL_NORMALMAP_ON", usingDetail && renderMode > 0);
            SetKeyword(mat, "_PARALLAXMAP_ON",  usingParallax && renderMode > 0);
            SetKeyword(mat, "_PARALLAX_DEPTH_ON", usingParallax && renderMode > 0 && mat.GetInt("_WriteDepth") == 1);
            SetKeyword(mat, "_NORMALMAP_ON", usingNormal && renderMode > 0);
            SetKeyword(mat, "_EMISSION_ON", emissToggle == 1);
            SetKeyword(mat, "_ALPHATEST_ON", blendMode > 0 && blendMode < 4);
            SetKeyword(mat, "_ALPHABLEND_ON", blendMode == 4);
            SetKeyword(mat, "_ALPHAPREMULTIPLY_ON", blendMode == 5);
            SetKeyword(mat, "_SCREENSPACE_REFLECTIONS_ON", ssrEnabled);
            SetKeyword(mat, "_PULSE_ON", emissToggle == 1 && pulseToggle == 1);
            SetKeyword(mat, "_CLONES_ON", isUberPro && cloneToggle == 1);
            SetKeyword(mat, "_DISSOLVE_TEXTURE_ON", dissolveToggle == 1 && dissolveStyle == 0 && isUberPro);
            SetKeyword(mat, "_DISSOLVE_SIMPLEX_ON", dissolveToggle == 1 && dissolveStyle == 1 && isUberPro);
            SetKeyword(mat, "_DISSOLVE_GEOMETRY_ON", dissolveToggle == 1 && dissolveStyle == 2 && isUberPro);
            SetKeyword(mat, "_MATCAP_ON", matcapToggle == 1 && renderMode > 0);
            SetKeyword(mat, "_ENVIRONMENT_RIM_ON", eRimToggle == 1 && renderMode > 0);
            SetKeyword(mat, "_FLIPBOOK_ON", spriteToggle0 == 1 || spriteToggle1 == 1);
            SetKeyword(mat, "_CUBEMAP_REFLECTIONS_ON", reflToggle == 1 && reflMode == 1 && renderMode > 0);
            SetKeyword(mat, "_REFRACTION_ON", refracEnabled);
            SetKeyword(mat, "_CHROMATIC_ABBERATION_ON", refracToggle == 1 && caToggle == 1 && renderMode > 0);
            SetKeyword(mat, "_VERTEX_MANIP_ON", vManipToggle == 1);
            SetKeyword(mat, "_MASK_TRANSFORMS_ON", maskingToggle == 1 && maskingMode == 0 && maskTransToggle == 1);
            SetKeyword(mat, "_REFLECTION_FALLBACK_ON", reflFallback && reflToggle == 1 && renderMode > 0);
            SetKeyword(mat, "_BASECOLOR_DISSOLVE_ON", bcDissToggle == 1 && renderMode > 0);
            SetKeyword(mat, "_AUDIOLINK_ON", audioLinkToggle == 1);
            SetKeyword(mat, "_RIM_ON", rimToggle == 1 && renderMode > 0);
            SetKeyword(mat, "_SUBSURFACE_ON", subsurfToggle == 1 && renderMode > 0);
            SetKeyword(mat, "_NEARCLIP_ON", nearClipToggle == 1);
            MGUI.SetTimeSourceKeywords(mat);
        }

        void SetBlendMode(Material mat, bool resetZWrite = true){
            int blendMode = mat.GetInt("_BlendMode");
            switch (blendMode){
                case 0: // Opaque
                    mat.SetOverrideTag("RenderType", "Opaque");
                    mat.SetInt("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.One);
                    mat.SetInt("_DstBlend", (int)UnityEngine.Rendering.BlendMode.Zero);
                    break;
                case 1: // Cutout
                case 2:	// Dithered
                case 3:	// Alpha to Coverage
                    mat.SetOverrideTag("RenderType", "TransparentCutout");
                    mat.SetInt("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.One);
                    mat.SetInt("_DstBlend", (int)UnityEngine.Rendering.BlendMode.Zero);
                    break;
                case 4: // Fade
                    mat.SetOverrideTag("RenderType", "Transparent");
                    mat.SetInt("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.SrcAlpha);
                    mat.SetInt("_DstBlend", (int)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
                    break;
                case 5: // Transparent
                    mat.SetOverrideTag("RenderType", "Transparent");
                    mat.SetInt("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.One);
                    mat.SetInt("_DstBlend", (int)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
                    break;
                default: break;
            }
            // Fade keeps its ZWrite
            if (resetZWrite && blendMode != 4)
                mat.SetInt("_ZWrite", blendMode == 5 ? 0 : 1);
            SetRenderQueue(mat);
            SetFallback(mat);
        }

        static int GetBaseQueue(int blendMode){
            if (blendMode == 0)
                return (int)UnityEngine.Rendering.RenderQueue.Geometry;
            if (blendMode < 4)
                return (int)UnityEngine.Rendering.RenderQueue.AlphaTest;
            return (int)UnityEngine.Rendering.RenderQueue.Transparent;
        }

        static void SetRenderQueue(Material mat){
            int queue = GetBaseQueue(mat.GetInt("_BlendMode")) + mat.GetInt("_QueueOffset");
            if (mat.renderQueue != queue)
                mat.renderQueue = queue;
        }

        public static void SetFallback(Material mat){
            int fallback = mat.GetInt("_VRCFallback");
            int blendMode = mat.GetInt("_BlendMode");
            string tag = "";
            switch (fallback){
                case 0: tag = "Unlit"; break;
                case 1: tag = "Toon"; break;
                case 2: tag = "Particle"; break;
                case 3: tag = "Matcap"; break;
                case 4: tag = "Standard"; break;
                case 5: tag = "DoubleSided"; break;
                case 6: tag = "Hidden"; break;
                default: break;
            }
            if (fallback != 6){
                switch (blendMode){
                    case 1: // Cutout
                    case 2:	// Dithered
                    case 3:	// Alpha to Coverage
                        tag += "Cutout";
                        break;
                    case 4: tag += "Fade"; break;
                    case 5: tag += "Transparent"; break;
                    default: break;
                }
            }
            mat.SetOverrideTag("VRCFallback", tag);
        }

        void ApplyOutlineStencilConfig(Material mat){
            mat.SetFloat("_StencilPass", (float)UnityEngine.Rendering.StencilOp.Replace);
            mat.SetFloat("_StencilFail", (float)UnityEngine.Rendering.StencilOp.Keep);
            mat.SetFloat("_StencilZFail", (float)UnityEngine.Rendering.StencilOp.Keep);
            mat.SetFloat("_StencilCompare", (float)UnityEngine.Rendering.CompareFunction.Always);

            mat.SetFloat("_OutlineStencilPass", (float)UnityEngine.Rendering.StencilOp.Keep);
            mat.SetFloat("_OutlineStencilFail", (float)UnityEngine.Rendering.StencilOp.Keep);
            mat.SetFloat("_OutlineStencilZFail", (float)UnityEngine.Rendering.StencilOp.Keep);
            mat.SetFloat("_OutlineStencilCompare", (float)UnityEngine.Rendering.CompareFunction.NotEqual);
        }

        public override void OnClosed(Material mat){
            base.OnClosed(mat);
            mat.SetShaderPassEnabled("Always", true);
        }

        // Unity's Standard has some of Uber's properties with another meaning
        class UnityValues {
            int mode;
            bool isMetallic;
            bool isSpecular;
            bool hasEmission;
            bool hasSpecMap;
            bool albedoAlphaSmoothness;
            float glossiness;
            Color specColor;

            public static UnityValues Read(Material mat, Shader oldShader){
                if (!MGUI.IsUnityStandard(oldShader))
                    return null;
                return new UnityValues {
                    mode = mat.HasProperty("_Mode") ? mat.GetInt("_Mode") : 0,
                    isMetallic = MGUI.IsUnityMetallic(oldShader),
                    isSpecular = MGUI.IsUnitySpecular(oldShader),
                    hasEmission = mat.IsKeywordEnabled("_EMISSION"),
                    hasSpecMap = mat.HasProperty("_SpecGlossMap") && mat.GetTexture("_SpecGlossMap"),
                    albedoAlphaSmoothness = mat.HasProperty("_SmoothnessTextureChannel") && mat.GetInt("_SmoothnessTextureChannel") == 1,
                    glossiness = mat.HasProperty("_Glossiness") ? mat.GetFloat("_Glossiness") : 0.5f,
                    specColor = mat.HasProperty("_SpecColor") ? mat.GetColor("_SpecColor") : new Color(0.2f, 0.2f, 0.2f, 1f)
                };
            }

            public void Apply(Material mat){
                mat.SetInt("_BlendMode", mode > 1 ? mode + 2 : mode);
                if (hasEmission)
                    mat.SetInt("_EmissionToggle", 1);
                if (isMetallic)
                    mat.SetFloat("_Glossiness", 1f - glossiness);
                if (!isSpecular)
                    return;
                mat.SetInt("_PBRWorkflow", hasSpecMap && albedoAlphaSmoothness ? 1 : 2);
                mat.SetColor("_SpecCol", specColor);
                if (!hasSpecMap || albedoAlphaSmoothness)
                    mat.SetFloat("_GlossMapScale", glossiness);
            }
        }

        public override void AssignNewShaderToMaterial(Material mat, Shader oldShader, Shader newShader) {
            if (oldShader != null && GetGeometryPairName(oldShader.name) == newShader.name){
                string[] emptyTextures = mat.GetTexturePropertyNames().Where(name => mat.HasProperty(name) && mat.GetTexture(name) == null).ToArray();
                base.AssignNewShaderToMaterial(mat, oldShader, newShader);
                foreach (string name in emptyTextures)
                    mat.SetTexture(name, null);
                ApplyMaterialSettings(mat);
                SetBlendMode(mat, false);
                return;
            }
            UnityValues unityValues = UnityValues.Read(mat, oldShader);
            if (mat.HasProperty("_Emission"))
                mat.SetColor("_EmissionColor", mat.GetColor("_Emission"));
            base.AssignNewShaderToMaterial(mat, oldShader, newShader);
            unityValues?.Apply(mat);
            MGUI.ClearKeywords(mat);
            ApplyMaterialSettings(mat);
            SetBlendMode(mat);
        }

        public override void ValidateMaterial(Material mat) => VariantSetup.Queue(mat, variant => {
            ApplyMaterialSettings(variant);
            SetBlendMode(variant, false);
        });

        void ApplyClonePositions(){

            // Diamond
            if (_ClonePattern.floatValue == 0){
                _Clone1.vectorValue = new Vector4(1,0,0,_Clone1.vectorValue.w);
                _Clone2.vectorValue = new Vector4(-1,0,0,_Clone2.vectorValue.w);
                _Clone3.vectorValue = new Vector4(0,0,1,_Clone3.vectorValue.w);
                _Clone4.vectorValue = new Vector4(0,0,-1,_Clone4.vectorValue.w);
                _Clone5.vectorValue = new Vector4(0.5f,0,0.5f,_Clone5.vectorValue.w);
                _Clone6.vectorValue = new Vector4(-0.5f,0,0.5f,_Clone6.vectorValue.w);
                _Clone7.vectorValue = new Vector4(0.5f,0,-0.5f,_Clone7.vectorValue.w);
                _Clone8.vectorValue = new Vector4(-0.5f,0,-0.5f,_Clone8.vectorValue.w);
            }

            // Pyramid
            else if (_ClonePattern.floatValue == 1){
                _Clone1.vectorValue = new Vector4(0,2.5f,0,_Clone1.vectorValue.w);
                _Clone2.vectorValue = new Vector4(0,1.25f,0,_Clone2.vectorValue.w);
                _Clone3.vectorValue = new Vector4(0,0.75f,0.25f,_Clone3.vectorValue.w);
                _Clone4.vectorValue = new Vector4(0,0.75f,-0.25f,_Clone4.vectorValue.w);
                _Clone5.vectorValue = new Vector4(0.25f,0,0.4f,_Clone5.vectorValue.w);
                _Clone6.vectorValue = new Vector4(-0.25f,0,0.4f,_Clone6.vectorValue.w);
                _Clone7.vectorValue = new Vector4(0.25f,0,-0.4f,_Clone7.vectorValue.w);
                _Clone8.vectorValue = new Vector4(-0.25f,0,-0.4f,_Clone8.vectorValue.w);
            }

            // Stack
            else if (_ClonePattern.floatValue == 2){
                _Clone1.vectorValue = new Vector4(0,1,0,_Clone1.vectorValue.w);
                _Clone2.vectorValue = new Vector4(0,2,0,_Clone2.vectorValue.w);
                _Clone3.vectorValue = new Vector4(0,3,0,_Clone3.vectorValue.w);
                _Clone4.vectorValue = new Vector4(0,4,0,_Clone4.vectorValue.w);
                _Clone5.vectorValue = new Vector4(0,5,0,_Clone5.vectorValue.w);
                _Clone6.vectorValue = new Vector4(0,6,0,_Clone6.vectorValue.w);
                _Clone7.vectorValue = new Vector4(0,7,0,_Clone7.vectorValue.w);
                _Clone8.vectorValue = new Vector4(0,8,0,_Clone8.vectorValue.w);
            }
        }

        void DoStandardLighting(Material mat){
            _LightSaturation.floatValue = 1f;
            _LightingModel.floatValue = 0f;
            _DisneyDiffuse.floatValue = 0f;
            _SHStr.floatValue = 1f;
            _NonlinearSHToggle.floatValue = 0f;
            _DirectCont.floatValue = 0.6f;
            _IndirectCont.floatValue = 0.4f;
            _RTDirectCont.floatValue = 1f;
            _RTIndirectCont.floatValue = 1f;
            _ClampAdditive.floatValue = 0f;
            _ReflectionsToggle.floatValue = 1f;
            _Reflections.floatValue = 0f;
            _ReflectionStr.floatValue = 1f;
            _ReflCol.colorValue = Color.white;
            _SpecularToggle.floatValue = 1f;
            _Specular.floatValue = 0f;
            _SpecStr.floatValue = 1f;
            // Specular workflows without a map keep their specular color
            if ((_PBRWorkflow.floatValue != 1 && _PBRWorkflow.floatValue != 2) || _SpecGlossMap.textureValue)
                _SpecCol.colorValue = Color.white;
            _SharpSpecular.floatValue = 0f;
            _ColorPreservation.floatValue = 0f;
            _ShadowStr.floatValue = 1f;
            _ShadowToggle.floatValue = 1f;
            _ShadowConditions.floatValue = 1f;
            _ToonRampToggle.floatValue = 1f;
            _ShadowMode.floatValue = 0f;
            _RampWidth0.floatValue = 1f;
            _RampWidth1.floatValue = 1f;
            _RampWeight.floatValue = 0f;
            _RealtimeShadowToggle.floatValue = 1f;
            _DirShadowStr.floatValue = 1f;
            _DirShadowToon.floatValue = 1f;
            _PointShadowStr.floatValue = 1f;
            _PointShadowToon.floatValue = 1f;
            _SpotShadowStr.floatValue = 1f;
            _SpotShadowToon.floatValue = 1f;
            _AttenSmoothing.floatValue = 0f;
            _DitheredShadows.floatValue = 0f;
            _DirectAO.floatValue = 1f;
            _IndirectAO.floatValue = 0f;
            _LightingBasedIOR.floatValue = 0f;
            _RealtimeSpec.floatValue = 1;
        }

        void DoAdvancedReset(){
            DoRenderingReset();
            DoStencilReset();
        }

        void DoRenderingReset(){
            if (_BlendMode.floatValue != 5)
                _ZWrite.floatValue = 1f;
            else
                _ZWrite.floatValue = 0f;
            _ZTest.floatValue = 4f;
        }

        void DoStencilReset(){
            _StencilRef.floatValue = 1f;
            _StencilPass.floatValue = (float)UnityEngine.Rendering.StencilOp.Keep;
            _StencilFail.floatValue = (float)UnityEngine.Rendering.StencilOp.Keep;
            _StencilZFail.floatValue = (float)UnityEngine.Rendering.StencilOp.Keep;
            _StencilCompare.floatValue = (float)UnityEngine.Rendering.CompareFunction.Always;
            _OutlineStencilPass.floatValue = (float)UnityEngine.Rendering.StencilOp.Keep;
            _OutlineStencilCompare.floatValue = (float)UnityEngine.Rendering.CompareFunction.Always;
        }
    }
}