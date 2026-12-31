#ifndef SKYBOX_CIRRUS_INCLUDED
#define SKYBOX_CIRRUS_INCLUDED

struct HighClouds {
    float3 color;
    float transmittance;
};

struct CirrusCoords {
    float2 pos, dx, dy;
};

CirrusCoords GetCirrusCoords(float3 dir, float alt){
    CirrusCoords o;
    o.pos = dir.xz * IntersectHeight(_CirrusAltitude * 0.001, max(dir.y, 0.001), alt).y;
    o.dx = ddx(o.pos);
    o.dy = ddy(o.pos);
    return o;
}

float4 SampleHighClouds(float2 uv, float2 dx, float2 dy){
    return _HighCloudTex.SampleGrad(sampler_linear_repeat_aniso8, uv, dx, dy);
}

// How much of what's past them they hide
float GetCirrusCover(float3 dir, CirrusCoords coords){
    float s, c;
    sincos(_CirrusRotation * UNITY_PI / 180, s, c);
    float2x2 rot = float2x2(c, -s, s, c);
    float2 wind = mul(rot, GetWind(_CirrusAltitude * 0.001, _CirrusSpeed)) / _CirrusScale;
    float2 uv = mul(rot, coords.pos) / _CirrusScale;
    float2 dx = mul(rot, coords.dx) / _CirrusScale;
    float2 dy = mul(rot, coords.dy) / _CirrusScale;
    // Each layer wraps its own offset, or the fine one would jump when the broad one's wraps
    float2 broad = SampleHighClouds(uv - GetTurns(wind.xyy, cloudTime).xy, dx, dy).rg;
    float hides = 0;
    // Where even the most fibers can't make any cover, there's nothing to draw
    float most = broad.g + max((broad.r * 0.88 - 0.38) * _CirrusFibers, (broad.r * 0.88 - 0.5) * _CirrusFibers) * 0.9 - (1 - _CirrusCoverage);
    [branch]
    if (most > 0){
        float fine = SampleHighClouds(uv * 2.7 + 0.31 - GetTurns(wind.xyy * 2.7, cloudTime).xy, dx * 2.7, dy * 2.7).r;
        // The fibers eat into the coverage, so the edges fray along the wind instead of following its outline
        float fibers = broad.r * 0.88 + fine * 0.12 - 0.5;
        float cover = saturate((broad.g + fibers * _CirrusFibers * 0.9 - (1 - _CirrusCoverage)) / (max(_CirrusSoftness, 0.02) * 1.1));
        float density = cover * cover * 1.3 * (1 + fibers * _CirrusFibers);
        hides = 1 - exp(-density * _CirrusDensity / max(abs(dir.y) + 0.12, 0.05));
    }
    return hides;
}

// Their light where they hide everything
float3 GetCirrusLight(float3 dir, CloudLight light, float2 pos){
    float sunMu = light.dir.y + length(pos) * dot(dir.xz, light.dir.xz) / PLANET_RADIUS;
    float3 sun = light.color * GetSunTransmittance(_CirrusAltitude * 0.001, sunMu) + light.glow * 0.5;
    float cosSun = dot(dir, light.dir);
    float phase = lerp(HenyeyGreenstein(cosSun, 0.75), HenyeyGreenstein(cosSun, -0.2), 0.5) + 0.04;
    return sun * phase * _CirrusBrightness + light.skyUp * 0.6;
}

HighClouds GetCirrus(float3 dir, CloudLight light, CirrusCoords coords){
    HighClouds o;
    float hides = GetCirrusCover(dir, coords);
    o.transmittance = 1 - hides;
    o.color = 0;
    [branch]
    if (hides > 0)
        o.color = GetCirrusLight(dir, light, coords.pos) * hides;
    return o;
}

// Puts it in front of what's behind it
float3 ApplyCirrus(float3 behind, float3 dir, CloudLight light, CirrusCoords coords, inout float transmittance){
    float horizonFade = smoothstep(0, 0.06, dir.y);
    [branch]
    if (_CirrusToggle == 1 && horizonFade > 0){
        HighClouds cirrus = GetCirrus(dir, light, coords);
        behind = lerp(behind, behind * cirrus.transmittance + cirrus.color, horizonFade);
        transmittance *= lerp(1, cirrus.transmittance, horizonFade);
    }
    return behind;
}

#endif