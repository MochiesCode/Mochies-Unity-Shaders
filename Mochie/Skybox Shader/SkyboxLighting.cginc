#ifndef SKYBOX_LIGHTING_INCLUDED
#define SKYBOX_LIGHTING_INCLUDED

#define SUN_ILLUMINANCE 20.0

float GetJitter(float2 pixel){
    return frac(52.9829189 * frac(dot(pixel, float2(0.06711056, 0.00583715))));
}

// Sky radiance per unit of light: straight up (0), toward the light, away from it and to its sides (1 to 4)
float3 GetAirAround(float3 lightDir, float alt, uint side){
    float3 dir = float3(0, 1, 0);
    if (side > 0){
        dir = normalize(float3(lightDir.x, 0, lightDir.z) + float3(1e-5, 0, 0));
        dir = side < 3 ? dir : float3(-dir.z, 0, dir.x);
        dir = normalize((side % 2 == 1 ? dir : -dir) + float3(0, 0.45, 0));
    }
    bool ground;
    return GetAirLight(dir, lightDir, alt, GetAtmosphereDistance(alt, dir.y, ground), 8, 2).scatter;
}

// The glow over the horizon after sunset
float3 GetGlowLight(float3 sunDir, float alt){
    float3 dir = normalize(float3(sunDir.x, 0, sunDir.z) + float3(1e-5, 0.07, 0));
    bool ground;
    return GetAirLight(dir, sunDir, alt, GetAtmosphereDistance(alt, dir.y, ground), 16, 2).scatter;
}

#if (defined(_CACHED_ON) || defined(_DRAW_GUIDE) || defined(SKYBOX_CACHE)) && !defined(_DRAW_STATE)
    #define SKY_LIGHT_MAPPED
#endif

// Texel is where the state map has it
void GetSkyAmbient(float3 lightDir, float alt, uint texel, out float3 up, out float3 around){
    around = 0;
    #if defined(SKY_LIGHT_MAPPED)
        up = LoadSkyLight(texel);
        [unroll]
        for (uint j = 1; j < 5; j++)
            around += LoadSkyLight(texel + j) * 0.25;
    #else
        up = GetAirAround(lightDir, alt, 0);
        [loop]
        for (uint j = 1; j < 5; j++)
            around += GetAirAround(lightDir, alt, j) * 0.25;
    #endif
}

void SetupLighting(inout v2f o){
    float alt = GetCameraAltitude();
    float lightAlt = max(alt, _CloudBottom * 0.001);
    float3 sunDir = GetSunDirection();
    float3 moonDir = GetMoonDirection(sunDir);
    float3 sunColor = _SunTint * _SunStrength * SUN_ILLUMINANCE;
    SKYBOX_PRO_SUN_LIGHT(sunColor, sunDir)
    float phase = _MoonPhaseSource == 1 ? 0.5 - 0.5 * cos(_MoonPhase * UNITY_TWO_PI) : 0.5 - 0.5 * dot(sunDir, moonDir);
    float3 moonColor = _MoonTint * _MoonLightColor * (_MoonLightStrength * _MoonToggle * phase * SUN_ILLUMINANCE);

    float night = smoothstep(-0.02, -0.2, sunDir.y);
    float3 nightColor = _NightColor * night;
    float3 sunUp, sunAround, moonUp, moonAround;
    GetSkyAmbient(sunDir, lightAlt, 0, sunUp, sunAround);
    GetSkyAmbient(moonDir, lightAlt, 5, moonUp, moonAround);
    float3 skyUp = lerp(sunUp, sunAround, 0.5) * sunColor + lerp(moonUp, moonAround, 0.5) * moonColor + nightColor;
    float3 skySide = sunAround * sunColor + moonAround * moonColor + nightColor;
    float3 ground = skyUp * 0.4 + skySide * 0.6;
    ground += GetSunTransmittance(0.001, sunDir.y) * saturate(sunDir.y) * UNITY_INV_PI * sunColor;
    ground += GetSunTransmittance(0.001, moonDir.y) * saturate(moonDir.y) * UNITY_INV_PI * moonColor;
    SKYBOX_PRO_SKY_LIGHT(skyUp, skySide, ground, sunDir, alt)

    // Open up the exposure as it gets dark
    float brightness = dot(skySide, float3(0.2126, 0.7152, 0.0722));
    float exposure = pow(max(1, 0.45 / max(brightness, 1e-5)), _AutoExposure);

    float sunFade = smoothstep(-0.115, -0.07, sunDir.y);
    float moonFade = smoothstep(-0.115, -0.16, sunDir.y) * smoothstep(-0.02, 0.06, moonDir.y);
    bool moonlit = sunDir.y < -0.115;
    o.sunDir = float4(sunDir, exposure);
    o.moonDir = float4(moonDir, smoothstep(-0.04, -0.24, sunDir.y));
    o.lightDir = float4(moonlit ? moonDir : sunDir, phase);
    o.nightColor = nightColor * exposure;
    o.sunColor = sunColor * exposure;
    o.moonColor = moonColor * exposure;
    o.lightColor = (moonlit ? moonColor * moonFade : sunColor * sunFade) * exposure;
    o.skyUp = skyUp * exposure;
    o.skySide = skySide * exposure;
    o.groundLight = (_GroundColor * ground * (1 - _CloudShade) + _NightGroundColor * night * 0.05) * exposure;

    SKYBOX_PRO_NIGHT_LIGHT(o)

    // The glow over the horizon lights the clouds after sunset
    #if defined(SKY_LIGHT_MAPPED)
        o.glow = LoadSkyLight(10) * o.sunColor;
    #else
        o.glow = GetGlowLight(sunDir, lightAlt) * o.sunColor;
    #endif
    o.glow *= 0.6 * smoothstep(0.12, -0.02, sunDir.y);
}

// Air lit by the sun and the moon
AirLight GetLitAir(v2f i, float3 dir, float alt, float start, float end, uint steps, float power, float jitter){
    AirLight air = GetAirLight(dir, i.sunDir.xyz, alt, start, end, steps, power, jitter);
    air.scatter *= i.sunColor;
    [branch]
    if (i.sunDir.y < -0.03 && dot(i.moonColor, 1) > 0)
        air.scatter += GetAirLight(dir, i.moonDir.xyz, alt, start, end, steps, power, jitter).scatter * i.moonColor;
    air.scatter += i.nightColor * (1 - air.transmittance);
    return air;
}

float GetHorizon(float alt){
    return -sqrt(alt * (2 * PLANET_RADIUS + alt)) / (PLANET_RADIUS + alt);
}

// How much shows through the low fog
float GetFogTransmittance(float dist, float mu, float alt){
    float height = max(_FogHeight * 0.001, 0.001);
    float k = mu / height;
    float depth = abs(k * dist) < 0.001 ? dist : (1 - exp(-clamp(k * dist, -20, 80))) / k;
    return exp(-max(depth, 0) * _FogDensity * 0.01 * exp(-alt / height));
}

float GetGroundFade(float y, float alt){
    float depression = max(GetHorizon(alt) - y, 0);
    float fade = (1 - exp(-depression * 3 / max(_HorizonFade, 0.001))) * _GroundOpacity;
    if (_FogToggle == 1)
        fade *= GetFogTransmittance(alt / max(-y, 0.0001), y, alt);
    return fade;
}

// The clouds keep the sunlight from the air over the ground
float3 GetGroundShade(float y, float alt){
    float amount = saturate((GetHorizon(alt) - y) * 150);
    if (_FogToggle == 1)
        amount *= GetFogTransmittance(500, 0.0005, alt);
    return lerp(1, lerp(1, _CloudAmbientColor, _CloudShade) * (1 - _CloudShade), amount);
}

float3 GetFogColor(v2f i, float3 dir){
    float3 col = unity_FogColor.rgb;
    if (_FogColorSource == 0){
        float3 sun = GetSunTransmittance(0.5, i.lightDir.y) * i.lightColor;
        float phase = lerp(0.0796, HenyeyGreenstein(dot(dir, i.lightDir.xyz), 0.65), 0.6);
        col = _FogColor * (lerp(i.skySide, i.skyUp, 0.5) + sun * phase * _FogSunStrength);
    }
    return col;
}

CloudLight GetCloudLight(v2f i){
    CloudLight light;
    light.dir = i.lightDir.xyz;
    light.marchDir = normalize(float3(light.dir.x, max(light.dir.y, 0.06), light.dir.z));
    light.color = i.lightColor;
    light.glow = i.glow;
    light.skyUp = i.skyUp;
    light.skySide = i.skySide;
    light.groundLight = i.groundLight + _NightGroundColor * (i.sunDir.w * i.moonDir.w * 0.1);
    return light;
}

// Below the horizon the air keeps the horizon's color
float3 GetAirDirection(float3 dir, float alt){
    dir.y = max(dir.y, GetHorizon(alt) + 0.0005);
    return normalize(dir);
}

// How far the air in front of the high clouds goes
float GetAirSplit(v2f i, float3 airDir, float alt, float dist){
    float split = dist * 0.1;
    SKYBOX_PRO_AIR_SPLIT(split, i, airDir, alt)
    return min(split, dist);
}

#endif