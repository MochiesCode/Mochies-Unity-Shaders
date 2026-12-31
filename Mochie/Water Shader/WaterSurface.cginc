#ifndef WATER_SURFACE_INCLUDED
#define WATER_SURFACE_INCLUDED

float _VertOffsetToggle;
int _WaveToggle0, _WaveToggle1, _WaveToggle2, _WaveToggle3;
float _WaveSpeedGlobal, _WaveSpeed0, _WaveSpeed1, _WaveSpeed2, _WaveSpeed3;
float _WaveScaleGlobal, _WaveScale0, _WaveScale1, _WaveScale2, _WaveScale3;
float _WaveStrengthGlobal, _WaveStrength0, _WaveStrength1, _WaveStrength2, _WaveStrength3;
float _WaveDirectionGlobal, _WaveDirection0, _WaveDirection1, _WaveDirection2, _WaveDirection3;
float _WaveWarpStrength, _WaveWarpScale, _WaveWarpSpeed;
// The flipbooks share their scale, so a normal map flipbook and a wave flipbook made together line up, as today's
float2 _NormalMapFlipbookScale;
float _NormalMapFlipbookStrength, _NormalMapFlipbookSpeed;
// The mesh's UVs from its own xz: uv = (dot(_RestToUV0.xyz, (x, z, 1)), dot(_RestToUV1.xyz, (x, z, 1))), fitted by the editor. In UV
// mode that's the rest position. World mode only fits them for the Wave Mask
float4 _RestToUV0, _RestToUV1;
int _TexCoordSpace;
float _GlobalTexCoordScaleUV, _GlobalTexCoordScaleWorld;

// Waves and textures follow the world, or the object in UV mode
bool IsWorldSpace(){
    return _TexCoordSpace == 1;
}

// D3D11 allows 16 samplers, and Light Volumes, AreaLit and LTCGI take 7 of them, so the water's maps and data textures share these
SamplerState water_trilinear_clamp_sampler;
SamplerState water_trilinear_repeat_sampler;

// The water map (WaterVisibility.cginc reads the rest of it). Its coarse slice's a is the distance to the water's edge, the
// shores and everything through the surface, for Edge Calm
MOCHIE_DECLARE_TEX2DARRAY_NOSAMPLER(_WaterMap);
#define sampler_WaterMap water_trilinear_clamp_sampler
float4 _WaterMapUV;
float _EdgeCalm;

// How much the waves calm down toward the water's edge: fully at it, not at all past Edge Calm's meters. The area field's CRTs
// don't have the water's object to world, so there it only works in world space, which their shore waves need anyway
float GetEdgeCalm(float2 rest){
    float calm = 0;
    #if defined(WATER_AREA_FIELD_INCLUDED)
        if (!IsWorldSpace())
            return 0;
    #endif
    [branch]
    if (_EdgeCalm > 0 && _WaterMapUV.x > 0){
        float2 xz = IsWorldSpace() ? rest : mul(unity_ObjectToWorld, float4(rest.x, 0, rest.y, 1)).xz;
        float2 uv = xz * _WaterMapUV.xy + _WaterMapUV.zw;
        [branch]
        if (all(saturate(uv) == uv))
            calm = 1 - smoothstep(0, _EdgeCalm, MOCHIE_SAMPLE_TEX2DARRAY_LOD(_WaterMap, float3(uv, 0), 0).a);
    }
    return calm;
}

// The Wave Mask's channel on the mesh's UVs: 1 keeps the waves, 0 calms them fully
MOCHIE_DECLARE_TEX2D_NOSAMPLER(_VertexOffsetMask);
float4 _VertexOffsetMask_ST, _VertexOffsetMask_TexelSize;
int _VertexOffsetMaskChannel;
float _VertexOffsetMaskStrength;
#if defined(WATER_AREA_FIELD_INCLUDED)
    float4 _WaterWorldToObject0, _WaterWorldToObject2;
#endif

float GetWaveMask(float2 rest){
    float mask = 1;
    #if !defined(WATER_TEXTURE_KEYWORDS) || defined(_WAVE_MASK_ON)
        [branch]
        if (_VertexOffsetMaskStrength > 0 && _VertexOffsetMask_TexelSize.z > 4){
            float2 meshXZ = rest;
            if (IsWorldSpace()){
                #if defined(WATER_AREA_FIELD_INCLUDED)
                    float4 p = float4(rest.x, 0, rest.y, 1);
                    meshXZ = float2(dot(_WaterWorldToObject0, p), dot(_WaterWorldToObject2, p));
                #else
                    meshXZ = mul(unity_WorldToObject, float4(rest.x, 0, rest.y, 1)).xz;
                #endif
            }
            float2 uv = float2(dot(_RestToUV0.xyz, float3(meshXZ, 1)), dot(_RestToUV1.xyz, float3(meshXZ, 1)));
            float4 tex = MOCHIE_SAMPLE_TEX2D_SAMPLER_LOD(_VertexOffsetMask, water_trilinear_repeat_sampler, uv * _VertexOffsetMask_ST.xy + _VertexOffsetMask_ST.zw, 0);
            mask = lerp(1, ChannelCheck(tex, _VertexOffsetMaskChannel), _VertexOffsetMaskStrength);
        }
    #endif
    return mask;
}

float2 GetRestPos(float3 objectPos, float3 worldPos){
    return IsWorldSpace() ? worldPos.xz : objectPos.xz;
}

float3 WaveOffsetToObject(float3 offset){
    return IsWorldSpace() ? mul((float3x3)unity_WorldToObject, offset) : offset;
}

float3 WaveVectorToWorld(float3 v){
    return IsWorldSpace() ? v : mul((float3x3)unity_ObjectToWorld, v);
}

// The rest surface's up in world space (xyz) and the handedness the waves' tangent frame turns into (w)
float4 GetSurfaceFrame(){
    float handedness = IsWorldSpace() ? 1 : sign(determinant((float3x3)unity_ObjectToWorld));
    float3 up = normalize(cross(WaveVectorToWorld(float3(0, 0, 1)), WaveVectorToWorld(float3(1, 0, 0)))) * handedness;
    return float4(up, handedness);
}

// The surface at a rest position: how far it moved, how it moves per meter of rest x (tangent) and z (binormal), and the foam
// the waves themselves leave there
struct WaterSurface {
    float3 offset;
    float3 tangent;
    float3 binormal;
    float foam;
};

float GetHourFraction(){
    return fmod(GetTime().y, 3600) / 3600;
}

// Waves turn a whole number of times an hour, so the hour wrap doesn't jump
float GetWaveTurn(float rate){
    return UNITY_TWO_PI * frac(round(rate * (3600 / UNITY_TWO_PI)) * GetHourFraction());
}

// A flipbook's two frames now and how far it is from the first to the second. Like the waves it loops a whole number of times an
// hour, so the hour wrap doesn't jump
struct FlipbookFrames {
    float frame0;
    float frame1;
    float blend;
};

FlipbookFrames GetFlipbookFrames(float frames, float speed){
    frames = max(frames, 1);
    float t = frac(GetHourFraction() * round(3600 * speed / frames)) * frames;
    FlipbookFrames f;
    f.frame0 = min(floor(t), frames - 1);
    f.frame1 = f.frame0 + 1 < frames ? f.frame0 + 1 : 0;
    f.blend = t - f.frame0;
    return f;
}

// Where the flipbooks read at a rest position: the detail normals' texture coordinates at the flipbooks' scale
float2 GetFlipbookUV(float2 rest){
    float2 uv = IsWorldSpace() ? -rest * abs(_GlobalTexCoordScaleWorld)
        : float2(dot(_RestToUV0.xyz, float3(rest, 1)), dot(_RestToUV1.xyz, float3(rest, 1))) * abs(_GlobalTexCoordScaleUV);
    return uv * _NormalMapFlipbookScale;
}

// How the flipbooks' coordinates change per meter of rest position: _m00 and _m10 per rest x, _m01 and _m11 per rest z
float2x2 GetFlipbookUVPerRest(){
    float2x2 perRest = IsWorldSpace() ? float2x2(-1, 0, 0, -1) * abs(_GlobalTexCoordScaleWorld)
        : float2x2(_RestToUV0.xy, _RestToUV1.xy) * abs(_GlobalTexCoordScaleUV);
    return float2x2(perRest[0] * _NormalMapFlipbookScale.x, perRest[1] * _NormalMapFlipbookScale.y);
}

// The directions the mesh's UVs run along over its own xz, u in the first row and v in the second
float2x2 GetMeshUVDirections(){
    float side = determinant(float2x2(_RestToUV0.xy, _RestToUV1.xy)) < 0 ? -1 : 1;
    return float2x2(normalize(float2(_RestToUV1.y, -_RestToUV1.x) * side + 1e-8), normalize(float2(-_RestToUV0.y, _RestToUV0.x) * side + 1e-8));
}

// A texture's bumps as tilts along rest x and z
float2 GetBumpTilt(float2 bumps){
    float2 tilt = -bumps;
    [branch]
    if (!IsWorldSpace())
        tilt = mul(bumps, GetMeshUVDirections());
    return tilt;
}

// The surface's texture coordinates per meter of world xz, and at world xz 0, for code without a surface pixel to read them from.
// In UV mode they come from the editor's fit of the mesh's UVs at the rest height
float2x2 GetSurfaceUVPerMeter(float restHeight, out float2 uvAtOrigin){
    if (IsWorldSpace()){
        float worldScale = abs(_GlobalTexCoordScaleWorld);
        uvAtOrigin = 0;
        return float2x2(-worldScale, 0, 0, -worldScale);
    }
    float scale = abs(_GlobalTexCoordScaleUV);
    float2x2 uvPerRest = float2x2(_RestToUV0.xy, _RestToUV1.xy);
    float2x2 restPerMeter = float2x2(unity_WorldToObject._m00, unity_WorldToObject._m02, unity_WorldToObject._m20, unity_WorldToObject._m22);
    float2 restAtOrigin = float2(unity_WorldToObject._m01, unity_WorldToObject._m21) * restHeight + float2(unity_WorldToObject._m03, unity_WorldToObject._m23);
    uvAtOrigin = (mul(uvPerRest, restAtOrigin) + float2(_RestToUV0.z, _RestToUV1.z)) * scale;
    return mul(uvPerRest, restPerMeter) * scale;
}

#if defined(_VERT_FLIPBOOK_ON)
    MOCHIE_DECLARE_TEX2DARRAY_NOSAMPLER(_VertOffsetFlipbook);
    float4 _VertOffsetFlipbook_TexelSize;
    float _VertOffsetFlipbookStrength, _VertOffsetFlipbookSpeed;
    // The mip a pixel reads the wave flipbook at, set where the pixels evaluate the surface. Vertices and height queries read mip 0
    static float flipbookWaveLod = 0;

    float GetFlipbookWaveLod(float2 rest){
        float2 texels = GetFlipbookUV(rest) * _VertOffsetFlipbook_TexelSize.zw;
        float2 dx = ddx(texels), dy = ddy(texels);
        return max(0.5 * log2(max(max(dot(dx, dx), dot(dy, dy)), 1e-8)), 0);
    }

    // The wave flipbook moves the surface as today's: red against the texture's x, green against its y, each divided by the
    // flipbook's scale, and blue up, all around 0.5. It doesn't tilt the surface, since the normal map flipbook made with it
    // carries its slopes in finer detail
    void AddFlipbookWaves(inout WaterSurface s, float2 rest, float lod, float strength){
        float width, height, frames;
        _VertOffsetFlipbook.GetDimensions(width, height, frames);
        FlipbookFrames f = GetFlipbookFrames(frames, _VertOffsetFlipbookSpeed);
        float2 uv = GetFlipbookUV(rest);
        float3 a = _VertOffsetFlipbook.SampleLevel(water_trilinear_repeat_sampler, float3(uv, f.frame0), lod).rgb;
        float3 b = _VertOffsetFlipbook.SampleLevel(water_trilinear_repeat_sampler, float3(uv, f.frame1), lod).rgb;
        float3 move = (lerp(a, b, f.blend) - 0.5) * (_VertOffsetFlipbookStrength * strength);
        // The rest directions the texture's x and y run along
        float2x2 m = GetFlipbookUVPerRest();
        float handedness = sign(determinant(m));
        float2 alongX = normalize(float2(m._m11, -m._m10) * handedness + 1e-8);
        float2 alongY = normalize(float2(-m._m01, m._m00) * handedness + 1e-8);
        float2 scale = max(abs(_NormalMapFlipbookScale), 0.0001);
        float2 sideways = alongX * (move.x / scale.x) + alongY * (move.y / scale.y);
        s.offset += float3(-sideways.x, move.z, -sideways.y);
    }
#endif

float2 WarpWavePos(float2 pos){
    #if !defined(WATER_MOBILE)
        if (_WaveWarpStrength > 0 && _TANoiseTex_TexelSize.z >= 64)
            pos += (tanoise3(float3(pos * _WaveWarpScale, GetFoldedTime() * _WaveWarpSpeed)).xy * 2 - 1) * _WaveWarpStrength;
    #endif
    return pos;
}

// What the waves are the same for everywhere, per wave: the wave vector (xy, radians per meter), the phase (z) and the height
// (w, 0 when off). Worked out once per vertex and handed to the pixels flat
struct GerstnerWaves {
    float4 wave[4];
};

GerstnerWaves GetGerstnerWaves(){
    GerstnerWaves w;
    float strengths[4] = {_WaveStrength0, _WaveStrength1, _WaveStrength2, _WaveStrength3};
    float scales[4] = {_WaveScale0, _WaveScale1 * 1.1371, _WaveScale2 * 0.8913, _WaveScale3 * 1.3819};
    float speeds[4] = {_WaveSpeed0, _WaveSpeed1, _WaveSpeed2, _WaveSpeed3};
    float rotations[4] = {_WaveDirection0, _WaveDirection1, _WaveDirection2, _WaveDirection3};
    float offsets[4] = {0, 1.7, 3.9, 5.3};
    int toggles[4] = {_WaveToggle0, _WaveToggle1, _WaveToggle2, _WaveToggle3};
    [unroll]
    for (int n = 0; n < 4; n++){
        float k = UNITY_TWO_PI / max(abs(scales[n] * _WaveScaleGlobal), 0.001);
        float2 dir = Rotate2D(float2(0, 1), rotations[n] + _WaveDirectionGlobal);
        float phase = offsets[n] - GetWaveTurn(sqrt(9.8 * k) * 0.2 * speeds[n] * _WaveSpeedGlobal);
        bool on = _VertOffsetToggle == 1 && toggles[n] == 1 && strengths[n] > 0;
        w.wave[n] = float4(dir * k, phase, on ? strengths[n] * _WaveStrengthGlobal / k : 0);
    }
    return w;
}

// shore fades the waves and their warp out where other waves take over
// The waves too short for a pixel: each fades out smoothly from 4 pixels a wavelength to about 1.7, measured from the rest
// position's steps across the screen together, so far water doesn't alias them into moiré, noise and patterns that slide, and
// the fades have no corners. Returns the slope variance the faded part held, which the surface's roughness takes some of instead
// VR fades them from 8 pixels to about 3.3, since the head's small movements make shorter ones flicker
float FilterPixelWaves(inout GerstnerWaves w, float2 restDX, float2 restDY){
    float variance = 0;
    [unroll]
    for (int n = 0; n < 4; n++){
        float cycles = length(float2(dot(w.wave[n].xy, restDX), dot(w.wave[n].xy, restDY))) / UNITY_TWO_PI;
        #if defined(USING_STEREO_MATRICES)
            float keep = 1 - smoothstep(0.125, 0.3, cycles);
        #else
            float keep = 1 - smoothstep(0.25, 0.6, cycles);
        #endif
        float slope = w.wave[n].w * length(w.wave[n].xy);
        variance += (1 - keep * keep) * 0.5 * slope * slope;
        w.wave[n].w *= keep;
    }
    return variance;
}

void AddGerstnerWaves(inout WaterSurface s, GerstnerWaves w, float2 rest, bool slopes, float shore){
    float2 pos = lerp(WarpWavePos(rest), rest, shore);
    [unroll]
    for (int n = 0; n < 4; n++){
        float4 wave = w.wave[n];
        wave.w *= 1 - shore;
        [branch]
        if (wave.w != 0){
            float sinF, cosF;
            sincos(dot(wave.xy, pos) + wave.z, sinF, cosF);
            float across = wave.w * rsqrt(dot(wave.xy, wave.xy));
            s.offset += float3(wave.x * across * cosF, wave.w * sinF, wave.y * across * cosF);
            if (slopes){
                s.tangent += float3(-wave.x * wave.x * across * sinF, wave.x * wave.w * cosF, -wave.x * wave.y * across * sinF);
                s.binormal += float3(-wave.x * wave.y * across * sinF, wave.y * wave.w * cosF, -wave.y * wave.y * across * sinF);
            }
        }
    }
}

#if defined(WATER_PRO)
    #include "Assets/Mochie Pro/Water Shader/WaterOcean.cginc"
    #include "Assets/Mochie Pro/Water Shader/WaterFFT.cginc"
    #include "Assets/Mochie Pro/Water Shader/WaterShore.cginc"
#endif

// The Wave Mask scales every wave toward the rest surface
void ScaleWaterSurface(inout WaterSurface s, float scale){
    s.offset *= scale;
    s.tangent = lerp(float3(1, 0, 0), s.tangent, scale);
    s.binormal = lerp(float3(0, 0, 1), s.binormal, scale);
    s.foam *= scale;
}

// Every feature that needs the waves gets them here. lod is the detail the Pro waves are read at
WaterSurface GetWaterSurface(GerstnerWaves waves, float2 rest, float lod, bool slopes){
    WaterSurface s;
    s.offset = 0;
    s.tangent = float3(1, 0, 0);
    s.binormal = float3(0, 0, 1);
    s.foam = 0;
    float shore = 0;
    WATER_PRO_SHORE(shore, rest)
    // Everything but the shore waves calms down toward the edge
    float calm = GetEdgeCalm(rest);
    shore = max(shore, calm);
    float mask = GetWaveMask(rest);
    [branch]
    if (mask > 0){
        [branch]
        if (_VertOffsetToggle == 1 && shore < 1)
            AddGerstnerWaves(s, waves, rest, slopes, shore);
        #if defined(_VERT_FLIPBOOK_ON)
            [branch]
            if (_VertOffsetToggle == 1)
                AddFlipbookWaves(s, rest, slopes ? flipbookWaveLod : 0, 1 - calm);
        #endif
        WATER_PRO_WAVES(s, rest, lod, slopes, 1 - calm)
        WATER_PRO_SHORE_WAVES(s, waves, rest, slopes)
        ScaleWaterSurface(s, mask);
    }
    return s;
}

// How high the waves can put the surface above or below its rest height
float GetWaveHeight(GerstnerWaves waves){
    float height = WATER_PRO_WAVE_HEIGHT;
    [unroll]
    for (int n = 0; n < 4; n++)
        height += abs(waves.wave[n].w);
    #if defined(_VERT_FLIPBOOK_ON)
        height += _VertOffsetToggle * 0.5 * abs(_VertOffsetFlipbookStrength);
    #endif
    return height;
}

// The same in world space, which the object's own scale changes in UV mode
float GetWorldWaveHeight(GerstnerWaves waves){
    return GetWaveHeight(waves) * (IsWorldSpace() ? 1 : abs(unity_ObjectToWorld._m11));
}

float3 GetWaterSurfaceNormal(WaterSurface s){
    return normalize(cross(s.binormal, s.tangent));
}

// How much the surface folds over itself, 1 when flat
float GetWaterSurfaceFolding(WaterSurface s){
    return s.tangent.x * s.binormal.z - s.tangent.z * s.binormal.x;
}

// The waves for the caustics, with the height's curvature (xx, zz, xz). Waves that focus well within reach are flattened like a
// blur past their focus
void AddGerstnerCurvature(inout WaterSurface s, inout float3 curvature, inout float variance, GerstnerWaves w, float2 rest, float reach, float shore){
    float2 pos = lerp(WarpWavePos(rest), rest, shore);
    [unroll]
    for (int n = 0; n < 4; n++){
        float4 wave = w.wave[n];
        wave.w *= 1 - shore;
        [branch]
        if (wave.w != 0){
            float k2 = dot(wave.xy, wave.xy);
            float height = wave.w * rsqrt(1 + reach * reach * k2 * k2 * wave.w * wave.w);
            float across = height * rsqrt(k2);
            float sinF, cosF;
            sincos(dot(wave.xy, pos) + wave.z, sinF, cosF);
            s.offset += float3(wave.x * across * cosF, height * sinF, wave.y * across * cosF);
            s.tangent += float3(-wave.x * wave.x * across * sinF, wave.x * height * cosF, -wave.x * wave.y * across * sinF);
            s.binormal += float3(-wave.x * wave.y * across * sinF, wave.y * height * cosF, -wave.y * wave.y * across * sinF);
            curvature += float3(wave.x * wave.x, wave.y * wave.y, wave.x * wave.y) * (-height * sinF);
            variance += 0.5 * height * height * k2 * k2;
        }
    }
}

WaterSurface GetCausticsWaterSurface(GerstnerWaves waves, float2 rest, float reach, float blur, out float3 curvature, out float variance){
    WaterSurface s;
    s.offset = 0;
    s.tangent = float3(1, 0, 0);
    s.binormal = float3(0, 0, 1);
    s.foam = 0;
    curvature = 0;
    variance = 0;
    float shore = 0;
    WATER_PRO_SHORE(shore, rest)
    float calm = GetEdgeCalm(rest);
    shore = max(shore, calm);
    float mask = GetWaveMask(rest);
    [branch]
    if (mask > 0){
        [branch]
        if (_VertOffsetToggle == 1 && shore < 1)
            AddGerstnerCurvature(s, curvature, variance, waves, rest, reach, shore);
        // The wave flipbook only moves the light's entry: the normal map flipbook made with it carries its focus
        #if defined(_VERT_FLIPBOOK_ON)
            [branch]
            if (_VertOffsetToggle == 1)
                AddFlipbookWaves(s, rest, 0, 1 - calm);
        #endif
        WATER_PRO_CAUSTICS_WAVES(s, curvature, variance, rest, reach, blur, 1 - calm)
        WATER_PRO_SHORE_CAUSTICS(s, curvature, variance, waves, rest, reach)
        ScaleWaterSurface(s, mask);
        curvature *= mask;
        variance *= mask * mask;
    }
    return s;
}

// The waves move the water sideways, so the surface over a point comes from the rest position that moved there
float GetWaterSurfaceHeight(GerstnerWaves waves, float2 xz, float lod){
    // A loop, so every height query holds one copy of the waves (compile time)
    float3 offset = 0;
    [loop]
    for (int k = 0; k < 3; k++)
        offset = GetWaterSurface(waves, xz - offset.xz, lod, false).offset;
    return offset.y;
}

#endif // WATER_SURFACE_INCLUDED
