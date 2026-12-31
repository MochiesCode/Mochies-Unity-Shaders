#ifndef SKYBOX_FUNCTIONS_INCLUDED
#define SKYBOX_FUNCTIONS_INCLUDED

// The air and the clouds, and how much of what's past them shows
SkyLight GetSkyLight(v2f i, float3 dir, float2 pixel, bool ground){
    float alt = GetCameraAltitude();
    #if defined(SKYBOX_CACHE)
        const float jitter = 0.5;
    #else
        float jitter = GetJitter(pixel);
    #endif
    float horizonMu = GetHorizon(alt);
    float3 airDir = GetAirDirection(dir, alt);
    bool hitsGround;
    float dist = GetAtmosphereDistance(alt, airDir.y, hitsGround);

    CloudLight light = GetCloudLight(i);
    #if !defined(SKYBOX_CACHE)
        CirrusCoords coords = GetCirrusCoords(dir, alt);
    #endif

    Clouds clouds;
    clouds.color = 0;
    clouds.transmittance = 1;
    clouds.dist = 0;
    #if !defined(SHADER_API_MOBILE)
        [branch]
        if (_CloudsToggle == 1){
            clouds = GetClouds(dir, light, alt, jitter);
            airShade = GetCloudShade(i.sunDir.y) * smoothstep(-0.08, 0, dir.y - horizonMu);
        }
    #endif
    float split = clouds.dist > 0 ? min(clouds.dist * _CloudAerialStrength, dist) : GetAirSplit(i, airDir, alt, dist);
    float3 frontDir = ground && clouds.dist > 0 ? dir : airDir;
    // Clouds shade the air in front of them as far as their shadow reaches
    float shaded = (1 - clouds.transmittance) * saturate((cloudCeiling - cloudBottom) / max(light.dir.y, 0.05) / max(clouds.dist, 0.001));
    airMieSun = lerp(1, cloudSunSeen, shaded);
    AirLight front = SKYBOX_PRO_FRONT_AIR(i, frontDir, alt, split, dir.y - horizonMu, jitter);
    airMieSun = 1;
    airShade = 0;

    float fogCloud = 1, fogSky = 1;
    float3 fogColor = 0;
    if (_FogToggle == 1){
        fogCloud = GetFogTransmittance(clouds.dist, frontDir.y, alt);
        fogSky = GetFogTransmittance(500, max(airDir.y, 0.0005), alt);
        fogColor = GetFogColor(i, airDir);
    }

    SkyLight o;
    o.color = clouds.color;
    o.transmittance = clouds.transmittance;
    float3 skyColor = 0;
    [branch]
    if (clouds.transmittance > 0){
        AirLight back = GetLitAir(i, airDir, alt, split, dist, 12, 2, 0.5);
        float3 behind = back.scatter * 0.25 + pow(back.transmittance, 0.25) * i.nightColor;
        // The sky map doesn't have the high clouds
        #if !defined(SKYBOX_CACHE)
            behind = ApplyCirrus(behind, dir, light, coords, o.transmittance);
        #endif
        behind = back.scatter * 0.15 + pow(back.transmittance, 0.15) * behind;
        SKYBOX_PRO_HIGH_CLOUDS(behind, o.transmittance, dir, light, alt, jitter)
        behind = back.scatter * 0.6 + pow(back.transmittance, 0.6) * behind;
        skyColor = behind * clouds.transmittance;
    }
    float3 cloudColor = front.scatter * (1 - clouds.transmittance) + front.transmittance * o.color;
    skyColor = front.scatter * clouds.transmittance + front.transmittance * skyColor;
    cloudColor = cloudColor * fogCloud + fogColor * ((1 - fogCloud) * (1 - clouds.transmittance));
    skyColor = skyColor * fogSky + fogColor * ((1 - fogSky) * clouds.transmittance);
    [branch]
    if (ground && dir.y < horizonMu){
        AirLight low = GetLitAir(i, dir, alt, 0, IntersectHeight(0, dir.y, alt).x, 8, 1.5, 0.5);
        float3 shade = GetGroundShade(dir.y, alt);
        float3 groundColor = low.scatter * shade + low.transmittance * i.groundLight;
        skyColor = lerp(skyColor * shade, groundColor * clouds.transmittance, GetGroundFade(dir.y, alt));
    }
    o.color = cloudColor + skyColor;
    SKYBOX_PRO_RAIN(o, dir, light, alt, ground)
    SKYBOX_PRO_LIGHTNING(o, i, dir, alt, clouds)
    o.transmittance *= fogSky;
    if (dir.y < horizonMu)
        o.transmittance = 0;
    return o;
}

// The guide map has the ground around straight down, finest at the horizon
float2 GetGroundUV(float3 dir, float alt){
    float horizonMu = GetHorizon(alt);
    float down = sqrt(saturate((horizonMu - dir.y) / (1 + horizonMu)));
    return dir.xz * (rsqrt(max(dot(dir.xz, dir.xz), 1e-12)) * (1 - down)) * 0.496 + 0.5;
}

float3 GetGroundDirection(float2 uv, float alt){
    float2 p = (uv - 0.5) / 0.496;
    float radius = length(p);
    float down = 1 - min(radius, 1);
    float horizonMu = GetHorizon(alt);
    float y = horizonMu - max(down * down, 1e-6) * (1 + horizonMu);
    float2 xz = p / max(radius, 1e-6) * sqrt(saturate(1 - y * y));
    return normalize(float3(xz.x, y, xz.y));
}

#if (defined(_CACHED_ON) || defined(_DRAW_GUIDE)) && !defined(SKYBOX_CACHE)
    void SetupSkyMap(inout v2f o){
        // Newer picture, older picture, how much the newer one shows, and whether they have their depth yet
        #if defined(_DRAW_GUIDE)
            float4 drawn = GetSkyMapPictures();
            float4 pictures = float4(drawn.zw, saturate(drawn.x / (GetSkyMapTiles() * GetSkyMapTiles())), drawn.z != drawn.w || drawn.x > 2.5);
        #else
            // The ones the guide was made for, since Unity can draw it before the state map
            float4 pictures = _SkyMapGuide.Load(int3(GUIDE_PICTURES.xy, 0));
        #endif
        float time = GetSkyMapInfo().x;
        o.pictures = pictures.xyz;
        o.ages.x = clamp(GetSecondsBetween(GetSkyMapStart((uint)(pictures.x + 0.5)).w, time), -20, 20);
        o.ages.y = clamp(GetSecondsBetween(GetSkyMapStart((uint)(pictures.y + 0.5)).w, time), -20, 20);
        if (pictures.w < 0.5)
            o.ages = 0;
    }
#endif

#if defined(_CACHED_ON) && !defined(SKYBOX_CACHE)
    float4 SampleSkyMapAt(float2 uv, float picture, float soft){
        return SampleBicubic(_SkyMap, _SkyMap_TexelSize, float2((picture + uv.x) / 3, uv.y), soft);
    }

    // Both pictures with the clouds where they are now. The farther layer is mixed in where it shows
    float4 SampleSkyMap(v2f i, float3 dir, out float highClear){
        float2 uv = GetSkyMapUV(dir);
        float4 cover = SampleGuide(GUIDE_COVER, uv);
        float4 near = SampleGuide(GUIDE_NEAR, uv) / max(cover.xxyy, 0.001);
        float2 newerUV = GetMovedUV(dir, near.xy), olderUV = GetMovedUV(dir, near.zw);
        highClear = cover.w;
        float4 newer, older;
        // A clear sky is smooth, so it doesn't need the sharp filter
        [branch]
        if (cover.z > 0.999){
            newer = _SkyMap.SampleLevel(sampler_linear_clamp, float2((i.pictures.x + newerUV.x) / 3, newerUV.y), 0);
            older = _SkyMap.SampleLevel(sampler_linear_clamp, float2((i.pictures.y + olderUV.x) / 3, olderUV.y), 0);
        }
        else {
            float soft = GetMixSoftness(i.pictures.z, newerUV - olderUV, _SkyMap_TexelSize);
            newer = SampleSkyMapAt(newerUV, i.pictures.x, soft);
            older = SampleSkyMapAt(olderUV, i.pictures.y, soft);
            [branch]
            if (min(cover.x, cover.y) < 0.9999){
                float4 far = SampleGuide(GUIDE_FAR, uv) / max(1 - cover.xxyy, 0.001);
                newerUV = GetMovedUV(dir, far.xy);
                olderUV = GetMovedUV(dir, far.zw);
                soft = GetMixSoftness(i.pictures.z, newerUV - olderUV, _SkyMap_TexelSize);
                newer = lerp(SampleSkyMapAt(newerUV, i.pictures.x, soft), newer, cover.x);
                older = lerp(SampleSkyMapAt(olderUV, i.pictures.y, soft), older, cover.y);
            }
        }
        return lerp(older, newer, i.pictures.z);
    }

    SkyLight GetCachedSkyLight(v2f i, float3 dir){
        float alt = GetCameraAltitude();
        CirrusCoords coords = GetCirrusCoords(dir, alt);
        bool below = !IsSkyMapWhole() && dir.y < GetHorizon(alt);
        float fade = 0;
        [branch]
        if (below)
            fade = GetGroundFade(dir.y, alt);
        SkyLight o;
        o.color = 0;
        o.transmittance = 0;
        float4 map = float4(0, 0, 0, 1);
        // Not where the ground hides the sky completely
        [branch]
        if (fade < 0.9999){
            float highClear;
            map = SampleSkyMap(i, dir, highClear);
            o.color = map.rgb;
            o.transmittance = saturate(map.a);
            SKYBOX_PRO_HIGH_CLOUD_MAP(o, i, dir, alt, highClear)
            [branch]
            if (_CirrusToggle == 1 && dir.y > 0){
                float4 light = SampleGuide(GUIDE_CIRRUS, GetSkyMapUV(dir));
                float hides = GetCirrusCover(dir, coords);
                o.color += light.rgb * (hides * o.transmittance);
                o.transmittance *= 1 - hides * light.a;
            }
        }
        [branch]
        if (below){
            o.color = lerp(o.color * GetGroundShade(dir.y, alt), SampleGuide(GUIDE_GROUND, GetGroundUV(dir, alt)).rgb, fade);
            o.transmittance = 0;
        }
        SKYBOX_PRO_LIGHTNING_MAP(o, i, dir, alt, map.a)
        return o;
    }
#endif

float3 GetSky(v2f i, float3 dir, float2 pixel){
    float3 dirDX = ddx(dir);
    float3 dirDY = ddy(dir);
    SetCloudTime(GetTime().y);
    #if defined(_CACHED_ON) && !defined(SKYBOX_CACHE)
        SkyLight sky = GetCachedSkyLight(i, dir);
    #else
        SkyLight sky = GetSkyLight(i, dir, pixel, true);
    #endif
    float3 col = sky.color;
    [branch]
    if (sky.transmittance > 0.0001)
        col += GetSpace(i, dir, dirDX, dirDY) * GetAirTransmittance(GetCameraAltitude(), dir.y) * sky.transmittance;
    return col;
}

//-----------------------------------------------------------------------------------
// TONEMAPPING
//-----------------------------------------------------------------------------------

float3 ApplyTonemapping(float3 col){
    if (_Tonemapping > 0)
        col /= 0.6;
    return Tonemap(col, _Tonemapping);
}

// Hue, saturation and brightness, after the tonemapping
float3 ApplyFiltering(float3 col){
    float hue = _AutoShift == 1 ? _Hue + GetTurns(_AutoShiftSpeed, GetTime().y).x : _Hue;
    [branch]
    if (frac(hue) != 0){
        if (_HueMode == 0)
            col = HueShift(col, hue);
        else
            col = HueShiftOklab(col, hue, 0);
    }
    col = lerp(dot(col, float3(0.3, 0.59, 0.11)), col, _Saturation);
    return max(col * _Brightness, 0);
}

// Triangular noise, hides banding in smooth gradients and keeps black black
float3 ApplyDither(float3 col, float2 pixel){
    float2 n = frac(52.9829189 * frac(float2(dot(pixel, float2(0.06711056, 0.00583715)), dot(pixel + 47.3, float2(0.00583715, 0.06711056)))));
    float noise = (n.x + n.y - 1) / 255;
    return max(0, col + noise * min(1.7 * sqrt(max(col, 0.002)), 0.038 + 250 * col));
}

#endif
