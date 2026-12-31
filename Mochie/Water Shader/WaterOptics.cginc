#ifndef WATER_OPTICS_INCLUDED
#define WATER_OPTICS_INCLUDED

// One model for the water as a medium, seen from above or below: what's behind a path fades and takes on the absorption's
// color, and the water scatters the sun's and sky's light toward the viewer along it

float4 _DepthTint;

// How much fog the water has: the Depth Tint's alpha, with Fog and Depth Effects on
float GetFogAmount(){
    return _DepthEffectsToggle == 1 && _FogToggle == 1 ? _DepthTint.a : 0;
}

// Opaque water gets its color from the fog, so it always has it
float GetSurfaceFogAmount(){
    #if defined(_OPAQUE_MODE_ON)
        return _DepthTint.a;
    #else
        return GetFogAmount();
    #endif
}
float _FogDistance, _FogGradient;
float4 _AbsorptionColor;
float _AbsorptionDistance, _AbsorptionDepth;
float _VolumetricLighting;
float _FogShade;
float _FogSunGlow;
int _SubsurfaceToggle;
float _SubsurfaceStrength, _SubsurfaceThreshold;

#define SUNLIGHT_FADE 2

// How much of what's behind a path still shows. It reaches 0, so deep water hides the floor
float GetFogVisibility(float distance, out float seen){
    float visibility = exp2(-distance / max(_FogDistance, 0.001));
    seen = 1 - visibility;
    return saturate((visibility - 1.0 / 256) * (256.0 / 255));
}

float GetFogVisibility(float distance){
    float seen;
    return GetFogVisibility(distance, seen);
}

// How much sunlight is left after a path down through the water
float GetSunlightVisibility(float lightPath){
    float visibility = exp2(-lightPath / max(_FogDistance * SUNLIGHT_FADE, 0.001));
    return saturate((visibility - 1.0 / 256) * (256.0 / 255));
}

float3 GetAbsorptionPerMeter(){
    return _DepthEffectsToggle == 1 && _AbsorptionToggle == 1 ? -log(clamp(_AbsorptionColor.rgb, 0.001, 1)) / max(_AbsorptionDistance, 0.01) : 0;
}

float3 GetAbsorption(float3 perMeter, float distance){
    return exp(-perMeter * max(distance, 0));
}

// A path through the water plus the depth its light came down through
float3 GetWaterAbsorption(float3 perMeter, float path, float depth){
    return GetAbsorption(perMeter, path + max(depth, 0) * _AbsorptionDepth);
}

float3 GetFogGradient(float3 tint, float dirY){
    return tint * exp2(_FogGradient * 2 * dirY);
}

// The water's own light along a path, sunlit and skylit are how much of each reaches it (shadows, sky view)
float3 GetFogLightSeen(WaterLight light, float sunlit, float skylit, float seen){
    float sun = light.sunLit * sunlit;
    return (light.sun * sun + light.sky * skylit) * (seen * (256.0 / 255));
}

float3 GetFogLight(WaterLight light, float3 dirInWater, float sunlit, float skylit, float distance){
    float seen;
    GetFogVisibility(distance, seen);
    return GetFogGradient(_DepthTint.rgb, dirInWater.y) * GetFogLightSeen(light, sunlit, skylit, seen);
}

// The view's direction after it enters the water
float3 GetWaterViewDir(float3 viewDir, float3 up){
    float cosI = saturate(dot(viewDir, up));
    float cosT = sqrt(1 - (1 - cosI * cosI) / (WATER_IOR * WATER_IOR));
    return -viewDir / WATER_IOR + (cosI / WATER_IOR - cosT) * up;
}

// Toward the sun, as the light travels under the surface
float3 GetWaterLightDir(float3 lightDir){
    if (lightDir.y <= 0)
        return lightDir;
    float2 across = lightDir.xz / WATER_IOR;
    return float3(across.x, sqrt(1 - dot(across, across)), across.y);
}

// Toward the sun as its light comes in through the surface at this normal (pointing out of the water)
float3 GetWaterLightDir(float3 lightDir, float3 normal){
    float3 inWater = refract(-lightDir, normal, 1.0 / WATER_IOR);
    return lightDir.y > 0 && any(inWater) ? -inWater : GetWaterLightDir(lightDir);
}

// How far the bent sunlight lands from the straight ray, per meter of depth
float2 GetBentLightShift(float3 lightDir){
    float3 waterLightDir = GetWaterLightDir(lightDir);
    return waterLightDir.xz / max(waterLightDir.y, 0.01) - lightDir.xz / max(lightDir.y, 0.01);
}

// Snell's window, seen from under the surface: the part of the view that leaves the water, with its exact Fresnel transmission and
// an edge softened over the pixel's footprint. refractedDir is where the view goes out
float GetSnellsWindowSinT2(float3 viewDir, float3 normal){
    float cosI = saturate(dot(normal, viewDir));
    return WATER_IOR * WATER_IOR * (1 - cosI * cosI);
}

float GetSnellsWindow(float3 viewDir, float3 normal, float softness, out float3 refractedDir, out float edgeBlur){
    float cosI = saturate(dot(normal, viewDir));
    float sinT2 = WATER_IOR * WATER_IOR * (1 - cosI * cosI);
    float cosT = sqrt(saturate(1 - sinT2));
    refractedDir = normalize(-WATER_IOR * viewDir + (WATER_IOR * cosI - cosT) * normal);
    softness = max(softness, 0.0001);
    float sinT2Edge = min(sinT2, 1 - softness);
    float cosTEdge = sqrt(1 - sinT2Edge);
    float cosIEdge = sqrt(1 - sinT2Edge / (WATER_IOR * WATER_IOR));
    float rs = (WATER_IOR * cosIEdge - cosTEdge) / (WATER_IOR * cosIEdge + cosTEdge);
    float rp = (WATER_IOR * cosTEdge - cosIEdge) / (WATER_IOR * cosTEdge + cosIEdge);
    float transmission = 1 - 0.5 * (rs * rs + rp * rp);
    transmission *= 1 - smoothstep(1 - softness, 1 + softness, sinT2);
    edgeBlur = saturate((sinT2 - (1 - softness)) / softness);
    // How much of the view the surface reflects back down
    return saturate(1 - transmission);
}

// A little light still gets out just past the critical angle
#define WINDOW_LEAK 0.15
#define WINDOW_LEAK_WIDTH 0.06
float GetSnellsWindowLeak(float3 viewDir, float3 normal){
    float past = max(GetSnellsWindowSinT2(viewDir, normal) - 1, 0);
    return WINDOW_LEAK * exp2(-past * past / WINDOW_LEAK_WIDTH);
}

// Outside the window the surface mirrors the lit depths. Where a ripple tilts it, the reflection looks deeper or shallower, so
// it darkens or brightens by up to MIRROR_STOPS
#define MIRROR_CONTRAST 4
#define MIRROR_STOPS 2
float3 GetSnellsWindowMirror(float3 tint, float3 viewDir, float3 normal, float3 flatNormal){
    float stops = MIRROR_CONTRAST * (GetSnellsWindowSinT2(viewDir, flatNormal) - GetSnellsWindowSinT2(viewDir, normal));
    return tint * exp2(clamp(stops, -MIRROR_STOPS, MIRROR_STOPS));
}

// Glare around the sun: past the light's own brightness it grows only logarithmically, and under a dim light it fades faster
// than the light does
#define GLARE_FULL_LIGHT 0.5
float3 LimitGlare(float3 glare, float3 light){
    float lightLum = max(dot(light, float3(0.2126, 0.7152, 0.0722)), 1e-5);
    glare *= saturate(lightLum / GLARE_FULL_LIGHT);
    float lum = dot(glare, float3(0.2126, 0.7152, 0.0722));
    float held = lum > lightLum ? lightLum * (1 + log(lum / lightLum)) : lum;
    return glare * (held / max(lum, 1e-8));
}

// Fournier-Forand phase function fit to Petzold's ocean water measurements (Mobley et al. 2002)
#define WATER_PHASE_NU -0.29175
#define WATER_PHASE_K 133.3333
float GetWaterPhaseForward(float d){
    float dnu = pow(d, WATER_PHASE_NU);
    float x = 1 - d;
    return ((WATER_PHASE_K - 1) * (1 - dnu) + WATER_PHASE_NU * x * (1 - WATER_PHASE_K / d)) / (x * x * dnu);
}

float GetWaterPhase(float cosTheta){
    cosTheta = min(cosTheta, 0.99998896);
    float d = WATER_PHASE_K * (0.5 - 0.5 * cosTheta);
    float forward = abs(1 - d) < 0.02 ? lerp(14.28596, 13.65463, (d - 0.98) * 25) : GetWaterPhaseForward(d);
    return forward + 0.0059853 * (3 * cosTheta * cosTheta - 1);
}

float GetWaterPhaseSpread(float cosTheta, float spread){
    spread = max(spread, 0.003);
    float angle2 = max(2 - 2 * cosTheta, 0);
    float peakWidth2 = 1.69 * spread * spread;
    float peak = 20.8 * pow(spread, 0.477) * exp(-angle2 / (2 * peakWidth2)) / (6.283185 * peakWidth2);
    return GetWaterPhase(1 - 0.5 * (angle2 + 0.81 * spread * spread)) + peak;
}

float GetSunScatterAlong(float extinction, float fade, float viewLength){
    return abs(fade * viewLength) > 0.0001 ? extinction * (1 - exp(min(-fade * viewLength, 60))) / fade : extinction * viewLength;
}

float GetSunBounceGlow(float angle, float path){
    float u = (log2(angle + 0.015) + 2.2) / 3.9;
    float v = (log2(clamp(path, 0.1, 8)) + 0.16) / 3.16;
    float k0 = 3.857603 + v * (0.014009 + v * (-0.175391 + v * -0.165681));
    float k1 = -8.113357 + v * (0.704543 + v * (0.859216 + v * 0.961337));
    float k2 = -3.118255 + v * (-2.110076 + v * (-1.036668 + v * 2.668217));
    float k3 = 2.759468 + v * (-6.298669 + v * (0.195018 + v * 1.917465));
    float k4 = 6.443089 + v * (-1.253249 + v * (2.768706 + v * -6.427536));
    float k5 = -3.583837 + v * (7.337542 + v * (1.194305 + v * -5.999087));
    float k6 = -6.103816 + v * (4.637043 + v * (-0.517724 + v * -0.109740));
    return exp2(k0 + u * (k1 + u * (k2 + u * (k3 + u * (k4 + u * (k5 + u * k6))))));
}

// How much the surface's slopes spread the light that comes through it
float GetSurfaceSlopeSpread(GerstnerWaves waves){
    float variance = 0.0265 * (_NormalStr0 * _NormalStr0 + _NormalStr1 * _NormalStr1);
    [unroll]
    for (int n = 0; n < 4; n++){
        float steepness = waves.wave[n].w * length(waves.wave[n].xy);
        variance += 0.25 * steepness * steepness;
    }
    return sqrt(variance);
}

float GetSunlightSpread(float3 lightDir, GerstnerWaves waves){
    float turn = 1 - lightDir.y / (WATER_IOR * max(GetWaterLightDir(lightDir).y, 0.01));
    return turn * GetSurfaceSlopeSpread(waves);
}

// How bright the sun's glow is for a viewer at a depth
float GetUnderwaterSunGlow(float depth, float3 lightDir){
    float lightPath = max(depth, 0) / max(GetWaterLightDir(lightDir).y, 0.01);
    return max(_FogSunGlow, 0) * GetSunTransmission(lightDir.y) * GetSunlightVisibility(lightPath);
}

// The sun's light scattered toward the viewer along a view in the water: x straight from the sun, y bounced. glowDir is where
// the sunlight comes from along the view, which the waves where it came in tilt
float2 GetSunScatter(float3 dir, float3 lightDir, float3 glowDir, float viewLength, float spread, float viewerDepth){
    float3 waterLightDir = GetWaterLightDir(lightDir);
    float lightY = max(waterLightDir.y, 0.01);
    float extinction = 0.693147 / max(_FogDistance, 0.001);
    viewLength = min(viewLength, 1e5);
    float lightPath = max(viewerDepth, 0) / lightY;
    float unscattered = exp2(-lightPath / max(_FogDistance * SUNLIGHT_FADE, 0.001));
    float allFade = max(extinction * (1 - dir.y / (lightY * SUNLIGHT_FADE)), extinction * 0.1);
    float allAlong = GetSunScatterAlong(extinction, allFade, viewLength);
    float unscatteredAlong = unscattered * GetSunScatterAlong(extinction, extinction * (1 - dir.y / lightY), viewLength);
    float shown = exp(-allFade * viewLength);
    float glowDistance = max(1 / allFade - viewLength * shown / max(1 - shown, 1e-5), 0);
    float glowPath = extinction * max(viewerDepth - dir.y * glowDistance, 0) / lightY;
    float cosTheta = dot(dir, glowDir);
    float sharp = GetWaterPhaseSpread(cosTheta, spread) * unscatteredAlong;
    float wide = GetSunBounceGlow(acos(clamp(cosTheta, -1, 1)), glowPath) * max(allAlong - unscatteredAlong, 0);
    return float2(sharp, wide) * (lightDir.y > 0.01);
}

float GetSkyHazeShape(float angle, float center, float width, float blur, float4 inside, float inside4, float4 outside, float outside4){
    float edge = 1 / (1 + exp((center - angle) / sqrt(width * width + blur)));
    float i = inside.x + angle * (inside.y + angle * (inside.z + angle * (inside.w + angle * inside4)));
    float o = outside.x + angle * (outside.y + angle * (outside.z + angle * (outside.w + angle * outside4)));
    return exp2(i + edge * o);
}

// The sky's light scattered toward the viewer along a view in the water, brightest just inside Snell's window
#define WATER_SKY_SCATTER 0.1392
float3 GetSkyHaze(float3 dir, float dist, float viewerDepth, float3 tint, float slopeSpread, float3 skyLight){
    float angle = acos(clamp(dir.y, -1, 1));
    float extinction = 0.693147 / max(_FogDistance, 0.001);
    float pathExtinction = extinction * (1 - dir.y / (0.838 * SUNLIGHT_FADE));
    float viewLength = min(dist, 1e5);
    float shown = exp(-pathExtinction * viewLength);
    float hazeDistance = max(1 / pathExtinction - viewLength * shown / max(1 - shown, 1e-5), 0);
    float s = sqrt(saturate(extinction * max(viewerDepth - dir.y * hazeDistance, 0) * 0.125));
    float3 weights = float3(1.317928, -0.407015, 0.062326) + s * (float3(-0.96752, 1.965208, -0.931129) + s * (float3(-10.473895, 10.778359, -0.379909) +
        s * (float3(18.360999, -23.876827, 5.629137) + s * float3(-8.252189, 11.57812, -3.405942))));
    float blur = slopeSpread * slopeSpread * 0.303964;
    float shape = weights.x * GetSkyHazeShape(angle, 0.857, 0.034418, blur, float4(2.419445, 3.029292, -16.27872, 27.743537), -16.180987, float4(7.648105, -22.613179, 27.762892, -31.077288), 16.563672);
    shape += weights.y * GetSkyHazeShape(angle, 0.859, 0.041572, blur, float4(2.571372, 1.820492, -11.978307, 21.293417), -14.138623, float4(3.947629, -10.328101, 13.210906, -20.892791), 14.048755);
    shape += weights.z * GetSkyHazeShape(angle, 0.86, 0.141872, blur, float4(2.851177, -0.182233, -3.241528, -1.324534), -1.409206, float4(14.68589, -27.876768, 16.950895, -1.752213), 1.676557);
    float scatter = WATER_SKY_SCATTER * max(shape, 0) * extinction / pathExtinction * (1 - shown);
    float3 waterHue = tint / max(dot(tint, float3(0.2125, 0.7154, 0.0721)), 0.0001);
    return skyLight * waterHue * (scatter * GetSunlightVisibility(max(viewerDepth, 0) / 0.838));
}

// Looking through the water from inside it: how much of what's at the end of a view still shows, with the depth its light came
// down through (endDepth), and the water's own light along the view: its fog, the sun's glow and the sky's haze. shafts is how
// much of the view's sunlight the shadows leave for the fog (x) and the glow (y), and how much skylight the sky view leaves (z). Views that end on the surface take the
// glow's direction from the surface there (glowDir), so it bends with the waves like the sun in Snell's window
float3 GetUnderwaterTransmittance(float dist, float endDepth, float3 perMeter){
    return lerp(1, GetFogVisibility(dist), GetFogAmount()) * GetWaterAbsorption(perMeter, dist, endDepth);
}

struct UnderwaterView {
    float3 transmittance;
    float3 light;
};

UnderwaterView GetUnderwaterView(WaterLight light, GerstnerWaves waves, float3 dir, float dist, float viewerDepth, float endDepth, float3 perMeter, float3 shafts, float3 glowDir){
    UnderwaterView view;
    view.transmittance = GetUnderwaterTransmittance(dist, endDepth, perMeter);
    // Shade is how much of the fog's light the sun's shadows take, so the shafts show the same whatever the sun's share of it
    float3 fog = GetFogLight(light, dir, 1, shafts.z, dist) * (1 - saturate(_FogShade) * (1 - shafts.x));
    // The sun's glow is part of the volumetric lighting
    float3 glow = 0;
    [branch]
    if (_VolumetricLighting == 1 && _FogSunGlow > 0){
        float sunGlow = GetUnderwaterSunGlow(viewerDepth, light.dir);
        float2 sunScatter = GetSunScatter(dir, light.dir, glowDir, dist, GetSunlightSpread(light.dir, waves), viewerDepth);
        // Its bounced light still comes from close to the sun, so the same casters hide it
        glow = LimitGlare(_DepthTint.rgb * light.sun * (sunGlow * shafts.y * (sunScatter.x + sunScatter.y)), light.sun);
    }
    float3 haze = GetSkyHaze(dir, dist, viewerDepth, _DepthTint.rgb, GetSurfaceSlopeSpread(waves), light.sky) * shafts.z;
    view.light = (fog + glow + haze) * GetFogAmount();
    return view;
}

#if defined(UNITY_PASS_FORWARDADD)
sampler3D _WaterAirlightTable;
static const float3 AirlightTableSize = float3(32, 16, 65);

#if defined(WATER_RUNTIME_LIGHT_TYPE)
// AutoLight takes a pass without light keywords for a directional light, so it leaves these out
unityShadowCoord4x4 unity_WorldToLight;
sampler2D_float _LightTexture0;
sampler2D_float _LightTextureB0;

// Without light keywords, point and spot lights are the ones with a position, and spot lights the ones whose light matrix is a
// projection. The glow doesn't read cookies, so lights with one glow like the same lights without
bool IsLocalLight(){
    return _WorldSpaceLightPos0.w != 0;
}

bool IsSpotLight(){
    return any(unity_WorldToLight[3].xyz != 0);
}

// AutoLight's attenuation for point, spot and directional lights, with a spot's cookie. Both textures are read outside any
// branch, so their mips are picked as before, and a directional light doesn't use what they return
fixed GetLightAttenuation(float3 worldPos){
    unityShadowCoord4 lightCoord = mul(unity_WorldToLight, unityShadowCoord4(worldPos, 1));
    float reach = dot(lightCoord.xyz, lightCoord.xyz);
    bool spot = IsSpotLight();
    fixed4 lightTex = tex2D(_LightTexture0, spot ? lightCoord.xy / lightCoord.w + 0.5 : reach.rr);
    fixed spotFalloff = tex2D(_LightTextureB0, reach.xx).r;
    if (!IsLocalLight())
        return 1;
    return spot ? (lightCoord.z > 0) * lightTex.w * spotFalloff : lightTex.r;
}
#endif

// The table's integral from t to pi/2 of exp(-u (psi(t') - psi(t))), psi(t) = SUNLIGHT_FADE tan(t) + sqrt(tan(t)^2 + r^2)
float GetAirlightTail(float u, float r, float t){
    float3 coord = float3(u / (u + 1), r, t / UNITY_PI + 0.5);
    return tex3Dlod(_WaterAirlightTable, float4((coord * (AirlightTableSize - 1) + 0.5) / AirlightTableSize, 0)).r;
}

// A point light's light scattered toward the viewer by the fog between x0 and x1 along a view, in closed form (Sun et al. 2005,
// even phase), per unit of the light's color. It falls off like Unity's lights, range^2 / 25 over (distance^2 + (range / 5)^2),
// and its own way through the water fades like the sun's. The table holds the integral from each end of the view onward, so
// each end's exponent is what's left of the light there, and nothing big cancels
float GetPointAirlight(float3 viewer, float3 dir, float x0, float x1, float3 lightPos, float range, float extinction){
    float lightExtinction = extinction / SUNLIGHT_FADE;
    float3 toLight = lightPos - viewer;
    float along = dot(toLight, dir);
    float across = sqrt(max(dot(toLight, toLight) - along * along, 0));
    float soft = range * 0.2;
    float spread = sqrt(across * across + soft * soft);
    float u = lightExtinction * spread;
    float r = across / spread;
    float2 offset = float2(x0, x1) - along;
    float2 t = atan(offset / spread);
    float2 left = exp(-extinction * float2(x0, x1) - lightExtinction * sqrt(offset * offset + across * across));
    float2 tails = left * float2(GetAirlightTail(u, r, t.x), GetAirlightTail(u, r, t.y));
    return extinction * soft * soft / spread * max(tails.x - tails.y, 0);
}

#if defined(SPOT) || defined(WATER_RUNTIME_LIGHT_TYPE)
// The part of a view inside a spot light's cone: where its projection's x and y are within half its w, in front of it. The
// cone's front half is convex, so that's one stretch of the view
float2 ClipToSpotCone(float3 viewer, float3 dir, float2 span){
    float4 rowX = unity_WorldToLight[0], rowY = unity_WorldToLight[1], rowW = unity_WorldToLight[3];
    float3 p = float3(dot(rowX.xyz, viewer) + rowX.w, dot(rowY.xyz, viewer) + rowY.w, dot(rowW.xyz, viewer) + rowW.w);
    float3 d = float3(dot(rowX.xyz, dir), dot(rowY.xyz, dir), dot(rowW.xyz, dir));
    float a = d.x * d.x + d.y * d.y - 0.25 * d.z * d.z;
    float b = p.x * d.x + p.y * d.y - 0.25 * p.z * d.z;
    float c = p.x * p.x + p.y * p.y - 0.25 * p.z * p.z;
    float disc = b * b - a * c;
    float root = sqrt(max(disc, 0));
    float safeA = abs(a) > 1e-8 ? a : 1e-8;
    float lo = min((-b - root) / safeA, (-b + root) / safeA);
    float hi = max((-b - root) / safeA, (-b + root) / safeA);
    float2 inside;
    if (disc < 0)
        inside = a < 0 ? float2(-1e30, 1e30) : float2(1, 0);
    else if (a > 0)
        inside = float2(lo, hi);
    else
        inside = p.z + d.z * (hi + 1) > 0 ? float2(hi, 1e30) : float2(-1e30, lo);
    if (abs(d.z) > 1e-6){
        float front = -p.z / d.z;
        if (d.z > 0)
            inside.x = max(inside.x, front);
        else
            inside.y = min(inside.y, front);
    }
    else if (p.z <= 0)
        inside = float2(1, 0);
    return float2(max(inside.x, span.x), min(inside.y, span.y));
}
#endif

#if defined(POINT) || defined(SPOT) || defined(POINT_COOKIE) || defined(WATER_RUNTIME_LIGHT_TYPE)
// A point or spot light's reach along a view
float2 GetPointLightSpan(float3 start, float3 dir, float2 span){
    float range = 1 / max(length(unity_WorldToLight[2].xyz), 1e-6);
    float3 toLight = _WorldSpaceLightPos0.xyz - start;
    float along = dot(toLight, dir);
    float across2 = max(dot(toLight, toLight) - along * along, 0);
    float halfChord = sqrt(max(range * range - across2, 0));
    span = float2(max(0, along - halfChord), min(span.y, along + halfChord));
    #if defined(WATER_RUNTIME_LIGHT_TYPE)
        [branch]
        if (IsSpotLight())
            span = ClipToSpotCone(start, dir, span);
    #elif defined(SPOT)
        span = ClipToSpotCone(start, dir, span);
    #endif
    if (across2 >= range * range)
        span = float2(1, 0);
    return span;
}

// A point or spot light's glow over the part of a view it reaches
float3 GetPointFogLight(float3 start, float3 dir, float2 span, float surfaceHeight, float extinction){
    float3 light = 0;
    float3 lightPos = _WorldSpaceLightPos0.xyz;
    float range = 1 / max(length(unity_WorldToLight[2].xyz), 1e-6);
    [branch]
    if (span.y > span.x){
        float airlight = GetPointAirlight(start, dir, span.x, span.y, lightPos, range, extinction);
        float above = lightPos.y - surfaceHeight;
        [branch]
        if (above > 0){
            float3 closest = start + dir * clamp(dot(lightPos - start, dir), span.x, span.y);
            float depth = max(surfaceHeight - closest.y, 0);
            float airPath = distance(lightPos, closest) * above / max(above + depth, 1e-4);
            airlight *= exp(min(extinction / SUNLIGHT_FADE * airPath, 30));
        }
        light = _LightColor0.rgb * airlight;
    }
    return light;
}
#endif

// A directional light's glow, like the sun's fog light
float3 GetDirectionalFogLight(float2 span, float extinction){
    float3 lightDir = _WorldSpaceLightPos0.xyz;
    return _LightColor0.rgb * (saturate(lightDir.y) * GetSunTransmission(lightDir.y) * (1 - exp(-extinction * span.y)));
}

// An extra light scattered toward the viewer along a view through the water, in closed form: point and spot lights by Sun et al.
// 2005 over the part of the view within their range (and a spot's cone), directional lights like the sun's fog light. A light
// above the surface only fades over the part of its way that's under the water, taken where the view passes closest to it
// Where along a view an extra light reaches: within its range, and a spot's cone. It's empty where y <= x
float2 GetLocalLightSpan(float3 start, float3 dir, float viewLength){
    float2 span = float2(0, min(viewLength, 1e5));
    #if defined(WATER_RUNTIME_LIGHT_TYPE)
        [branch]
        if (IsLocalLight())
            span = GetPointLightSpan(start, dir, span);
    #elif defined(POINT) || defined(SPOT) || defined(POINT_COOKIE)
        span = GetPointLightSpan(start, dir, span);
    #endif
    return span;
}

// The light's glow over the part of the view it reaches, from GetLocalLightSpan
float3 GetLocalFogLightSpan(float3 start, float3 dir, float2 span, float surfaceHeight){
    float extinction = 0.693147 / max(_FogDistance, 0.001);
    float3 light;
    #if defined(WATER_RUNTIME_LIGHT_TYPE)
        [branch]
        if (IsLocalLight())
            light = GetPointFogLight(start, dir, span, surfaceHeight, extinction);
        else
            light = GetDirectionalFogLight(span, extinction);
    #elif defined(POINT) || defined(SPOT) || defined(POINT_COOKIE)
        light = GetPointFogLight(start, dir, span, surfaceHeight, extinction);
    #else
        light = GetDirectionalFogLight(span, extinction);
    #endif
    return light * (256.0 / 255);
}

float3 GetLocalFogLight(float3 start, float3 dir, float viewLength, float surfaceHeight){
    return GetLocalFogLightSpan(start, dir, GetLocalLightSpan(start, dir, viewLength), surfaceHeight);
}
#endif

#endif // WATER_OPTICS_INCLUDED
