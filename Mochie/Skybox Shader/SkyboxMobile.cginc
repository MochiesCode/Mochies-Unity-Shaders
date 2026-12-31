#ifndef SKYBOX_MOBILE_INCLUDED
#define SKYBOX_MOBILE_INCLUDED

// Skybox Mobile works the air out per vertex, and the pixels add the sun's halo, the clouds and space

struct MobileAir {
    float3 rayleigh, mie, multi, transmittance;
};

// The phase is the same along the whole ray, so the sums leave it out and each pixel applies its own
void MarchMobileAir(inout MobileAir air, float3 dir, float3 sunDir, float alt, float start, float end, uint steps, float power){
    float r = PLANET_RADIUS + alt;
    float dist = end - start;
    float prev = 0;
    air.rayleigh = 0;
    air.mie = 0;
    air.multi = 0;
    air.transmittance = 1;
    [loop]
    for (uint j = 0; j < steps; j++){
        float next = dist * pow((j + 1.0) / steps, power);
        float stepSize = next - prev;
        float t = start + prev + stepSize * 0.5;
        prev = next;
        float3 p = float3(dir.x * t, r + dir.y * t, dir.z * t);
        float len = length(p);
        float h = max(0, len - PLANET_RADIUS);
        float mu = dot(p, sunDir) / len;
        float3 density = GetAirDensity(h);
        float3 rayleigh = RAYLEIGH_SCATTER * density.x;
        float mie = MIE_SCATTER * density.y;
        float3 extinction = GetExtinction(density);
        float3 stepTrans = exp(-extinction * stepSize);
        float3 weight = air.transmittance * (1 - stepTrans) / max(extinction, 1e-7);
        float3 sun = GetSunTransmittance(h, mu);
        float3 multi = GetMultiScatter(h, mu);
        ApplyAirShade(sun, multi, h);
        air.rayleigh += weight * rayleigh * sun;
        air.mie += weight * mie * sun;
        air.multi += weight * (rayleigh + mie) * multi;
        air.transmittance *= stepTrans;
    }
}

// The PC sky's air in front of the high clouds and behind them, layered the same way
void SetupMobileAir(inout v2f o){
    float alt = GetCameraAltitude();
    float3 airDir = GetAirDirection(normalize(o.dir), alt);
    bool hitsGround;
    float dist = GetAtmosphereDistance(alt, airDir.y, hitsGround);
    float split = dist * 0.1;
    MobileAir front, back;
    airShade = _CloudsToggle == 1 ? GetCloudShade(o.sunDir.y) * smoothstep(-0.08, 0, normalize(o.dir).y - GetHorizon(alt)) : 0;
    MarchMobileAir(front, airDir, o.sunDir.xyz, alt, 0, split, 8, 1.5);
    airShade = 0;
    MarchMobileAir(back, airDir, o.sunDir.xyz, alt, split, dist, 12, 2);
    float3 frontRest = front.multi * o.sunColor + o.nightColor * (1 - front.transmittance);
    float3 backRest = back.multi * o.sunColor + o.nightColor * (1 - back.transmittance);
    [branch]
    if (o.sunDir.y < -0.03 && dot(o.moonColor, 1) > 0){
        frontRest += GetAirLight(airDir, o.moonDir.xyz, alt, 0, split, 8, 1.5, 0.5).scatter * o.moonColor;
        backRest += GetAirLight(airDir, o.moonDir.xyz, alt, split, dist, 12, 2, 0.5).scatter * o.moonColor;
    }
    // Clouds hide the sun, so the air in front of them doesn't glow around it
    o.cloudAir = ((front.rayleigh * RayleighPhase(dot(airDir, o.sunDir.xyz)) + front.mie * 0.08) * o.sunColor + frontRest) / max(1 - front.transmittance, 0.0001);
    o.cloudExtinction = -log(max(front.transmittance, 0.0001)) / max(split, 0.001);
    float3 tf = front.transmittance;
    float3 tb = back.transmittance;
    float3 backWeight = tf * (0.6 + 0.15 * pow(tb, 0.6) + 0.25 * pow(tb, 0.75));
    o.rayleigh = (front.rayleigh + back.rayleigh * backWeight) * o.sunColor;
    o.mie = (front.mie + back.mie * backWeight) * o.sunColor;
    o.airLight = frontRest + backRest * backWeight + tf * tb * o.nightColor;

    // The cirrus covers the far quarter of the air behind it and the night. That part's phase is taken at the vertex
    float cosSun = dot(airDir, o.sunDir.xyz);
    float3 backScatter = (back.rayleigh * RayleighPhase(cosSun) + back.mie * CornetteShanksPhase(cosSun, _MieAnisotropy)) * o.sunColor + backRest;
    o.cirrusWeight = tf * pow(tb, 0.75);
    o.cirrusBehind = o.cirrusWeight * (backScatter * 0.25 + pow(tb, 0.25) * o.nightColor);
}

static float mobileBaseShift = 0;

// The PC clouds' field without the fine detail, 0.4 below the edge at most. Over 0 is inside, and top is how high it reaches there
float GetMobileCloudField(float3 p, float a, float size, bool noisy, out float top){
    float2 mips = max(0, log2(size) + cloudTexels.xy);
    float4 map = _CloudMap.SampleLevel(sampler_linear_repeat, p.xz / _CloudMapScale - cloudMapWind, mips.x);
    float h = (a - cloudBottom - mobileBaseShift) * cloudInvThickness - (map.a - 0.5) * _CloudBottomVariation;
    float coverage = min((map.r - (1 - _CloudCoverage)) * _CloudEdge, 1.15);
    float highest = lerp(0.2, 1, _CloudType) * lerp(1, 0.35 + 0.65 * map.b, _CloudHeightVariation);
    float rise = max(h / highest, 0);
    float bottom = h - (map.b - 0.5) * cloudBottomMoves.x;
    float d = coverage - rise * rise * 1.1 - max(1 - bottom * (8 - cloudBottomRound * saturate(1 - coverage * 1.5)), 0);
    // The shape noise takes about this much away
    top = highest * sqrt(saturate((coverage - 0.36 * _CloudShapeStrength) / 1.1));
    float room = 0.35 * _CloudBillow + 0.1;
    float shown = saturate((d + room) * 8);
    float noise = -0.36 * _CloudShapeStrength;
    [branch]
    if (noisy && shown > 0){
        float2 shape = _CloudShapeTex.SampleLevel(sampler_linear_repeat, mul(cloudNoiseRotation, p * float3(1, 0.75, 1)) / _CloudShapeScale - cloudShapeWind, mips.y).rg;
        noise = (shape.r - 1) * _CloudShapeStrength + (shape.g - 0.5) * _CloudBillow;
    }
    return max(d + noise * shown, -0.4);
}

float GetMobileCloudDetail(float3 p, float h, float t){
    float mip = log2(t * 0.0015) + cloudTexels.z;
    float3 uv = p / _CloudDetailScale - cloudDetailWind;
    float coarse = _CloudDetailTex.SampleLevel(sampler_linear_repeat, uv, max(0, mip)).r;
    float fine = _CloudDetailTex.SampleLevel(sampler_linear_repeat, uv * 4.17 + 0.37, max(0, mip + 2)).r;
    return lerp(1 - coarse, coarse, saturate(h * 10)) - 0.5 + (fine - 0.5) * 0.5;
}

float3 GetMobileCloudLight(v2f i, float3 dir, float t, float alt, float detail, float top){
    CloudLight light = GetCloudLight(i);
    float a = GetCloudAltitude(t, dir.y, alt);
    float3 p = GetCloudPos(dir, t, a);
    float h = (a - cloudBottom) * cloudInvThickness;
    float size = max(t * 0.002, 0.05);
    float sharpness = _CloudSharpness * 0.7;
    // The view's steps can miss the cloud's real surface, so the light starts from where they put it
    float below = 0, lightDepth = 0, prev = -detail;
    float4 spots = float4(0, 0.12, 0.5, clamp(0.4 / cloudInvThickness, 1.6, 6));
    float4 sizes = float4(1, 1, 3, 8) * size;
    // Near steps are short enough
    [loop]
    for (uint j = t < 4 ? 1 : 0; j < 4; j++){
        float unused;
        float d = GetMobileCloudField(p + light.marchDir * spots[j], a + light.marchDir.y * spots[j], sizes[j], j < 3, unused);
        if (j == 0)
            below = max(-d, 0);
        else {
            lightDepth += GetAverageDensity(prev, d + below, sharpness) * (spots[j] - spots[j - 1]) * _CloudDensity;
            prev = d + below;
        }
    }
    float skyDepth = max(top - h, 0) / cloudInvThickness * _CloudDensity * 0.3;

    // The rest is the PC clouds' light
    float cosSun = dot(dir, light.marchDir);
    float4 phases = float4(CloudPhase(cosSun, 1), CloudPhase(cosSun, 0.6), CloudPhase(cosSun, 0.36), CloudPhase(cosSun, 0.216));
    float4 amps = float4(1, _CloudMultiScatter, _CloudMultiScatter * _CloudMultiScatter, _CloudMultiScatter * _CloudMultiScatter * _CloudMultiScatter);
    float4 scatters = phases * amps * exp(-lightDepth * float4(1, 0.35, 0.1225, 0.042875));
    float scatter = scatters.x * lerp(1, 0.2, smoothstep(10, 45, t)) + scatters.y + scatters.z + scatters.w;
    scatter = max(scatter, 0.2 * cloudDiffuse / (1 + 0.1 * lightDepth));
    float3 sun = light.color * GetSunTransmittance(a, light.dir.y + t * dot(dir.xz, light.dir.xz) / PLANET_RADIUS) + light.glow;

    float skyVis = 0.6 * exp(-skyDepth * 0.5) + 0.4 * exp(-skyDepth * 0.08);
    float3 ambient = lerp(light.skySide * 0.35, light.skyUp, skyVis) * lerp(0.15, 1, skyVis);
    ambient = max(ambient, 1.67 * cloudDiffuse * lerp(light.skySide, light.skyUp, 0.5) / (1 + 0.1 * min(lightDepth, skyDepth)));
    ambient *= _CloudAmbientStrength * _CloudAmbientColor;
    ambient += light.groundLight * _CloudGroundBounce * exp(-h * 6) * 0.5;
    return (sun * scatter * _CloudSunStrength + ambient * 0.6) * (1 + detail * 2);
}

// Every ray looks at the same distances, and the field is a smooth curve between them, or the steps would show in the clouds
SkyLight GetMobileClouds(v2f i, float3 dir, float alt){
    SkyLight o;
    o.color = 0;
    o.transmittance = 1;
    float thickness = lerp(0.2, 1, _CloudType) / cloudInvThickness;
    [branch]
    if (_CloudsToggle == 1 && cloudSpread > 0)
        mobileBaseShift = GetCloudBaseShift(GetCloudPos(dir, clamp(IntersectHeight(cloudBottom, dir.y, alt).y * 1.3, 0, _CloudMaxDistance), 0).xz);
    float low = cloudBottom + mobileBaseShift - 0.12 / cloudInvThickness;
    float high = cloudBottom + mobileBaseShift + thickness * 1.1;
    float start, end;
    [branch]
    if (_CloudsToggle == 1 && GetCloudRange(dir.y, alt, low, high, start, end) && start < _CloudMaxDistance){
        end = min(end, _CloudMaxDistance);
        // About 10 steps from the bottom to the top. Past 8 kilometers they're finer, since low rays cross more clouds
        float growth = pow(alt < cloudBottom ? clamp((cloudBottom + thickness - alt) / max(cloudBottom - alt, 0.01), 1.5, 8) : 8, 0.1);
        float farGrowth = pow(growth, 0.6);
        float t = max(start, 0.1) / 8;
        t = 8 * (t < 1 ? pow(growth, ceil(log(t) / log(growth))) : pow(farGrowth, ceil(log(t) / log(farGrowth))));
        float to = t / growth, from = to / growth;
        float4 field = -0.4;
        float2 details = 0;
        float trans = 1, prev = -0.4, thickest = 0, top = 0;
        float3 sums = 0; // distance, detail, weight
        uint lit = 0;
        bool done = false;
        [loop]
        for (uint j = 0; j < 40 && !done; j++){
            float nextTop = 0;
            field = float4(field.yzw, -0.4);
            [branch]
            if (t < end){
                float a = GetCloudAltitude(t, dir.y, alt);
                field.w = GetMobileCloudField(GetCloudPos(dir, t, a), a, t * 0.0015, true, nextTop);
            }
            // The fine detail is only read near the edges
            details = float2(details.y, 0);
            float nearness = clamp(5 / to, 0.15, 3);
            float strength = _CloudDetailStrength * pow(nearness, nearness > 1 ? 0.4 : 0.6);
            [branch]
            if (field.z > -0.75 * strength && field.z < strength){
                float a = GetCloudAltitude(to, dir.y, alt);
                details.y = GetMobileCloudDetail(GetCloudPos(dir, to, a), (a - cloudBottom) * cloudInvThickness, to) * strength * 0.9 * saturate(4 - 4 * field.z / strength);
            }
            [branch]
            if (max(field.y, field.z) > -0.75 * strength - 0.05){
                float sharpness = min(_CloudSharpness * 0.7, 1000 / (cloudSlope * to));
                float3 curve = float3(field.z - field.x, 2 * field.x - 5 * field.y + 4 * field.z - field.w, 3 * (field.y - field.z) + field.w - field.x) * 0.5;
                [loop]
                for (uint k = 1; k <= 4; k++){
                    float s = k * 0.25;
                    float detail = lerp(details.x, details.y, s);
                    // The detail's lumps add up along the ray, so the clouds get a bit bigger with it
                    float d = field.y + s * (curve.x + s * (curve.y + s * curve.z)) + detail * 0.8 + strength * 0.2;
                    float weight = trans * (1 - exp(-GetAverageDensity(prev, d, sharpness) * (to - from) * 0.25 * _CloudDensity));
                    sums += float3(lerp(from, to, s - 0.125), detail, 1) * weight;
                    trans -= weight;
                    thickest = max(thickest, d);
                    prev = d;
                }
            }
            else
                prev = -0.4;
            done = from >= end;
            // Each cloud gets its own light
            [branch]
            if (sums.z > 0 && (done || prev <= 0 || trans < 0.02)){
                float surface = sums.x / sums.z;
                // The edges are about two pixels wide, or they would flicker
                float hides = sums.z * saturate(thickest / (cloudSlope * surface * 0.002)) * smoothstep(_CloudMaxDistance, _CloudMaxDistance * 0.85, surface);
                [branch]
                if (hides > 0.02){
                    float3 col = GetMobileCloudLight(i, dir, surface, alt, sums.y / sums.z, top);
                    float3 air = exp(-i.cloudExtinction * surface * _CloudAerialStrength);
                    col = i.cloudAir * (1 - air) + col * air;
                    if (_FogToggle == 1){
                        float fog = GetFogTransmittance(surface, dir.y, alt);
                        col = col * fog + GetFogColor(i, dir) * (1 - fog);
                    }
                    hides = (hides - 0.02) * 1.0204;
                    o.color += col * hides;
                    o.transmittance -= hides;
                }
                trans = o.transmittance;
                sums = 0;
                thickest = 0;
                done = done || trans < 0.02 || ++lit > 2;
            }
            if (sums.z < 0.5)
                top = nextTop;
            from = to;
            to = t;
            t *= t < 7.99 ? growth : farGrowth;
        }
        // The last 2% never fill up
        float hidden = 1 - o.transmittance;
        o.transmittance = saturate(1 - hidden * 1.02);
        o.color *= (1 - o.transmittance) / max(hidden, 0.0001);
    }
    return o;
}

float3 GetMobileSky(v2f i, float3 dir){
    float3 dirDX = ddx(dir);
    float3 dirDY = ddy(dir);
    SetCloudTime(GetTime().y);
    float alt = GetCameraAltitude();
    float3 airDir = GetAirDirection(dir, alt);
    float cosSun = dot(airDir, i.sunDir.xyz);
    float3 col = i.rayleigh * RayleighPhase(cosSun) + i.mie * CornetteShanksPhase(cosSun, _MieAnisotropy) + i.airLight;
    float shown = 1;
    float cirrusFade = smoothstep(0, 0.06, dir.y);
    [branch]
    if (_CirrusToggle == 1 && cirrusFade > 0){
        HighClouds cirrus = GetCirrus(dir, GetCloudLight(i), GetCirrusCoords(dir, alt));
        col -= cirrusFade * (i.cirrusBehind * (1 - cirrus.transmittance) - i.cirrusWeight * cirrus.color);
        shown = lerp(1, cirrus.transmittance, cirrusFade);
    }
    if (_FogToggle == 1){
        float fog = GetFogTransmittance(500, max(airDir.y, 0.0005), alt);
        col = col * fog + GetFogColor(i, airDir) * (1 - fog);
        shown *= fog;
    }
    [branch]
    if (dir.y < GetHorizon(alt)){
        AirLight low = GetLitAir(i, dir, alt, 0, IntersectHeight(0, dir.y, alt).x, 4, 1.5, 0.5);
        float3 shade = GetGroundShade(dir.y, alt);
        col = lerp(col * shade, low.scatter * shade + low.transmittance * i.groundLight, GetGroundFade(dir.y, alt));
        shown = 0;
    }
    SkyLight clouds = GetMobileClouds(i, dir, alt);
    col = col * clouds.transmittance + clouds.color;
    shown *= clouds.transmittance;
    [branch]
    if (shown > 0.0001)
        col += GetSpace(i, dir, dirDX, dirDY) * GetAirTransmittance(alt, dir.y) * shown;
    return col;
}

#endif
