#ifndef WATER_AREA_FIELD_INCLUDED
#define WATER_AREA_FIELD_INCLUDED

// The area field: textures over the water's area, worked out every frame from the surface function. The wetness history has the
// wetness map's layout, which Standard and Splat read with GetWetness. Per texel: the water's height now, and for each of the
// last few time steps how high it got, when, and how high it was when the step ended

#include "UnityCustomRenderTexture.cginc"
#include "Packages/com.mochie.shaders/Common/Sampling.cginc"
#include "Packages/com.mochie.shaders/Common/Utilities.cginc"
#include "Packages/com.mochie.shaders/Common/Noise.cginc"
#include "WaterHooks.cginc"
#include "WaterSurface.cginc"

#define WETNESS_STEPS 4
#define WETNESS_MAP_PARTS 4
#define WETNESS_NO_HEIGHT -1000

float4 _WetnessMapArea;
float _WetnessMapOrigin;
float _WetnessDryingTime;
float _WaterHeightScale, _WaterHeightOffset;

// The water's height over a world point, from its rest height in the editor. In UV mode the waves run in the object's space
float GetAreaWaterHeight(float2 xz){
    float2 rest = xz;
    float scale = 1;
    if (_TexCoordSpace != 1){
        float4 p = float4(xz.x, _WetnessMapOrigin, xz.y, 1);
        rest = float2(dot(_WaterWorldToObject0, p), dot(_WaterWorldToObject2, p));
        scale = _WaterHeightScale;
    }
    return GetWaterSurfaceHeight(GetGerstnerWaves(), rest, 0) * scale + _WaterHeightOffset;
}

// The editor updates these maps on two clocks: the Scene view's, and Time.time for cameras that scripts render, like the VRChat
// SDK's thumbnail camera. A map that took both would flip between two moments, so an update on another clock than the map's
// leaves it as it is, until 20 in a row show that the map's clock has stopped
bool SkipOtherClock(bool other, inout float skipped){
    skipped = other ? skipped + 1 : 0;
    return other && skipped < 20.5;
}

// Each time step is a quarter of Drying Time. The last column is the clock: the step this update is in, how far into it, and how
// many updates in a row were skipped
float4 fragWetness(v2f_customrendertexture i) : SV_Target {
    float width = _CustomRenderTextureWidth;
    float columns = (width - 1) / WETNESS_MAP_PARTS;
    float x = floor(i.localTexcoord.x * width);
    float stepTime = max(_WetnessDryingTime, 0.01) / WETNESS_STEPS;
    float steps = _Time.y / stepTime;
    float step = fmod(floor(steps), 1024);
    float into = frac(steps);
    float3 clock = tex2Dlod(_SelfTexture2D, float4(1 - 0.5 / width, 0.5, 0, 0)).rgb;
    bool fresh = clock.r < 1023.5 || clock.g < 0;
    // Steps since the last update, up to 512 either way. Another clock is behind it or over 10 s ahead
    float since = fmod(step - clock.r + 2560, 1024) - 512 + into - clock.g;
    float skipped = clock.b;
    [branch]
    if (SkipOtherClock(!fresh && (since < -0.002 || since > min(10 / stepTime, 256)), skipped))
        return x >= width - 1 ? float4(clock.rg, skipped, 0) : tex2Dlod(_SelfTexture2D, float4(i.localTexcoord.xy, 0, 0));
    if (x >= width - 1)
        return float4(step + 1024, into, 0, 0);
    int passed = fresh ? 0 : (int)min(fmod(step - clock.r + 2048, 1024), WETNESS_STEPS + 1);

    float part = floor(x / columns);
    float column = x - part * columns;
    // Within a step only the water's height and this step's high change, so each texel needs only its own last value
    [branch]
    if (!fresh && passed == 0){
        float4 own = tex2Dlod(_SelfTexture2D, float4(i.localTexcoord.xy, 0, 0));
        [branch]
        if (part == 0){
            float2 uv = float2((column + 0.5) / columns, i.localTexcoord.y);
            float height = GetAreaWaterHeight(_WetnessMapArea.xy + uv * _WetnessMapArea.zw);
            bool higher = height >= own.y;
            return float4(height, higher ? height : own.y, higher ? into : own.z, own.w);
        }
        return own;
    }
    float last[WETNESS_MAP_PARTS * 4];
    [unroll]
    for (int p = 0; p < WETNESS_MAP_PARTS; p++){
        float4 read = tex2Dlod(_SelfTexture2D, float4((column + p * columns + 0.5) / width, i.localTexcoord.y, 0, 0));
        last[p * 4] = read.x;
        last[p * 4 + 1] = read.y;
        last[p * 4 + 2] = read.z;
        last[p * 4 + 3] = read.w;
    }

    // Only the first part works the height out, the others take it from the last update
    float height = last[0];
    [branch]
    if (part == 0){
        float2 uv = float2((column + 0.5) / columns, i.localTexcoord.y);
        height = GetAreaWaterHeight(_WetnessMapArea.xy + uv * _WetnessMapArea.zw);
    }

    float next[WETNESS_MAP_PARTS * 4];
    next[0] = height;
    bool higher = fresh || passed > 0 || height >= last[1];
    next[1] = higher ? height : last[1];
    next[2] = higher ? into : last[2];
    [unroll]
    for (int k = 1; k <= WETNESS_STEPS; k++){
        float high = fresh ? WETNESS_NO_HEIGHT : last[0];
        float time = 1;
        float end = high;
        if (!fresh && k >= passed){
            int from = k - passed;
            if (from == 0){
                high = last[1];
                time = last[2];
                end = passed == 1 ? height : last[0];
            }
            else {
                high = last[3 * from];
                time = last[3 * from + 1];
                end = last[3 * from + 2];
            }
        }
        next[3 * k] = high;
        next[3 * k + 1] = time;
        next[3 * k + 2] = end;
    }
    next[WETNESS_MAP_PARTS * 4 - 1] = 0;
    return float4(next[part * 4], next[part * 4 + 1], next[part * 4 + 2], next[part * 4 + 3]);
}

#endif // WATER_AREA_FIELD_INCLUDED
