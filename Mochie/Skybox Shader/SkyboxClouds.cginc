#ifndef SKYBOX_CLOUDS_INCLUDED
#define SKYBOX_CLOUDS_INCLUDED

// Noise and lighting based on "The Real-Time Volumetric Cloudscapes of Horizon Zero Dawn" by Andrew Schneider

#if defined(SKYBOX_CACHE)
    #define CLOUD_LIGHT_STEPS 12
    #define CLOUD_LIGHT_GROWTH 1.45
    #define CLOUD_SKY_STEPS 6
    #define CLOUD_SKY_GROWTH 2
#else
    #define CLOUD_LIGHT_STEPS 8
    #define CLOUD_LIGHT_GROWTH 1.9
    #define CLOUD_SKY_STEPS 4
    #define CLOUD_SKY_GROWTH 3
#endif

struct CloudLight {
    float3 dir;
    float3 marchDir;
    float3 color;
    float3 glow;
    float3 skyUp;
    float3 skySide;
    float3 groundLight;
};

struct Clouds {
    float3 color;
    float transmittance;
    float dist;
};

static const float3x3 cloudNoiseRotation = float3x3(
    0.8191520, 0.0000000, 0.5735764,
    0.1984102, 0.9382757, -0.2833596,
    -0.5381706, 0.3458886, 0.7685902
);

float2 GetWind(){
    float s, c;
    sincos(_CloudWindDirection * UNITY_PI / 180, s, c);
    return float2(s, c) * _CloudWindSpeed * 0.001;
}

// The wind higher up, in kilometers. It turns with height, clockwise where warm air moves in, so layers cross each other. Speed is a multiple of the low clouds' wind
float2 GetWind(float height, float speed){
    float s, c;
    sincos((_CloudWindDirection + _WindTurn * (height - _CloudBottom * 0.001)) * UNITY_PI / 180, s, c);
    return float2(s, c) * _CloudWindSpeed * 0.001 * speed;
}

static float2 cloudMapWind, cloudMap2Wind;
static float3 cloudShapeWind, cloudDetailWind, cloudFractusWind, cloud2ShapeWind, cloud2DetailWind;
static float cloudTime;
static float3 cloudTexels = log2(float3(1024, 128, 64) / float3(_CloudMapScale, _CloudShapeScale, _CloudDetailScale));
static float cloudBottom = _CloudBottom * 0.001;
static float cloudInvThickness = 1 / max((_CloudTop - _CloudBottom) * 0.001, 0.01);
// How much the bottoms go up and down, from one cloud to the next and with their lumps
static float2 cloudBottomMoves = float2(0.5, 0.4) * _CloudBottomRoughness * min(cloudInvThickness, 0.4);
static float cloudBottomRound = saturate(_CloudBottomRoughness * 1.2) * 4;

struct CloudLayer {
    float bottom, top, invThickness, coverage, type, bottomRound, mapScale, slope;
    float2 bottomMoves;
};

CloudLayer MakeCloudLayer(float bottom, float top, float coverage, float type, float mapScale){
    CloudLayer o;
    o.bottom = bottom * 0.001;
    o.top = top * 0.001;
    o.invThickness = 1 / max((top - bottom) * 0.001, 0.01);
    o.coverage = coverage;
    o.type = type;
    o.bottomMoves = float2(0.5, 0.4) * _CloudBottomRoughness * min(o.invThickness, 0.4);
    o.bottomRound = saturate(_CloudBottomRoughness * 1.2) * 4;
    o.mapScale = mapScale;
    // The most the field changes over a kilometer, from the textures' steepest slopes per tile (99.9th percentile: shape 18 at half the height, billows 29, map 37)
    o.slope = (18 * _CloudShapeStrength + 29 * _CloudBillow) / _CloudShapeScale + 37 * _CloudEdge / mapScale;
    return o;
}

static CloudLayer cloudLayer1 = MakeCloudLayer(_CloudBottom, _CloudTop, _CloudCoverage, _CloudType, _CloudMapScale);
static CloudLayer cloudLayer2 = MakeCloudLayer(_Cloud2Bottom, _Cloud2Top, _Cloud2Coverage, _Cloud2Type, _CloudMapScale * 0.7);
static uint cloudLayers = _Cloud2Coverage > 0 && _Cloud2Top > _Cloud2Bottom ? 2 : 1;
// A thin second layer holds less water, so its density builds up over hundreds of meters like a towering cloud's, not in a thin hard skin
static float cloudLayer2Softness = saturate(0.5 * lerp(0.2, 1, _Cloud2Type) / cloudLayer2.invThickness);
// The most the base moves up or down across the sky
static float cloudSpread = max(_CloudBaseSpread, 0) * 0.001;
// How far under the base the ragged pieces hang
static float cloudFractusDepth = _CloudFractus > 0 ? min(0.15 + cloudBottom * 0.25, 0.6) : 0;
// The highest any cloud gets
static float cloudCeiling = max(cloudLayer1.top, cloudLayers > 1 ? cloudLayer2.top : 0) + cloudSpread;
// Whether the camera is in or above the layers
static bool aboveCloudBase = GetCameraAltitude() >= min(cloudLayer1.bottom, cloudLayers > 1 ? cloudLayer2.bottom : cloudLayer1.bottom) - cloudSpread;
// Each layer's field where it was last looked up, so the march skips by each layer's own shape
static float2 cloudLayerD = -1e4;
// The layer the last field came from
static uint cloudLayerHit = 0;
// How much sunlight reaches the clouds the view sees
static float cloudSunSeen = 1;
// The nearer layer's distance, the farther layer's (0 with one), how much the nearer one hides and which layer it is, from the last march
static float4 cloudLayerDepths = 0;
// How much light scatters many times inside a cloud. That light fades slowly with depth, so thick clouds stay white all the way round. Storm clouds have little multiple scattering, so their dark sides stay dark
static float cloudDiffuse = smoothstep(0.35, 0.6, _CloudMultiScatter);
// The most the field changes over a kilometer
static float cloudSlope = (12 * _CloudShapeStrength + 19 * _CloudBillow) / _CloudShapeScale + 23 * _CloudEdge / _CloudMapScale;

// Lumps smaller than this are blurred away, which grows with the distance when there is little detail, or far clouds would still look detailed
static float cloudSoftness = 0;

// The second layer's wind, at its middle
float2 GetLayer2Wind(){
    return GetWind((_Cloud2Bottom + _Cloud2Top) * 0.0005, _Cloud2Speed);
}

void SetCloudTime(float time){
    cloudTime = time;
    float2 wind = GetWind();
    cloudMapWind = GetTurns(wind.xyy / _CloudMapScale, time).xy;
    float2 wind2 = GetLayer2Wind();
    cloudMap2Wind = GetTurns(wind2.xyy / (_CloudMapScale * 0.7), time).xy;
    cloud2ShapeWind = GetTurns(mul(cloudNoiseRotation, float3(wind2.x, 0, wind2.y)) / _CloudShapeScale, time);
    cloud2DetailWind = GetTurns(float3(wind2.x, 0, wind2.y) * 0.011 / _CloudDetailScale, time) * 100;
    cloudShapeWind = GetTurns(mul(cloudNoiseRotation, float3(wind.x, 0, wind.y)) / _CloudShapeScale, time);
    // Wrapped where every scaled lookup moves by whole tiles (detail x4.17 and x10.3, fractus x0.45, x1.6 and x4.3), or the finer ones would jump
    cloudDetailWind = GetTurns(float3(wind.x, 0, wind.y) * 0.011 / _CloudDetailScale, time) * 100;
    cloudFractusWind = GetTurns(float3(wind.x, 0, wind.y) * 0.055 / (_CloudDetailScale * 1.6), time) * 20;
    SKYBOX_PRO_WIND
}

float GetCloudAltitude(float t, float mu, float alt){
    return alt + t * mu + t * t * (1 - mu * mu) / (2 * (PLANET_RADIUS + alt));
}

// Distance along the view ray to a height above the ground, near and far hits
float2 IntersectHeight(float height, float mu, float alt){
    float a = (1 - mu * mu) / (2 * (PLANET_RADIUS + alt));
    float c = alt - height;
    float disc = mu * mu - 4 * a * c;
    float2 hit = -1;
    if (disc >= 0){
        float q = sqrt(disc);
        if (c <= 0)
            hit = float2(-1, -2 * c / (mu + q));
        else if (mu < 0)
            hit = float2(2 * c / (q - mu), (q - mu) / max(2 * a, 1e-9));
    }
    return hit;
}

// 1 from 5 kilometers away, more when it's nearer. The size it blurs over says how far it is
float GetCloudNearness(float size){
    return clamp(0.015 / max(size - 0.012, 0.0015), 0.15, 3);
}

float GetCloudSharpness(float variation, float size){
    return _CloudSharpness * lerp(0.55, 0.85, variation) * max(sqrt(GetCloudNearness(size)), 1) * (cloudLayerHit == 1 ? cloudLayer2Softness : 1);
}

// The base is higher in some places than others over tens of kilometers, as the ground and the moisture in the air change
float GetCloudBaseShift(float2 xz){
    return (_CloudMap.SampleLevel(sampler_linear_repeat, xz / (_CloudMapScale * 1.8) + 0.41, 4).g - 0.5) * 2 * cloudSpread;
}

// A layer's field before the noise: where the map puts clouds and how high they reach
struct CloudBase {
    float d, h, coverage, bottom, bottomSlope, ramp, variation, movesY;
};

CloudBase GetLayerBase(float3 p, float a, float mip, uint index, CloudLayer L, float shift){
    // The second layer uses another part of the map, with smaller patches
    float2 uv = index == 0 ? p.xz / _CloudMapScale - cloudMapWind : p.xz / (_CloudMapScale * 0.7) - cloudMap2Wind + float2(0.37, 0.71);
    float4 map = _CloudMap.SampleLevel(sampler_linear_repeat, uv, index == 0 ? mip : mip + 0.515);
    CloudBase o;
    o.variation = map.g;
    o.h = (a - L.bottom - shift) * L.invThickness - (map.a - 0.5) * _CloudBottomVariation;
    o.coverage = min((map.r - (1 - L.coverage)) * _CloudEdge, 1.15);
    float top = lerp(0.2, 1, L.type) * lerp(1, 0.35 + 0.65 * map.b, _CloudHeightVariation);
    float rise = saturate(o.h / top);
    // The bottoms round off where there's little cloud
    o.bottom = o.h - (map.b - 0.5) * L.bottomMoves.x;
    o.bottomSlope = 8 - L.bottomRound * saturate(1 - o.coverage * 1.5);
    o.ramp = max(1 - o.bottom * o.bottomSlope, 0);
    o.d = o.coverage - rise * rise * 1.1 - o.ramp;
    // With two layers the march goes past each one's top
    if (cloudLayers > 1)
        o.d -= max((a - L.top - shift) * L.invThickness, 0) * 8;
    o.movesY = L.bottomMoves.y;
    return o;
}

// The most the noise can add to a layer's field
float GetCloudNoiseRoom(CloudLayer L){
    return 0.5 * _CloudBillow + 4 * L.bottomMoves.y + 1.5 * _CloudDetailStrength;
}

// Signed cloud field, over 0 inside. Size is how big an area to blur over, level is how many of the noises to add, 3 adds the ragged pieces under the base. Without both, only the first layer
float GetCloudField(float3 p, float a, float size, uint level, out float variation, bool both = true){
    float3 mips = max(0, log2(float3(max(size, cloudSoftness).xx, size)) + cloudTexels);
    float shift = cloudSpread > 0 ? GetCloudBaseShift(p.xz) : 0;
    CloudBase first = GetLayerBase(p, a, mips.x, 0, cloudLayer1, shift);
    CloudBase b = first;
    // The noise goes on the layer that's nearest to being cloud. For the march's skip, the other one gets the most the noise could add
    float other = -1e4;
    bool second = false;
    [branch]
    if (both && cloudLayers > 1 && a > cloudLayer2.bottom - cloudSpread - 0.3 && a < cloudLayer2.top + cloudSpread + 0.05){
        CloudBase c = GetLayerBase(p, a, mips.x, 1, cloudLayer2, shift);
        second = c.d > first.d;
        other = second ? first.d + GetCloudNoiseRoom(cloudLayer1) : c.d + GetCloudNoiseRoom(cloudLayer2);
        if (second)
            b = c;
    }
    variation = b.variation;
    float d = b.d;
    float bottom = b.bottom;
    float3 shapeWind = second ? cloud2ShapeWind : cloudShapeWind;
    float3 detailWind = second ? cloud2DetailWind : cloudDetailWind;
    [branch]
    if (d > -0.5){
        d = min(d, 1);
        float3 shapePos = mul(cloudNoiseRotation, p * float3(1, 0.5, 1)) / _CloudShapeScale - shapeWind;
        d += (_CloudShapeTex.SampleLevel(sampler_linear_repeat, shapePos, mips.y).r - 1) * _CloudShapeStrength;
        [branch]
        if (level > 0 && d > -_CloudBillow){
            float3 billowPos = mul(cloudNoiseRotation, p) / _CloudShapeScale - shapeWind;
            float billow = _CloudShapeTex.SampleLevel(sampler_linear_repeat, billowPos, mips.y).g;
            d += (billow - 0.5) * _CloudBillow;
            bottom += (billow - 0.5) * b.movesY * lerp(1, 0.35, saturate(b.coverage * 1.5));
            d += b.ramp - max(1 - bottom * b.bottomSlope, 0);
        }
        // Sticks out less from far away and has finer puffs up close, or the same detail would make far clouds rough and near ones blobs
        float nearness = GetCloudNearness(size);
        float strength = _CloudDetailStrength * lerp(0.8, 1, variation) * pow(nearness, nearness > 1 ? 0.4 : 0.6);
        [branch]
        if (level > 1 && d > -strength * 0.925){
            float3 detailPos = p / _CloudDetailScale - detailWind;
            float fine = _CloudDetailTex.SampleLevel(sampler_linear_repeat, detailPos, max(0, mips.z - 1.5)).r;
            d += (lerp(1 - fine, fine, saturate(b.h * 10)) - 0.5) * strength;
            fine = _CloudDetailTex.SampleLevel(sampler_linear_repeat, detailPos * 4.17 + 0.37, max(0, mips.z + 0.25)).r;
            d += (fine - 0.5) * strength * 0.5;
            [branch]
            if (mips.z < 2.4){
                fine = _CloudDetailTex.SampleLevel(sampler_linear_repeat, detailPos.zxy * 10.3 + 0.71, max(0, mips.z + 1.6)).r;
                d += (fine - 0.5) * strength * 0.35;
            }
        }
    }
    // Ragged pieces under the base in damp air, thin enough to see through. Only the view sees them, they're too thin to shade anything
    [branch]
    if (level > 2 && cloudFractusDepth > 0 && a < cloudLayer1.bottom + shift){
        float below = (cloudLayer1.bottom + shift - a) / cloudFractusDepth;
        // They're small, so far away the haze hides them
        float room = saturate(below * 6) * saturate((1 - below) * 3) * saturate(first.coverage * 2 + 0.6) * _CloudFractus * saturate(GetCloudNearness(size) * 2 - 0.3);
        // They gather in patches a few kilometers across
        [branch]
        if (room > 0.05)
            room *= saturate((_CloudMap.SampleLevel(sampler_linear_repeat, (p.xz / _CloudMapScale - cloudMapWind) * 2 + 0.61, mips.x + 1).g - 0.45) * 4);
        [branch]
        if (room > 0.05){
            float3 q = p / (_CloudDetailScale * 1.6) * float3(1, 1.7, 1) - cloudFractusWind;
            float lumps = _CloudShapeTex.SampleLevel(sampler_linear_repeat, q * 0.45 + 0.53, mips.y + 0.5).g;
            float wisps = 1 - _CloudDetailTex.SampleLevel(sampler_linear_repeat, q * 1.6, max(0, mips.z - 0.5)).r;
            float shreds = _CloudDetailTex.SampleLevel(sampler_linear_repeat, q.zxy * 4.3 + 0.29, max(0, mips.z + 0.9)).r;
            d = max(d, (lumps * 0.3 + wisps * 0.45 + shreds * 0.25 - (1 - room * 0.42)) * 0.12);
        }
    }
    cloudLayerD = second ? float2(other, d) : float2(d, other);
    cloudLayerHit = second ? 1 : 0;
    return d;
}

// How much of the sunlight the clouds stop on average, fitted to the field over the whole map
float GetCloudShade(float sunHeight){
    float h = 0.3 * lerp(0.35, 1, _CloudType) / lerp(0.2, 1, _CloudType);
    float d = (_CloudCoverage - 0.5) * _CloudEdge - 0.52 * _CloudShapeStrength - 2 * h * h;
    float covered = smoothstep(-1, 1, d / length(float2(0.67 * _CloudEdge, 0.35)));
    return covered * lerp(0.7, 1, covered) * saturate(sunHeight * 12);
}

// Integral of the density over the field
float GetDensitySum(float d, float sharpness){
    return d * sharpness < 1 ? 0.5 * sharpness * max(d, 0) * max(d, 0) : d - 0.5 / sharpness;
}

// Average density where the field goes straight from one value to another, so long steps don't show up as bands
float GetAverageDensity(float from, float to, float sharpness){
    float change = to - from;
    change = abs(change) < 0.001 ? 0.001 : change;
    return (GetDensitySum(from + change, sharpness) - GetDensitySum(from, sharpness)) / change;
}

float HenyeyGreenstein(float c, float g){
    float g2 = g * g;
    return 0.0795775 * (1 - g2) / pow(abs(1 + g2 - 2 * g * c), 1.5);
}

float CloudPhase(float c, float scale){
    return lerp(HenyeyGreenstein(c, _CloudPhaseForward * scale), HenyeyGreenstein(c, -_CloudPhaseBack * scale), _CloudPhaseBlend);
}

// How much cloud there is between a point and the light
float GetLightDepth(float3 p, float a, float3 lightDir, float size, float d){
    float depth = 0;
    float t = 0;
    float s = 0.025;
    float end = (cloudCeiling - a) / lightDir.y;
    [loop]
    for (uint j = 0; j < CLOUD_LIGHT_STEPS; j++){
        float span = min(s, end - t);
        if (span <= 0)
            break;
        t += span;
        float variation;
        float next = GetCloudField(p + lightDir * t, a + lightDir.y * t, max(size, span * 0.7), j < 4 ? 2 : 1, variation);
        depth += GetAverageDensity(d, next, GetCloudSharpness(variation, size)) * span;
        d = next;
        s *= CLOUD_LIGHT_GROWTH;
    }
    return depth;
}

float GetSkyDepth(float3 p, float a, float size, float d){
    float depth = 0;
    float t = 0;
    float s = 0.05;
    float end = cloudCeiling - a;
    [loop]
    for (uint j = 0; j < CLOUD_SKY_STEPS; j++){
        float span = min(s, end - t);
        if (span <= 0)
            break;
        t += span;
        float variation;
        float next = GetCloudField(p + float3(0, t, 0), a + t, max(size, span * 0.7), j < 2 ? 2 : 1, variation);
        depth += GetAverageDensity(d, next, GetCloudSharpness(variation, size)) * span;
        d = next;
        s *= CLOUD_SKY_GROWTH;
    }
    return depth;
}

bool GetCloudRange(float mu, float alt, float bottom, float top, out float start, out float end){
    float2 lower = IntersectHeight(bottom, mu, alt);
    float2 upper = IntersectHeight(top, mu, alt);
    float2 ground = IntersectHeight(0, mu, alt);
    bool hit = true;
    if (alt < bottom){
        start = lower.y;
        end = upper.y;
        hit = !(mu < 0 && ground.x > 0);
    }
    else if (alt < top){
        start = 0;
        end = lower.x > 0 ? lower.x : upper.y;
    }
    else {
        start = upper.x;
        end = lower.x > 0 ? lower.x : upper.y;
        hit = upper.x > 0;
    }
    return hit && start < end;
}

// Where the ray is in each layer's heights: the first one's start and end, then the second one's
float4 GetCloudRanges(float mu, float alt){
    float4 ranges = float4(1e9, -1, 1e9, -1);
    float start, end;
    if (GetCloudRange(mu, alt, cloudBottom - cloudSpread - max((dot(cloudBottomMoves, 0.5) + 0.03) / cloudInvThickness, cloudFractusDepth), cloudLayer1.top + cloudSpread, start, end))
        ranges.xy = float2(start, end);
    if (cloudLayers > 1 && GetCloudRange(mu, alt, cloudLayer2.bottom - cloudSpread - (dot(cloudLayer2.bottomMoves, 0.5) + 0.03) / cloudLayer2.invThickness, cloudLayer2.top + cloudSpread, start, end))
        ranges.zw = float2(start, end);
    return ranges;
}

float3 GetCloudPos(float3 dir, float t, float a){
    return float3(dir.x * t + _CloudOffset.x, a, dir.z * t + _CloudOffset.y);
}

float GetCloudFieldAt(float3 dir, float t, float alt, float size, out float variation){
    float a = GetCloudAltitude(t, dir.y, alt);
    cloudSoftness = t * 0.03 * saturate(1 - _CloudDetailStrength / 0.15);
    return GetCloudField(GetCloudPos(dir, t, a), a, size, 3, variation);
}

// How far along the ray a layer's surface can't be. The tops and the bottoms of the clouds are steeper than their sides
float GetLayerSkip(float d, float t, float mu, float alt, CloudLayer L){
    float h = (GetCloudAltitude(t, mu, alt) - L.bottom) * L.invThickness;
    float climb = mu + t * (1 - mu * mu) / PLANET_RADIUS;
    float spread = cloudSpread * L.invThickness;
    float left, slope, rough = 0;
    if (climb > 0){
        left = max(1 - (h - 0.5 * (_CloudBottomVariation + L.bottomMoves.x + L.bottomMoves.y) - spread) * (8 - L.bottomRound), 0);
        slope = left > 0 ? 8 : 0;
        rough = slope * (0.4 * (29 * L.bottomMoves.y / _CloudShapeScale + 33 * L.bottomMoves.x / L.mapScale) + spread * 12 / (_CloudMapScale * 1.8));
    }
    else {
        float top = lerp(0.2, 1, L.type) * lerp(1, 0.35, _CloudHeightVariation);
        float rise = saturate((h + spread) / top);
        left = rise * rise * 1.1;
        slope = rise * 2.2 / top;
        if (cloudLayers > 1){
            float above = max((h - 1 + spread) * 8, 0);
            left += above;
            slope += above > 0 ? 8 : 0;
        }
    }
    slope = slope * abs(climb) * L.invThickness + rough;
    return max(-d / (L.slope + slope), (-d - left) / L.slope) * (aboveCloudBase ? 1.6 : 0.8);
}

float GetCloudSkip(float t, float mu, float alt, float4 ranges){
    float skip = 1e9;
    if (t < ranges.y)
        skip = t >= ranges.x ? GetLayerSkip(cloudLayerD.x, t, mu, alt, cloudLayer1) : ranges.x - t;
    [branch]
    if (t < ranges.w)
        skip = min(skip, t >= ranges.z ? GetLayerSkip(cloudLayerD.y, t, mu, alt, cloudLayer2) : ranges.z - t);
    return skip;
}

Clouds GetClouds(float3 dir, CloudLight light, float alt, float jitter){
    Clouds o;
    o.color = 0;
    o.transmittance = 1;
    o.dist = 0;
    float4 ranges = GetCloudRanges(dir.y, alt);
    float start = min(ranges.x, ranges.z);
    float end = max(ranges.y, ranges.w);
    float2 layerDist = 0, layerWeight = 0, layerTrans = 1;
    [branch]
    if (end > start && start < _CloudMaxDistance){
        end = min(end, _CloudMaxDistance);
        float cosSun = dot(dir, light.marchDir);
        float4 phases = float4(CloudPhase(cosSun, 1), CloudPhase(cosSun, 0.6), CloudPhase(cosSun, 0.36), CloudPhase(cosSun, 0.216));
        float4 amps = float4(1, _CloudMultiScatter, _CloudMultiScatter * _CloudMultiScatter, _CloudMultiScatter * _CloudMultiScatter * _CloudMultiScatter);

        float distSum = 0, weightSum = 0, sunSum = 0;
        float trans = 1;
        float3 color = 0;
        float t = start + jitter * (0.015 + 0.0035 * start);
        float prevT = t, prevD = -1;
        int fine = 0;
        float fineScale = 1;
        float2 lastDepths = -1;
        // The depth map only moves the clouds with the wind, which doesn't need the sky's precision
        #if defined(_DRAW_RAW_DEPTH)
            uint steps = min(_CloudSteps, 64u);
            float2 firstCloud = 0;
            float firstEnd = 0;
        #else
            uint steps = _CloudSteps;
        #endif
        uint j = 0;
        [loop]
        while (j < steps && t < end && trans >= 0.01){
            float variation;
            float2 inside = 0;
            // Empty air first, so the rays around one in a cloud don't pay for its lighting
            [loop]
            while (fine == 0 && j < steps && t < end){
                float minStep = 0.012 + 0.003 * t;
                float d = GetCloudFieldAt(dir, t, alt, minStep, variation);
                if (d > 0 && j > 0){
                    inside = float2(t, d);
                    j++;
                    break;
                }
                prevT = t;
                prevD = d;
                float minSkip = t >= ranges.z && t < ranges.w ? minStep * 0.5 : minStep;
                t += max(max(minSkip, GetCloudSkip(t, dir.y, alt, ranges)), (end - t) / (steps - j) * smoothstep(0, 0.7, j / (float)steps) * 0.5);
                j++;
            }
            [branch]
            if (inside.y > 0){
                // Find where the surface starts
                float minStep = 0.012 + 0.003 * t;
                float2 outside = float2(prevT, prevD);
                [loop]
                for (uint k = 0; k < 3; k++){
                    float mid = lerp(outside.x, inside.x, clamp(outside.y / (outside.y - inside.y), 0.1, 0.9));
                    float midD = GetCloudFieldAt(dir, mid, alt, minStep, variation);
                    if (midD > 0)
                        inside = float2(mid, midD);
                    else
                        outside = float2(mid, midD);
                }
                fine = 3;
                lastDepths = -1;
                // The second layer is thin enough that whole steps would cut its edges off
                fineScale = cloudLayerHit == 1 ? 0.25 : 1;
                t = (aboveCloudBase && outside.y < 0 ? lerp(outside.x, inside.x, saturate(outside.y / (outside.y - inside.y))) : inside.x) + minStep * 0.5 * fineScale;
            }
            [loop]
            while (fine > 0 && j < steps && t < end && trans >= 0.01){
                float minStep = 0.012 + 0.003 * t;
                float d = GetCloudFieldAt(dir, t, alt, minStep, variation);
                uint hit = cloudLayerHit;
                fine--;
                [branch]
                if (d > 0){
                    fine = 3;
                    float sharpness = min(GetCloudSharpness(variation, minStep), 1 / (minStep * 0.6 * cloudSlope));
                    float sigma = saturate(d * sharpness) * _CloudDensity;
                    float stepTrans = exp(-sigma * minStep * fineScale);
                    float weight = trans * (1 - stepTrans);
                    #if !defined(_DRAW_RAW_DEPTH)
                        float a = GetCloudAltitude(t, dir.y, alt);
                        float3 p = GetCloudPos(dir, t, a);

                        // Where little of it still shows and in the small first steps, this cloud's last light and sky marches stand in
                        bool reuse = fineScale < 1 || trans < 0.3 || (cloudFractusDepth > 0 && a < cloudBottom - cloudSpread - (dot(cloudBottomMoves, 0.5) + 0.03 + 0.5 * _CloudBottomVariation) / cloudInvThickness);
                        [branch]
                        if (!reuse || lastDepths.x < 0)
                            lastDepths = float2(GetLightDepth(p, a, light.marchDir, minStep, d), GetSkyDepth(p, a, minStep, d)) * _CloudDensity;
                        float lightDepth = lastDepths.x;
                        float3 sun = light.color * GetSunTransmittance(a, light.dir.y + t * dot(dir.xz, light.dir.xz) / PLANET_RADIUS) + light.glow;
                        float4 scatters = phases * amps * exp(-lightDepth * float4(1, 0.35, 0.1225, 0.042875));
                        sunSum += exp(-lightDepth) * weight;
                        float scatter = scatters.x * lerp(1, 0.2, smoothstep(10, 45, t)) + scatters.y + scatters.z + scatters.w;
                        scatter = max(scatter, 0.2 * cloudDiffuse / (1 + 0.1 * lightDepth));

                        float skyDepth = lastDepths.y;
                        float skyVis = 0.6 * exp(-skyDepth * 0.5) + 0.4 * exp(-skyDepth * 0.08);
                        float3 ambient = lerp(light.skySide * 0.35, light.skyUp, skyVis) * lerp(0.15, 1, skyVis);
                        // Skylight soaks in the same way, through the shorter of the two ways out. 1.67 * 0.6 is a white surface under the whole sky
                        ambient = max(ambient, 1.67 * cloudDiffuse * lerp(light.skySide, light.skyUp, 0.5) / (1 + 0.1 * min(lightDepth, skyDepth)));
                        ambient *= _CloudAmbientStrength * _CloudAmbientColor;
                        ambient += light.groundLight * _CloudGroundBounce * exp((cloudBottom - a) * cloudInvThickness * 6) * 0.5;
                        color += (sun * scatter * _CloudSunStrength + ambient * 0.6) * weight;
                    #endif
                    distSum += t * weight;
                    // The first one that's thick enough, or the clouds behind it would change its distance
                    #if defined(_DRAW_RAW_DEPTH)
                        if (t > firstEnd && firstCloud.y < 0.25)
                            firstCloud = 0;
                        if (t <= firstEnd || firstCloud.y == 0){
                            firstCloud += float2(t, 1) * weight;
                            firstEnd = t * 1.15;
                        }
                    #endif
                    weightSum += weight;
                    trans *= stepTrans;
                    if (cloudLayers > 1){
                        float2 mask = hit == 0 ? float2(1, 0) : float2(0, 1);
                        layerDist += mask * t * weight;
                        layerWeight += mask * weight;
                        layerTrans *= lerp(1, stepTrans, mask);
                    }
                }
                prevT = t;
                prevD = d;
                float nextScale = min(fineScale * 2, 1);
                t += minStep * ((fineScale + nextScale) * 0.5);
                fineScale = nextScale;
                j++;
            }
        }
        if (weightSum > 0){
            o.transmittance = saturate((trans - 0.01) / 0.99);
            o.color = color * (1 - o.transmittance) / (1 - trans);
            o.dist = distSum / weightSum;
            #if defined(_DRAW_RAW_DEPTH)
                o.dist = firstCloud.y > 0 ? firstCloud.x / firstCloud.y : o.dist;
            #endif
            cloudSunSeen = sunSum / weightSum;
        }
    }
    cloudLayerDepths = float4(o.dist, 0, 1 - o.transmittance, layerWeight.y > 0 && layerWeight.x <= 0 ? 1 : 0);
    if (layerWeight.x > 0 && layerWeight.y > 0){
        float2 mean = layerDist / layerWeight;
        bool firstNear = mean.x <= mean.y;
        cloudLayerDepths = float4(firstNear ? mean.x : mean.y, firstNear ? mean.y : mean.x, 1 - (firstNear ? layerTrans.x : layerTrans.y), firstNear ? 0 : 1);
    }
    cloudSoftness = 0;
    return o;
}

#endif
