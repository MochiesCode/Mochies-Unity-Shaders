#ifndef WATER_CAUSTICS_INCLUDED
#define WATER_CAUSTICS_INCLUDED

#if defined(_CAUSTICS_ON) && !defined(WATER_DEPTH_PASS)

float _CausticsOpacity, _CausticsIndirect, _CausticsDisp, _CausticsSway;
float4 _CausticsColor;
MOCHIE_DECLARE_TEX2DARRAY_NOSAMPLER(_NormalMapCaustics0);
MOCHIE_DECLARE_TEX2DARRAY_NOSAMPLER(_NormalMapCaustics1);
float4 _NormalMapCausticsData0, _NormalMapCausticsData1;
SamplerState sampler_WaterCaustics_trilinear_repeat;

// Where texture coordinates are on the surface around a pixel, so the caustics read the normal maps where the light came in
struct SurfaceUVFrame {
    float2 uv;
    float2 xz;
    float2x2 uvPerMeter;
    float uvScale;
};

// How the bent sunlight's landing spot moves per unit of surface slope, per meter of depth: the derivative of the refracted
// ray at a flat surface
float2x2 GetFocusMatrix(float3 lightDir){
    const float eta = 1.0 / WATER_IOR;
    float cosIn = saturate(lightDir.y);
    float cosOut = sqrt(1 - eta * eta * (1 - cosIn * cosIn));
    float across = 1 - eta * cosIn / cosOut;
    float along = eta * eta * across / (cosOut * cosOut);
    float2 toSun = lightDir.xz;
    float skew = along * toSun.x * toSun.y;
    return float2x2(across + along * toSun.x * toSun.x, skew, skew, across + along * toSun.y * toSun.y);
}

float GetFocusStrength(float3 lightDir){
    float2x2 focus = GetFocusMatrix(lightDir);
    return (focus._m00 + focus._m11) * 0.5;
}

// A normal map's traced caustics: slice first + k holds the light after travel data.x * (k / last)^2, colors spread the travel per channel.
// Each channel blends its own two slices, so the spread channels change smoothly with depth
float3 SampleCausticsSlices(Texture2DArray tex, float4 data, float slices, float first, float2 uv, float travel, float3 colors, float lod){
    float3 light = 1;
    [branch]
    if (slices > 1){
        float last = slices - 1;
        float3 k = last * sqrt(saturate(travel * colors / max(data.x, 0.0001)));
        int lowest = (int)min(floor(min(k.x, k.z)), last - 1);
        int highest = (int)min(floor(max(k.x, k.z)) + 1, last);
        light = 0;
        [loop]
        for (int slice = lowest; slice <= highest; slice++){
            float3 weight = saturate(1 - abs(k - slice));
            [branch]
            if (any(weight > 0))
                light += weight * tex.SampleLevel(sampler_WaterCaustics_trilinear_repeat, float3(uv, first + slice), lod).r;
        }
        light *= data.y;
    }
    return light;
}

#if defined(_NORMALMAP_FLIPBOOK_ON)
    MOCHIE_DECLARE_TEX2DARRAY_NOSAMPLER(_NormalMapFlipbookCaustics);
    float4 _NormalMapFlipbookCausticsData;

    // The normal map flipbook's caustics, baked for every frame (data.z slices each, data.w frames) and read between the same two
    // frames as its normals
    float3 GetNormalMapCaustics(float2 uv, float uvPerMeter, float depthFocus, float blur, float3 colors){
        float width, height, layers, levels;
        _NormalMapFlipbookCaustics.GetDimensions(0, width, height, layers, levels);
        float slices = _NormalMapFlipbookCausticsData.z, frames = _NormalMapFlipbookCausticsData.w;
        float3 light = 1;
        [branch]
        if (slices > 1 && frames >= 1 && layers >= slices * frames){
            FlipbookFrames f = GetFlipbookFrames(frames, _NormalMapFlipbookSpeed);
            float mapUVPerMeter = uvPerMeter * sqrt(abs(_NormalMapFlipbookScale.x * _NormalMapFlipbookScale.y));
            float lod = log2(max(blur * mapUVPerMeter * width, 0.0001));
            float travel = depthFocus * abs(_NormalMapFlipbookStrength) * mapUVPerMeter;
            uv *= _NormalMapFlipbookScale;
            float3 a = SampleCausticsSlices(_NormalMapFlipbookCaustics, _NormalMapFlipbookCausticsData, slices, f.frame0 * slices, uv, travel, colors, lod);
            float3 b = SampleCausticsSlices(_NormalMapFlipbookCaustics, _NormalMapFlipbookCausticsData, slices, f.frame1 * slices, uv, travel, colors, lod);
            light = lerp(a, b, f.blend);
        }
        return light;
    }
#else
    // The two normal maps' caustics where the light came in. Each map's slope bends the light the other one focuses
    float3 GetNormalMapCaustics(float2 uv, float uvPerMeter, float depthFocus, float blur, float3 colors){
        float2 strength = float2(_NormalStr0, _NormalStr1);
        float width0, height0, slices0, levels0, width1, height1, slices1, levels1;
        _NormalMapCaustics0.GetDimensions(0, width0, height0, slices0, levels0);
        _NormalMapCaustics1.GetDimensions(0, width1, height1, slices1, levels1);
        float normalWidth0, normalHeight0, normalWidth1, normalHeight1;
        _NormalMap0.GetDimensions(normalWidth0, normalHeight0);
        _NormalMap1.GetDimensions(normalWidth1, normalHeight1);
        float2 mapUVPerMeter = uvPerMeter * float2(sqrt(abs(_NormalMapScale0.x * _NormalMapScale0.y)), sqrt(abs(_NormalMapScale1.x * _NormalMapScale1.y)));
        float2 lod = log2(max(blur * mapUVPerMeter * float2(width0, width1), 0.0001));
        float2 travel = depthFocus * abs(strength) * mapUVPerMeter;
        float2 uv0 = (uv + _NormalMapScroll0 * GetTime().y * 0.1) * _NormalMapScale0;
        float2 uv1 = (uv + _NormalMapScroll1 * GetTime().y * 0.1) * _NormalMapScale1;
        float2 pastFocus = max(16 * travel / max(float2(_NormalMapCausticsData0.x, _NormalMapCausticsData1.x), 0.0001), 1);
        float2 slopeLod = max(lod, log2(pastFocus)) + log2(float2(normalWidth0 / max(width0, 1), normalWidth1 / max(width1, 1)));
        float2 slope0 = -UnpackNormal(_NormalMap0.SampleLevel(sampler_WaterCaustics_trilinear_repeat, uv0, slopeLod.x)).xy;
        float2 slope1 = -UnpackNormal(_NormalMap1.SampleLevel(sampler_WaterCaustics_trilinear_repeat, uv1, slopeLod.y)).xy;
        float2 push = depthFocus * strength * uvPerMeter / pastFocus;
        uv0 -= slope1 * push.y * _NormalMapScale0;
        uv1 -= slope0 * push.x * _NormalMapScale1;
        return SampleCausticsSlices(_NormalMapCaustics0, _NormalMapCausticsData0, slices0, 0, uv0, travel.x, colors, lod.x)
             * SampleCausticsSlices(_NormalMapCaustics1, _NormalMapCausticsData1, slices1, 0, uv1, travel.y, colors, lod.y);
    }
#endif

// The waves where the light came in move its entry and focus it like a lens, from one evaluation with their curvature. entry
// is where the light came in on the rest surface: the waves carry the ripples and decals sideways, so the light reads the ones
// that moved there. flatEntry is where it came in through flat water
float3 GetWaveFocus(GerstnerWaves waves, float3 position, float restHeight, float3 lightDir, float dispersion, float blur, out float2 flatEntry, out float2 entry, out float depth){
    float2x2 focus = GetFocusMatrix(lightDir);
    float3 waterLightDir = GetWaterLightDir(lightDir);
    float2 toLight = waterLightDir.xz / max(waterLightDir.y, 0.01);
    float flatDepth = max(restHeight - position.y, 0);
    flatEntry = position.xz + toLight * flatDepth;
    float reach = flatDepth * (focus._m00 + focus._m11) * 0.5;
    float2 rest = IsWorldSpace() ? flatEntry : mul(unity_WorldToObject, float4(flatEntry.x, restHeight, flatEntry.y, 1)).xz;
    float3 curvature;
    float variance;
    WaterSurface s = GetCausticsWaterSurface(waves, rest, reach, blur, curvature, variance);
    float3 offset = WaveVectorToWorld(s.offset);
    float3 tangent = WaveVectorToWorld(s.tangent);
    float3 binormal = WaveVectorToWorld(s.binormal);
    float heightScale = IsWorldSpace() ? 1 : unity_ObjectToWorld._m11;
    float3 normal = cross(binormal, tangent);
    float2 slope = -normal.xz / max(normal.y, 0.1);
    depth = max(flatDepth + offset.y, 0);
    entry = flatEntry + toLight * offset.y - depth * mul(focus, slope) - offset.xz;
    float2x2 frame = float2x2(tangent.x, binormal.x, tangent.z, binormal.z);
    float2x2 toWave = float2x2(frame._m11, -frame._m01, -frame._m10, frame._m00) / max(determinant(frame), 0.1);
    float2x2 curvatures = float2x2(curvature.x, curvature.z, curvature.z, curvature.y) * heightScale;
    curvatures = mul(transpose(toWave), mul(curvatures, toWave));
    float2x2 spread = depth * mul(focus, curvatures);
    float3 colors = float3(1 - dispersion, 1, 1 + dispersion);
    float3 area = 1 + colors * (spread._m00 + spread._m11) + colors * colors * determinant(spread);
    // A gather from where the flat surface put the light comes out brighter by about this much, so it's divided back out
    return 1.0112 * rsqrt(area * area + 0.0225) / (1 + 0.3 * reach * reach * variance);
}

// How the caustics change the sunlit floor at position, which faces normal. 1 leaves it as it is
float3 GetFloorCaustics(float3 position, float3 normal, float restHeight, WaterLight light, GerstnerWaves waves, SurfaceUVFrame frame, float footprint, float3 tint){
    // Indirect caustics come from straight above when the sun is under the horizon
    float3 lightDir = light.dir.y > 0.01 ? light.dir : float3(0, 1, 0);
    float flatDepth = restHeight - position.y;
    float3 result = 1;
    [branch]
    if (flatDepth > 0 && _CausticsOpacity > 0){
        float3 waterLightDir = GetWaterLightDir(lightDir);
        float reached = saturate(dot(normal, waterLightDir) * 4) * GetSunlightVisibility(flatDepth / max(waterLightDir.y, 0.01));
        float lit = reached * saturate(light.dir.y * 50 - 0.5);
        [branch]
        if (lit > 0)
            lit *= GetSunVisibility(position, lightDir, normal);
        float amount = lerp(lit * light.sunShare, reached, _CausticsIndirect);
        [branch]
        if (amount > 0){
            float dispersion = _CausticsDisp * 0.2;
            float2 flatEntry, entry;
            float depth;
            float3 focus = GetWaveFocus(waves, position, restHeight, lightDir, dispersion, footprint, flatEntry, entry, depth);
            // Wave Sway sets how far the waves move the pattern. Decal shadows always follow their decals
            float2 uv = frame.uv + mul(frame.uvPerMeter, lerp(flatEntry, entry, _CausticsSway) - frame.xz);
            float3 colors = float3(1 - dispersion, 1, 1 + dispersion);
            float3 maps = GetNormalMapCaustics(uv, frame.uvScale, depth * GetFocusStrength(lightDir), footprint, colors);
            // Strength past 1 only brightens the caustics, so the floor between them never loses more than the sunlight
            float3 change = maps * focus - 1;
            result = 1 + (max(change, 0) * _CausticsOpacity + min(change, 0) * min(_CausticsOpacity, 1)) * amount * _CausticsColor.rgb * tint;
            WATER_PRO_DECAL_SHADOW(result, entry, restHeight, footprint, lit, light.sunShare)
        }
    }
    return max(result, 0);
}

#endif

#endif // WATER_CAUSTICS_INCLUDED
