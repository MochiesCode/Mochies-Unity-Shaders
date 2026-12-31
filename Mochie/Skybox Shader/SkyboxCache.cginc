#ifndef SKYBOX_CACHE_INCLUDED
#define SKYBOX_CACHE_INCLUDED

// Sky map: three pictures of the sky side by side. The oldest is redrawn a tile at a time while the other two fade into each other

#define SKY_MAP_STATE_WIDTH 32
#define SKY_MAP_DEPTH_SIZE 512

// The air's light now, and in the picture being drawn: 5 texels of sun, 5 of moon and 1 of glow
#define SKY_LIGHT_NOW 8
#define SKY_LIGHT_DRAWN 19
// The sun's direction, then the moon's
#define SKY_SUN_NOW 30

// The guide map has what neighboring pixels share. Corner and size of each area in texels
#define GUIDE_SIZE float2(1792, 512)
#define GUIDE_NEAR float3(0, 0, 512)
#define GUIDE_FAR float3(512, 0, 512)
#define GUIDE_COVER float3(1024, 0, 512)
#define GUIDE_GROUND float3(1536, 0, 128)
#define GUIDE_CIRRUS float3(1536, 256, 256)
#define GUIDE_PICTURES float3(1664, 0, 128)

// A disc around the zenith (even overhead, finer at the horizon), or the whole sky unfolded from the nadir when the camera's in or over the clouds
bool IsSkyMapWhole(){
    return _CloudsToggle == 1 && _Altitude >= (_Cloud2Coverage > 0 ? min(_CloudBottom, _Cloud2Bottom) : _CloudBottom) - max(_CloudBaseSpread, 0);
}

// The whole sky's map is mirrored past its edges
float2 FoldSkyMap(float2 p){
    if (abs(p.x) > 1)
        p = float2(sign(p.x) * 2 - p.x, -p.y);
    if (abs(p.y) > 1)
        p = float2(-p.x, sign(p.y) * 2 - p.y);
    return p;
}

float2 GetSkyMapUV(float3 dir){
    float2 p;
    if (IsSkyMapWhole()){
        dir /= abs(dir.x) + abs(dir.y) + abs(dir.z);
        p = dir.y > 0 ? (1 - abs(dir.zx)) * (dir.xz >= 0 ? 1 : -1) : dir.xz;
    }
    else {
        float down = max(1 - dir.y, 0);
        float radius = min(sqrt(down * (1 + down) / 2.246318), 1);
        p = dir.xz * (rsqrt(max(dot(dir.xz, dir.xz), 1e-12)) * radius);
    }
    return p * 0.496 + 0.5;
}

float3 GetSkyMapDirection(float2 uv){
    float2 p = (uv - 0.5) / 0.496;
    float3 dir;
    if (IsSkyMapWhole()){
        p = FoldSkyMap(p);
        dir = float3(p.x, abs(p.x) + abs(p.y) - 1, p.y);
        if (dir.y > 0)
            dir.xz = (1 - abs(p.yx)) * (p >= 0 ? 1 : -1);
        dir = normalize(dir);
    }
    else {
        float radius = length(p);
        float edge = min(radius, 1);
        float y = 1.5 - 0.5 * sqrt(1 + 8.985272 * edge * edge);
        float2 xz = p / max(radius, 1e-6) * sqrt(saturate(1 - y * y));
        dir = float3(xz.x, y, xz.y);
    }
    return dir;
}

// Mixed pictures are softer where something moved between them
float GetMixSoftness(float mix, float2 moved, float4 texelSize){
    moved *= texelSize.w;
    return mix * (1 - mix) * min(dot(moved, moved), 1);
}

// Sharp bicubic in five taps, sharper where mixed pictures are softer
float4 SampleBicubic(Texture2D tex, float4 texelSize, float2 uv, float soft){
    float sharpness = 0.5 + soft * (0.4 + 1638.4 * texelSize.y);
    float2 pos = uv * texelSize.zw;
    float2 center = floor(pos - 0.5) + 0.5;
    float2 f = pos - center;
    float2 w0 = f * sharpness * (f * (2 - f) - 1);
    float2 w1 = 1 + f * f * (sharpness - 3 + f * (2 - sharpness));
    float2 w2 = f * (sharpness + f * (3 - 2 * sharpness + f * (sharpness - 2)));
    float2 w3 = f * f * sharpness * (f - 1);
    float2 w12 = w1 + w2;
    float2 uv0 = (center - 1) * texelSize.xy;
    float2 uv3 = (center + 2) * texelSize.xy;
    float2 uv12 = (center + w2 / w12) * texelSize.xy;
    float4 a = tex.SampleLevel(sampler_linear_clamp, float2(uv12.x, uv0.y), 0);
    float4 b = tex.SampleLevel(sampler_linear_clamp, float2(uv0.x, uv12.y), 0);
    float4 c = tex.SampleLevel(sampler_linear_clamp, uv12, 0);
    float4 d = tex.SampleLevel(sampler_linear_clamp, float2(uv3.x, uv12.y), 0);
    float4 e = tex.SampleLevel(sampler_linear_clamp, float2(uv12.x, uv3.y), 0);
    float4 col = a * (w12.x * w0.y) + b * (w0.x * w12.y) + c * (w12.x * w12.y) + d * (w3.x * w12.y) + e * (w12.x * w3.y);
    col /= w12.x * (w0.y + w12.y + w3.y) + w12.y * (w0.x + w3.x);
    // Not far past the taps, or it draws dark lines next to bright clouds
    float4 low = min(min(min(a, b), min(c, d)), e);
    float4 high = max(max(max(a, b), max(c, d)), e);
    return clamp(col, low * 0.8, high * 1.25);
}

// Distance to the middle of the clouds
float GetCloudLayerDistance(float mu, float alt){
    float2 hit = IntersectHeight(lerp(_CloudBottom, _CloudTop, 0.35) * 0.001, mu, alt);
    float t = hit.x > 0 ? hit.x : hit.y;
    return t > 0 ? min(t, 100) : 100;
}

// Where a picture has something that the wind has moved since, by that much for every kilometer it's away
float2 GetMovedUV(float3 dir, float2 moved){
    return GetSkyMapUV(normalize(float3(dir.x - moved.x, dir.y, dir.z - moved.y)));
}

// Two triangles over a whole map
float2 GetMapCorner(uint id){
    static const float2 corners[6] = {float2(0,0), float2(0,1), float2(1,1), float2(0,0), float2(1,1), float2(1,0)};
    return id < 6 ? corners[id % 6] : 0;
}

float4 GetMapPosition(float2 uv){
    float4 pos = float4(uv * 2 - 1, 0, 1);
    #if UNITY_UV_STARTS_AT_TOP
        pos.y = -pos.y;
    #endif
    return pos;
}

#if !defined(_DRAW_STATE)
    // Tile being drawn, picture being drawn, newer picture, older picture
    float4 GetSkyMapPictures(){
        return _SkyMapState.Load(int3(0, 0, 0));
    }

    // Time, whether to redraw everything, whether there's anything in it yet
    float4 GetSkyMapInfo(){
        return _SkyMapState.Load(int3(1, 0, 0));
    }

    // Time it's drawn for, with the sun's direction then in xyz
    float4 GetSkyMapStart(uint picture){
        return _SkyMapState.Load(int3(2 + picture, 0, 0));
    }

    // Tiles across in the picture being drawn. The material can already have the next one's
    uint GetSkyMapTiles(){
        return max((uint)(_SkyMapState.Load(int3(5, 0, 0)).w + 0.5), 1u);
    }

    // Nothing to draw until it has started
    bool HasSkyMapStarted(){
        return GetSkyMapInfo().z > 0.5;
    }

    float3 LoadSkyLight(uint texel){
        #if defined(SKYBOX_CACHE)
            texel += SKY_LIGHT_DRAWN;
        #else
            texel += SKY_LIGHT_NOW;
        #endif
        return _SkyMapState.Load(int3(texel, 0, 0)).rgb;
    }
#endif

#if !defined(SKYBOX_CACHE)
    // Both clouds' distances (0 without a farther one, -1 without any), how much the nearer one hides, and their layers as near + 2 * far
    float4 SampleDepth(float2 uv, float picture){
        return _SkyMapDepth.SampleLevel(sampler_linear_clamp, float2((picture + uv.x) / 3, uv.y * 0.5), 0);
    }

    // The other half has where the sky's clear of clouds, and of the high clouds in y
    float2 SampleClear(float2 uv, float picture){
        return _SkyMapDepth.SampleLevel(sampler_linear_clamp, float2((picture + uv.x) / 3, uv.y * 0.5 + 0.5), 0).xy;
    }

    float4 SampleGuide(float3 area, float2 uv){
        return _SkyMapGuide.SampleLevel(sampler_linear_clamp, (area.xy + uv * area.z) / GUIDE_SIZE, 0);
    }
#endif

#if defined(SKYBOX_CACHE) && !defined(_DRAW_STATE)
    uint GetDrawnPicture(){
        return GetSkyMapInfo().y > 0.5 ? 0 : (uint)(GetSkyMapPictures().y + 0.5);
    }

    float3 GetDrawnSunDirection(){
        return GetSkyMapStart(GetDrawnPicture()).xyz;
    }

    // Side tiles across. A map with fewer tiles than the sky map draws them on evenly spaced frames
    // Single maps only have the picture being drawn
    float4 GetDrawnTile(uint id, out float2 uv, uint side, bool single = false){
        uv = GetMapCorner(id);
        uint tiles = GetSkyMapTiles();
        bool draws = true;
        if (GetSkyMapInfo().y < 0.5){
            uint frame = (uint)(GetSkyMapPictures().x + 0.5);
            uint spacing = (tiles * tiles) / (side * side);
            // Spreads the tiles drawn one after the other across the picture
            uint tile = spacing > 1 ? frame / spacing : (frame * 37u + 11u) % (side * side);
            draws = frame % spacing == 0 && tile < side * side;
            uv = (uv + float2(tile % side, tile / side)) / side;
        }
        // Nothing to draw while it waits for the next picture either
        bool waits = GetSkyMapInfo().y < 0.5 && GetSkyMapPictures().x > tiles * tiles - 0.5;
        return HasSkyMapStarted() && !waits && draws ? GetMapPosition(single ? uv : float2((uv.x + GetDrawnPicture()) / 3, uv.y)) : 0;
    }
#endif

#endif
