#ifndef SKYBOX_ATMOSPHERE_INCLUDED
#define SKYBOX_ATMOSPHERE_INCLUDED

// "A Scalable and Production Ready Sky and Atmosphere Rendering Technique" by Sebastien Hillaire

#define RAYLEIGH_SCATTER (float3(0.005802, 0.013558, 0.0331) * _RayleighStrength * _SkyTint)
#define MIE_SCATTER (0.003996 * _MieStrength)
#define MIE_EXTINCT (0.00444 * _MieStrength)
#define OZONE_ABSORB (float3(0.00065, 0.001881, 0.000085) * _OzoneStrength)

float GetCameraAltitude(){
    return max(_Altitude * 0.001, 0.001);
}

float3 GetAirDensity(float alt){
    return float3(exp(-alt * 0.125), exp(-alt * 0.8333333), saturate(1 - abs(alt - 25) * 0.0666667));
}

float3 GetExtinction(float3 density){
    return RAYLEIGH_SCATTER * density.x + MIE_EXTINCT * density.y + OZONE_ABSORB * density.z;
}

float3 GetAirColumns(float alt, float mu){
    float r = PLANET_RADIUS + alt;
    float rho = sqrt(max(alt * (PLANET_RADIUS + r), 0));
    float dMin = ATMOSPHERE_HEIGHT - alt;
    float d = sqrt(max(r * r * mu * mu + dMin * (ATMOSPHERE_RADIUS + r), 0)) - r * mu;
    float2 uv = float2((d - dMin) / (rho + ATMOSPHERE_HORIZON - dMin), rho / ATMOSPHERE_HORIZON);
    uv = saturate(uv) * float2(255.0/256, 63.0/64) + float2(0.5/256, 0.5/64);
    return _AtmosphereDepth.SampleLevel(sampler_linear_clamp, uv, 0).rgb;
}

float3 GetAirTransmittance(float alt, float mu){
    alt = clamp(alt, 0, ATMOSPHERE_HEIGHT);
    float3 c = GetAirColumns(alt, mu);
    return exp(-(RAYLEIGH_SCATTER * c.x + MIE_EXTINCT * c.y + OZONE_ABSORB * c.z));
}

float GetPlanetShadow(float alt, float mu){
    float r = PLANET_RADIUS + alt;
    float horizon = -sqrt(max(alt * (PLANET_RADIUS + r), 0)) / r;
    return smoothstep(-0.00465, 0.00465, mu - horizon);
}

float3 GetSunTransmittance(float alt, float mu){
    alt = clamp(alt, 0, ATMOSPHERE_HEIGHT);
    return GetAirTransmittance(alt, mu) * GetPlanetShadow(alt, mu);
}

float3 GetMultiScatter(float alt, float mu){
    float2 uv = float2(sign(mu) * pow(abs(mu), 0.6666667) * 0.5 + 0.5, sqrt(saturate(alt / ATMOSPHERE_HEIGHT)));
    return _AtmosphereMultiscatter.SampleLevel(sampler_linear_clamp, uv, 0).rgb * _MultiScatterStrength;
}

float RayleighPhase(float c){
    return 0.0596831 * (1 + c * c);
}

float CornetteShanksPhase(float c, float g){
    float g2 = g * g;
    return 0.1193662 * ((1 - g2) * (1 + c * c)) / ((2 + g2) * pow(abs(1 + g2 - 2 * g * c), 1.5));
}

// Distance to the top of the atmosphere, or to the ground
float GetAtmosphereDistance(float alt, float mu, out bool hitsGround){
    float r = PLANET_RADIUS + alt;
    float groundDisc = r * r * mu * mu - alt * (PLANET_RADIUS + r);
    hitsGround = mu < 0 && groundDisc >= 0;
    float ground = -r * mu - sqrt(max(groundDisc, 0));
    float top = sqrt(max(r * r * mu * mu + (ATMOSPHERE_HEIGHT - alt) * (ATMOSPHERE_RADIUS + r), 0)) - r * mu;
    return max(hitsGround ? ground : top, 0);
}

struct AirLight {
    float3 scatter;
    float3 transmittance;
};

// How much of the sun's forward glow the air gets, less in front of clouds that hide the sun
static float airMieSun = 1;
// How much of the sunlight the clouds keep from the air under them, on average
static float airShade = 0;

void ApplyAirShade(inout float3 single, inout float3 multi, float h){
    float layer = lerp(_CloudBottom, _CloudTop, 0.3 * lerp(0.35, 1, _CloudType)) * 0.001;
    float shade = airShade * smoothstep(0, 0.3, layer - h);
    single *= 1 - shade;
    multi *= 1 - shade * (0.5 + 0.5 * _CloudShade);
}

AirLight GetAirLight(float3 dir, float3 sunDir, float alt, float start, float end, uint steps, float power, float jitter){
    float cosSun = dot(dir, sunDir);
    float rayleighPhase = RayleighPhase(cosSun);
    float miePhase = CornetteShanksPhase(cosSun, _MieAnisotropy) * airMieSun;
    float r = PLANET_RADIUS + alt;
    float dist = end - start;
    AirLight air;
    air.scatter = 0;
    air.transmittance = 1;
    float prev = 0;
    [loop]
    for (uint j = 0; j < steps; j++){
        float next = dist * pow((j + 1.0) / steps, power);
        float stepSize = next - prev;
        float t = start + prev + stepSize * jitter;
        prev = next;
        float3 p = float3(dir.x * t, r + dir.y * t, dir.z * t);
        float len = length(p);
        float h = max(0, len - PLANET_RADIUS);
        float mu = dot(p, sunDir) / len;
        float3 density = GetAirDensity(h);
        float3 rayleigh = RAYLEIGH_SCATTER * density.x;
        float mie = MIE_SCATTER * density.y;
        float3 extinction = GetExtinction(density);
        float3 single = (rayleigh * rayleighPhase + mie * miePhase) * GetSunTransmittance(h, mu);
        float3 multi = (rayleigh + mie) * GetMultiScatter(h, mu);
        ApplyAirShade(single, multi, h);
        SKYBOX_PRO_AIR(single, multi, dir * t, h, sunDir, t, stepSize)
        float3 stepTrans = exp(-extinction * stepSize);
        air.scatter += air.transmittance * (single + multi) * (1 - stepTrans) / max(extinction, 1e-7);
        air.transmittance *= stepTrans;
    }
    return air;
}

AirLight GetAirLight(float3 dir, float3 sunDir, float alt, float dist, uint steps, float power){
    return GetAirLight(dir, sunDir, alt, 0, dist, steps, power, 0.5);
}

#endif
