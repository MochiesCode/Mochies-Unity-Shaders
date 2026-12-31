#ifndef WATER_LAYERS_INCLUDED
#define WATER_LAYERS_INCLUDED

// The surface's texture layers. They all read at the water's rest position (or the mesh UV), and the flowing ones share one
// flow lookup

#if !defined(WATER_DEPTH_PASS)

float _FlowToggle, _FlowSpeed, _FlowStrength, _BlendNoiseSource, _VisualizeFlowmap;
// Which layers flow
float _NormalFlowToggle, _BaseColorFlowToggle, _RoughnessFlowToggle, _MetallicFlowToggle, _FoamFlowToggle;
float _Normal0StochasticToggle, _Normal1StochasticToggle, _BaseColorStochasticToggle;
float4 _NormalMap0_TexelSize, _NormalMap1_TexelSize;
int _FlowMapUV;
float2 _FlowMapScale, _BlendNoiseScale;
MOCHIE_DECLARE_TEX2D_NOSAMPLER(_FlowMap);
MOCHIE_DECLARE_TEX2D_NOSAMPLER(_BlendNoise);

bool IsFlowOn(){
    #if defined(WATER_TEXTURE_KEYWORDS) && !defined(_FLOW_ON)
        return false;
    #else
        return _FlowToggle == 1;
    #endif
}

// Two-phase flow (Vlachos 2010): a flowing layer reads at two offsets that slide along the flow and fade into each other, half
// a cycle apart
struct WaterFlow {
    float2 dir;
    float2 progress;
    float2 weight;
    float4 jump;
};

WaterFlow GetFlow(float2 flowUV, float2 uv, float2 rest){
    WaterFlow f;
    float4 flowMap = MOCHIE_SAMPLE_TEX2D_SAMPLER(_FlowMap, sampler_NormalMap0, flowUV * _FlowMapScale);
    float blendNoise = flowMap.a;
    [branch]
    if (_BlendNoiseSource == 1)
        blendNoise = MOCHIE_SAMPLE_TEX2D_SAMPLER_LOD(_BlendNoise, sampler_NormalMap0, uv * _BlendNoiseScale, 0).r;
    float2 dir = flowMap.rg * 2 - 1;
    WATER_PRO_SHORE_FLOW(dir, rest)
    f.dir = dir * (_FlowStrength * 0.1);
    float time = GetTime().y * _FlowSpeed + blendNoise;
    f.progress = frac(time + float2(0, 0.5));
    f.weight = 1 - abs(1 - 2 * f.progress);
    // Each restart jumps the layers a little, so the same pattern doesn't come back every cycle
    f.jump = frac((time - f.progress).xxyy * float4(0.1, 0.25, 0.1, 0.25)) + float4(0, 0, 0.5, 0.5);
    return f;
}

void GetFlowUVs(WaterFlow f, float2 uv, out float2 uv0, out float2 uv1){
    uv0 = uv - f.dir * f.progress.x + f.jump.xy;
    uv1 = uv - f.dir * f.progress.y + f.jump.zw;
}

// Stochastic sampling: three copies of a texture at random offsets, one for each corner of the triangle the pixel is in on a grid
// about a third of the texture wide, blended by how near each corner is, so the texture doesn't visibly repeat. A texture lays
// its grid out once and its two flowing layers share it, and the offsets come from an integer hash of the corner
struct StochasticTiles {
    float2 offsetA, offsetB, offsetC;
    float3 weights;
    float2 dx, dy;
};

float2 GetTileOffset(int2 corner){
    uint2 v = asuint(corner) * uint2(1597334673u, 3812015801u);
    uint n = (v.x ^ v.y) * 1597334673u;
    return float2(uint2(n, n * 3812015801u) >> 8) * (1.0 / 16777216.0);
}

StochasticTiles GetStochasticTiles(float2 uv){
    StochasticTiles t;
    float2 skewed = mul(float2x2(1, 0, -0.57735027, 1.15470054), uv * 3.464);
    float2 corner = floor(skewed);
    int2 cell = int2(corner);
    float3 bary;
    bary.xy = skewed - corner;
    bary.z = 1 - bary.x - bary.y;
    bool lower = bary.z > 0;
    t.weights = lower ? bary.zyx : float3(-bary.z, 1 - bary.y, 1 - bary.x);
    t.offsetA = GetTileOffset(cell + (lower ? int2(0, 0) : int2(1, 1)));
    t.offsetB = GetTileOffset(cell + (lower ? int2(0, 1) : int2(1, 0)));
    t.offsetC = GetTileOffset(cell + (lower ? int2(1, 0) : int2(0, 1)));
    t.dx = ddx(uv);
    t.dy = ddy(uv);
    return t;
}

float4 SampleStochastic(Texture2D tex, float2 uv, StochasticTiles t){
    return MOCHIE_SAMPLE_TEX2D_SAMPLER_GRAD(tex, sampler_NormalMap0, uv + t.offsetA, t.dx, t.dy) * t.weights.x
         + MOCHIE_SAMPLE_TEX2D_SAMPLER_GRAD(tex, sampler_NormalMap0, uv + t.offsetB, t.dx, t.dy) * t.weights.y
         + MOCHIE_SAMPLE_TEX2D_SAMPLER_GRAD(tex, sampler_NormalMap0, uv + t.offsetC, t.dx, t.dy) * t.weights.z;
}

// VR reads the detail normals over 2 pixels, since the head's small movements make sharper ones flicker
#if defined(USING_STEREO_MATRICES) && !defined(WATER_MOBILE)
    #define NORMAL_FOOTPRINT 2
#endif

// Three copies mixed have flatter bumps than one, most of all in the middle of each triangle, so the mixed slopes are scaled
// back to one copy's spread (Heitz and Neyret 2018)
float3 SampleStochasticNormal(Texture2D tex, float2 uv, float strength, StochasticTiles t){
    #if defined(NORMAL_FOOTPRINT)
        t.dx *= NORMAL_FOOTPRINT;
        t.dy *= NORMAL_FOOTPRINT;
    #endif
    float2 slope = UnpackScaleNormal(MOCHIE_SAMPLE_TEX2D_SAMPLER_GRAD(tex, sampler_NormalMap0, uv + t.offsetA, t.dx, t.dy), 1).xy * t.weights.x
                 + UnpackScaleNormal(MOCHIE_SAMPLE_TEX2D_SAMPLER_GRAD(tex, sampler_NormalMap0, uv + t.offsetB, t.dx, t.dy), 1).xy * t.weights.y
                 + UnpackScaleNormal(MOCHIE_SAMPLE_TEX2D_SAMPLER_GRAD(tex, sampler_NormalMap0, uv + t.offsetC, t.dx, t.dy), 1).xy * t.weights.z;
    slope *= strength * rsqrt(dot(t.weights, t.weights));
    return float3(slope, sqrt(1 - saturate(dot(slope, slope))));
}

float4 SampleTile(Texture2D tex, float2 uv, bool stochastic, StochasticTiles t){
    float4 col;
    [branch]
    if (stochastic)
        col = SampleStochastic(tex, uv, t);
    else
        col = MOCHIE_SAMPLE_TEX2D_SAMPLER(tex, sampler_NormalMap0, uv);
    return col;
}

float3 SampleNormalTile(Texture2D tex, float2 uv, float strength, bool stochastic, StochasticTiles t){
    float3 normal;
    [branch]
    if (stochastic)
        normal = SampleStochasticNormal(tex, uv, strength, t);
    else {
        #if defined(NORMAL_FOOTPRINT)
            normal = UnpackScaleNormal(MOCHIE_SAMPLE_TEX2D_SAMPLER_GRAD(tex, sampler_NormalMap0, uv, ddx(uv) * NORMAL_FOOTPRINT, ddy(uv) * NORMAL_FOOTPRINT), strength);
        #else
            normal = UnpackScaleNormal(MOCHIE_SAMPLE_TEX2D_SAMPLER(tex, sampler_NormalMap0, uv), strength);
        #endif
    }
    return normal;
}

// A texture layer, read twice when it flows and three times as often when it's stochastic
float4 SampleLayer(Texture2D tex, float2 uv, bool flowing, WaterFlow f, bool stochastic){
    StochasticTiles t = (StochasticTiles)0;
    [branch]
    if (stochastic)
        t = GetStochasticTiles(uv);
    float4 col;
    [branch]
    if (flowing){
        float2 uv0, uv1;
        GetFlowUVs(f, uv, uv0, uv1);
        col = SampleTile(tex, uv0, stochastic, t) * f.weight.x + SampleTile(tex, uv1, stochastic, t) * f.weight.y;
    }
    else
        col = SampleTile(tex, uv, stochastic, t);
    return col;
}

float3 SampleDetailNormal(Texture2D tex, float2 uv, float strength, bool flowing, WaterFlow f, bool stochastic){
    StochasticTiles t = (StochasticTiles)0;
    [branch]
    if (stochastic)
        t = GetStochasticTiles(uv);
    float3 normal;
    [branch]
    if (flowing){
        float2 uv0, uv1;
        GetFlowUVs(f, uv, uv0, uv1);
        normal = SampleNormalTile(tex, uv0, strength, stochastic, t) * f.weight.x + SampleNormalTile(tex, uv1, strength, stochastic, t) * f.weight.y;
    }
    else
        normal = SampleNormalTile(tex, uv, strength, stochastic, t);
    return normal;
}

#if defined(_NORMALMAP_FLIPBOOK_ON)
    float3 SampleNormalFlipbook(float2 uv, FlipbookFrames f){
        #if defined(NORMAL_FOOTPRINT)
            float2 dx = ddx(uv) * NORMAL_FOOTPRINT;
            float2 dy = ddy(uv) * NORMAL_FOOTPRINT;
            float4 a = _NormalMapFlipbook.SampleGrad(sampler_NormalMapFlipbook, float3(uv, f.frame0), dx, dy);
            float4 b = _NormalMapFlipbook.SampleGrad(sampler_NormalMapFlipbook, float3(uv, f.frame1), dx, dy);
        #else
            float4 a = _NormalMapFlipbook.Sample(sampler_NormalMapFlipbook, float3(uv, f.frame0));
            float4 b = _NormalMapFlipbook.Sample(sampler_NormalMapFlipbook, float3(uv, f.frame1));
        #endif
        return UnpackScaleNormal(lerp(a, b, f.blend), _NormalMapFlipbookStrength);
    }

    // The flipbook in place of the two maps, as today's: one tile read between two frames, flowing like the maps
    float3 GetDetailNormal(float2 uv, bool flowing, WaterFlow f){
        float width, height, frames;
        _NormalMapFlipbook.GetDimensions(width, height, frames);
        FlipbookFrames frame = GetFlipbookFrames(frames, _NormalMapFlipbookSpeed);
        uv *= _NormalMapFlipbookScale;
        float3 normal;
        [branch]
        if (flowing){
            float2 uv0, uv1;
            GetFlowUVs(f, uv, uv0, uv1);
            normal = SampleNormalFlipbook(uv0, frame) * f.weight.x + SampleNormalFlipbook(uv1, frame) * f.weight.y;
        }
        else {
            normal = SampleNormalFlipbook(uv, frame);
        }
        return normal;
    }
#else
    // An empty slot isn't read: Unity's default textures are 4 texels wide
    float3 GetDetailNormal(float2 uv, bool flowing, WaterFlow f){
        float time = GetTime().y * 0.1;
        float3 normal0 = float3(0, 0, 1);
        float3 normal1 = float3(0, 0, 1);
        [branch]
        if (_NormalMap0_TexelSize.z > 4)
            normal0 = SampleDetailNormal(_NormalMap0, (uv + _NormalMapScroll0 * time) * _NormalMapScale0, _NormalStr0, flowing, f, _Normal0StochasticToggle == 1);
        [branch]
        if (_NormalMap1_TexelSize.z > 4)
            normal1 = SampleDetailNormal(_NormalMap1, (uv + _NormalMapScroll1 * time) * _NormalMapScale1, _NormalStr1, flowing, f, _Normal1StochasticToggle == 1);
        return BlendNormals(normal0, normal1);
    }
#endif

// Foam: every source adds to one coverage, and one foam material draws it, cut sharply by the coverage like the approved crest
// foam: thin coverage shows only the brightest strands, thick coverage fills them in
float _FoamToggle, _FoamThreshold, _FoamThreshold2, _FoamRoughness, _FoamNoiseTexStrength, _FoamNormalToggle, _FoamNormalStrength;
float _EdgeFoamToggle, _FoamPower, _FoamEdgeStrength, _CrestFoamToggle, _CrestFoamThreshold, _CrestFoamStrength;
float _PlacedFoamToggle, _FoamMode, _FoamStrength, _FoamSwayStrength, _FoamSwayThreshold;
int _FoamVertexColorChannel, _FoamMapUVSet;
float2 _FoamTexScale, _FoamTexScroll, _FoamTex2Scale, _FoamNoiseTexScale, _FoamNoiseTexScroll;
float4 _FoamColor, _FoamMap_ST;
float4 _FoamTex_TexelSize, _FoamTex2_TexelSize;
// 1 where the texture carries its strands' cores in its alpha (set by the editor)
float _FoamTexCore, _FoamTex2Core;
MOCHIE_DECLARE_TEX2D_NOSAMPLER(_FoamTex);
MOCHIE_DECLARE_TEX2D_NOSAMPLER(_FoamTex2);
MOCHIE_DECLARE_TEX2D_NOSAMPLER(_FoamNoiseTex);
MOCHIE_DECLARE_TEX2D_NOSAMPLER(_FoamMap);

bool IsFoamOn(){
    #if defined(WATER_TEXTURE_KEYWORDS) && !defined(_FOAM_ON)
        return false;
    #else
        return _FoamToggle == 1;
    #endif
}

struct WaterFoam {
    float cover;
    // How much light the foam holds back from the side facing away from it, 0 to 1
    float thickness;
    float3 albedo;
    // The foam's bumps in the surface's texture space, for its diffuse light only
    float3 normal;
};

// Edge foam from the water's thickness along the view (below 0 where it isn't known)
float GetEdgeFoam(float thickness){
    return _EdgeFoamToggle == 1 && thickness >= 0 ? saturate(pow(saturate(1 - thickness / 20), _FoamPower) * _FoamEdgeStrength) : 0;
}

// The edge foam, crest foam from how much the waves fold, and the foam the waves leave themselves. That foam comes from the same
// breaking crests, so it shows where it's more than the crest foam instead of adding to it
// Crest foam's share of the pixel. The waves too short for the pixel fade out of its folding, so their folding is taken as spread
// around it by the slope variance they lost, and the foam is its expected share past Threshold. Near the camera nothing is lost
float GetCrestFoam(float folding, float lostVariance){
    float scale = _CrestFoamStrength / max(1 - _CrestFoamThreshold, 0.0001);
    float past = 1 - folding - _CrestFoamThreshold;
    float spread = max(sqrt(max(lostVariance, 0)), 1e-4);
    // Clamped, so the normal distribution's terms can't overflow where nothing is lost
    float z = clamp(past / spread, -10, 10);
    float below = 1 / (1 + exp(-1.702 * z));
    float density = 0.3989423 * exp(-0.5 * z * z);
    return saturate((past * below + spread * density) * scale);
}

float GetFoamCoverage(float edge, float folding, float lostVariance, float placed, float waveFoam){
    float crest = 0;
    if (_CrestFoamToggle == 1)
        crest = GetCrestFoam(folding, lostVariance);
    float place = _PlacedFoamToggle == 1 ? saturate(placed * _FoamStrength) : 0;
    return 1 - (1 - edge) * (1 - max(crest, saturate(waveFoam))) * (1 - place);
}

float GetFoamShade(float3 rgb, float alpha, float threshold){
    return alpha * max(dot(rgb, 1.0 / 3) - threshold, 0) / max(1 - threshold, 0.0001);
}

float4 SampleFoamTex(Texture2D tex, float2 uv, float2 dx, float2 dy, bool flowing, WaterFlow f){
    float4 col;
    [branch]
    if (flowing){
        float2 uv0, uv1;
        GetFlowUVs(f, uv, uv0, uv1);
        col = MOCHIE_SAMPLE_TEX2D_SAMPLER_GRAD(tex, sampler_NormalMap0, uv0, dx, dy) * f.weight.x
            + MOCHIE_SAMPLE_TEX2D_SAMPLER_GRAD(tex, sampler_NormalMap0, uv1, dx, dy) * f.weight.y;
    }
    else {
        col = MOCHIE_SAMPLE_TEX2D_SAMPLER_GRAD(tex, sampler_NormalMap0, uv, dx, dy);
    }
    return col;
}

// The strands' cores, which peak in their middles. Thin coverage then shrinks each strand towards its middle instead of cutting
// through it where the coverage runs out, so the foam's outline is made of whole strands. The included foam textures carry them
// baked in their alpha (raw.a), and other textures are read again three mips blurrier
float GetFoamCore(Texture2D tex, float4 raw, bool baked, float2 uv, float2 dx, float2 dy, bool flowing, WaterFlow f, float shade, float threshold){
    float blurred;
    [branch]
    if (baked)
        blurred = GetFoamShade(raw.a * _FoamColor.rgb, _FoamColor.a, threshold);
    else {
        float4 b = SampleFoamTex(tex, uv, dx * 8, dy * 8, flowing, f);
        blurred = GetFoamShade(b.rgb * _FoamColor.rgb, b.a * _FoamColor.a, threshold);
    }
    return sqrt(shade * blurred);
}

// Bumps from the foam texture's red channel one mip blurrier than the pixel's, a texel apart, so they match the old slope maps
float3 GetFoamNormal(float2 uv, float2 dx, float2 dy){
    float2 size = _FoamTex_TexelSize.zw;
    float footprint = max(dot(dx * size, dx * size), dot(dy * size, dy * size));
    float lod = max(0.5 * log2(max(footprint, 1e-8)) + 1, 0);
    float2 mipSize = size * exp2(-lod);
    float2 texel = 1 / mipSize;
    float height = MOCHIE_SAMPLE_TEX2D_SAMPLER_LOD(_FoamTex, sampler_NormalMap0, uv, lod).r;
    float heightX = MOCHIE_SAMPLE_TEX2D_SAMPLER_LOD(_FoamTex, sampler_NormalMap0, uv + float2(texel.x, 0), lod).r;
    float heightY = MOCHIE_SAMPLE_TEX2D_SAMPLER_LOD(_FoamTex, sampler_NormalMap0, uv + float2(0, texel.y), lod).r;
    float2 slope = float2(heightX - height, heightY - height) * mipSize * (_FoamNormalStrength * 0.01);
    return normalize(float3(-slope, 1));
}

// How far thin foam's strands sway at Sway Strength 1, in texture coordinates per unit of the detail normals' slope
#define FOAM_SWAY 0.008

WaterFoam GetFoam(float cover, float2 uv, float2 slope, bool flowing, WaterFlow f){
    float time = GetTime().y * 0.1;
    float2 foamUV = (uv + _FoamTexScroll * time) * _FoamTexScale;
    float2 laceUV = (uv + _FoamTexScroll * time) * _FoamTex2Scale;
    float2 noiseUV = (uv + _FoamNoiseTexScroll * time) * _FoamNoiseTexScale;
    // Gradients from before the flow's jumps and the sway, and outside the per-pixel branch
    float2 dx = ddx(foamUV), dy = ddy(foamUV);
    float2 laceDx = ddx(laceUV), laceDy = ddy(laceUV);
    float2 noiseDx = ddx(noiseUV), noiseDy = ddy(noiseUV);
    WaterFoam foam;
    foam.cover = 0;
    foam.thickness = 0;
    foam.albedo = 0;
    foam.normal = float3(0, 0, 1);
    // Under 5% coverage the textures aren't read, so the coverage starts from 0 there, or the foam would stop at a hard line
    [branch]
    if (cover > 0.05){
        cover = (cover - 0.05) / 0.95;
        #if !defined(WATER_MOBILE)
            float noise = dot(MOCHIE_SAMPLE_TEX2D_SAMPLER_GRAD(_FoamNoiseTex, sampler_NormalMap0, noiseUV, noiseDx, noiseDy).rgb, 1.0 / 3);
            cover *= lerp(1, noise, _FoamNoiseTexStrength);
        #endif
        // The strands ride the ripples, more where the coverage is thin, and still from Sway Threshold up (never, above 1). The coverage's noise stays put
        float thin = saturate(1 - cover / max(_FoamSwayThreshold, 0.001));
        thin *= thin;
        float2 sway = slope * (FOAM_SWAY * _FoamSwayStrength) * thin * thin;
        foamUV += sway * _FoamTexScale;
        laceUV += sway * _FoamTex2Scale;
        float4 raw = SampleFoamTex(_FoamTex, foamUV, dx, dy, flowing, f);
        float4 strands = raw * _FoamColor;
        bool baked = _FoamTexCore == 1;
        float shade = GetFoamShade(strands.rgb, baked ? _FoamColor.a : strands.a, _FoamThreshold);
        float core = GetFoamCore(_FoamTex, raw, baked, foamUV, dx, dy, flowing, f, shade, _FoamThreshold);
        shade = lerp(core, shade, cover);
        foam.albedo = strands.rgb;
        [branch]
        if (_FoamTex2_TexelSize.z > 4){
            float4 laceRaw = SampleFoamTex(_FoamTex2, laceUV, laceDx, laceDy, flowing, f);
            float4 lace = laceRaw * _FoamColor;
            bool laceBaked = _FoamTex2Core == 1;
            float laceShade = GetFoamShade(lace.rgb, laceBaked ? _FoamColor.a : lace.a, _FoamThreshold2);
            float laceCore = GetFoamCore(_FoamTex2, laceRaw, laceBaked, laceUV, laceDx, laceDy, flowing, f, laceShade, _FoamThreshold2);
            laceShade = lerp(laceCore, laceShade, cover);
            foam.albedo = laceShade > shade ? lace.rgb : foam.albedo;
            shade = max(shade, laceShade);
            core = max(core, laceCore);
        }
        // Thick in the strands' middles where the coverage is full, thin at their outlines and where it runs out
        foam.thickness = saturate(core * cover);
        // The cut stays a pixel wide however many texels the pixel covers. Far off, where a pixel spans 32 to 128 texels and more,
        // the mips average the strands into a grey the cut never lets through, so it gives way to the share of the strands the
        // coverage would let through, about its square
        float2 texels = max(abs(dx), abs(dy)) * _FoamTex_TexelSize.zw;
        float spanned = max(1, max(texels.x, texels.y));
        float cut = saturate((shade - 1 + cover) / (0.08 * spanned));
        foam.cover = lerp(cut, saturate(cover * cover), saturate((log2(spanned) - 5) / 2));
        // Flowing foam fades its bumps between the two layers like its color, or the bumps would jump to the other layer's
        // pattern where they hand over, which sweeps across the foam as a line twice a flow cycle
        [branch]
        if (_FoamNormalToggle == 1 && foam.cover > 0){
            [branch]
            if (flowing){
                float2 uv0, uv1;
                GetFlowUVs(f, foamUV, uv0, uv1);
                foam.normal = normalize(GetFoamNormal(uv0, dx, dy) * f.weight.x + GetFoamNormal(uv1, dx, dy) * f.weight.y);
            }
            else
                foam.normal = GetFoamNormal(foamUV, dx, dy);
        }
    }
    return foam;
}

// Emission, which can follow the flow and AudioLink
float _EmissionToggle, _EmissionDistortionStrength, _EmissionFlowToggle, _AudioLink, _AudioLinkStrength;
int _AudioLinkBand;
float4 _EmissionColor, _EmissionMap_ST;
float2 _EmissionMapScroll;
MOCHIE_DECLARE_TEX2D_NOSAMPLER(_EmissionMap);

bool IsEmissionOn(){
    #if defined(WATER_TEXTURE_KEYWORDS) && !defined(_EMISSION_ON)
        return false;
    #else
        return _EmissionToggle == 1;
    #endif
}

bool IsAudioLinkOn(){
    #if defined(WATER_TEXTURE_KEYWORDS) && !defined(_AUDIOLINK_ON)
        return false;
    #else
        return _AudioLink == 1;
    #endif
}

float GetAudioLinkBand(int band){
    float level = 1;
    if (AudioLinkIsAvailable())
        level = AudioLinkData(ALPASS_AUDIOLINK + uint2(0, band)).r;
    return level;
}

float3 GetEmission(float2 uv, float2 distortion, bool flowing, WaterFlow f){
    float2 emissionUV = TRANSFORM_TEX(uv, _EmissionMap) + _EmissionMapScroll * GetTime().y * 0.1 + distortion * _EmissionDistortionStrength;
    float3 emission = SampleLayer(_EmissionMap, emissionUV, flowing && _EmissionFlowToggle == 1, f, false).rgb * _EmissionColor.rgb;
    [branch]
    if (IsAudioLinkOn())
        emission *= lerp(1, GetAudioLinkBand(_AudioLinkBand), _AudioLinkStrength);
    return emission;
}

// Rain: the shared ripples Standard and Splat use, masked by the Ripple Mask's green channel
float _RainToggle, _RippleScale, _RippleSpeed, _RippleStr, _RippleSize, _RippleDensity;
float4 _RippleMask_ST, _RippleMask_TexelSize;
MOCHIE_DECLARE_TEX2D_NOSAMPLER(_RippleMask);

bool IsRainOn(){
    #if defined(WATER_TEXTURE_KEYWORDS) && !defined(_RAIN_ON)
        return false;
    #else
        return _RainToggle == 1;
    #endif
}

float3 GetRainNormal(float2 uv){
    float mask = 1;
    [branch]
    if (_RippleMask_TexelSize.z > 4)
        mask = MOCHIE_SAMPLE_TEX2D_SAMPLER(_RippleMask, sampler_NormalMap0, TRANSFORM_TEX(uv, _RippleMask)).g;
    return GetRipplesNormal(uv, float4(ddx(uv), ddy(uv)), _RippleScale, _RippleStr * mask, _RippleSpeed, _RippleSize, _RippleDensity);
}

// Edge fade: the water fades out where it gets thin against what's under it
float _EdgeFadeToggle, _EdgeFadePower, _EdgeFadeOffset;

float GetEdgeFade(float thickness){
    float fade = 1 - saturate(pow(saturate(1 - thickness / 20), _EdgeFadePower));
    return saturate(fade * (1 + _EdgeFadeOffset) - _EdgeFadeOffset);
}

// Diffuse light on the foam: the probes or volumes along its bumped normal, plus a realtime sun
// local is the lightmap's or volume's light along the normal, and how much of it replaces the probes' (w)
float3 GetFoamLight(WaterLight light, float3 normal, float sunVisibility, float skyVisibility, float4 local){
    float3 diffuse = lerp(max(ShadeSH9(float4(normal, 1)), 0) * skyVisibility, max(local.rgb, 0), saturate(local.w)) * max(local.w, 1);
    if (HasRealtimeSun())
        diffuse += light.sun * (saturate(dot(normal, light.dir)) * sunVisibility);
    return diffuse;
}

// The share of the light on the foam's far side that scatters through it
float GetFoamTransmission(float thickness){
    return exp2(-4 * thickness);
}

#endif

#endif // WATER_LAYERS_INCLUDED
