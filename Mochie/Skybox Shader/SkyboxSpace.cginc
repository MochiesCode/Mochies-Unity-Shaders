#ifndef SKYBOX_SPACE_INCLUDED
#define SKYBOX_SPACE_INCLUDED

// The star map's layout (.design/make_sky_maps.py)
#define STAR_CELLS 128
#define STAR_CELL_ROWS 192
// Stars fainter than this are kept smaller, so they reach fewer cells
#define STAR_FAINT 6.5
// Light of a magnitude 0 star
#define STAR_BRIGHTNESS 2.5e-5
// Softer steps than real magnitudes, closer to how the eye sees them, and to the presets' starry look
#define STAR_CONTRAST 0.8
// Where the brightest stars and planets ease off, so they stay sharp points instead of spreading into a wide glow
#define STAR_PEAK 1.5
// So Milky Way Brightness looks as it did with the painted Milky Way the panorama replaced
#define MILKY_WAY_BRIGHTNESS 1.4
// The moon illusion: people see the sky as a dome this many times wider than it's high, so the sun and moon look bigger toward the horizon
#define HORIZON_SIZE 1.6

float3 GetDirection(float azimuth, float elevation){
    float2 s, c;
    sincos(float2(azimuth, elevation) * UNITY_PI / 180, s, c);
    return float3(s.x * c.y, s.y, c.x * c.y);
}

// How much bigger the sun or moon looks in this direction than it is
float GetIllusion(float3 dir){
    float height = saturate(dir.y);
    return rsqrt(height * height + (1 - height * height) / (HORIZON_SIZE * HORIZON_SIZE));
}

// The scene's directional light, which the editor and SkyboxUpdater copy into the material
float3 GetSunDirection(){
    #if defined(SKYBOX_CACHE) && !defined(_DRAW_STATE)
        return GetDrawnSunDirection();
    #elif defined(_DRAW_GUIDE)
        return _SkyMapState.Load(int3(SKY_SUN_NOW, 0, 0)).xyz;
    #else
        return GetDirection(_SunAzimuth, _SunElevation);
    #endif
}

float3 GetMoonDirection(float3 sunDir){
    #if defined(_DRAW_GUIDE)
        float3 moonDir = _SkyMapState.Load(int3(SKY_SUN_NOW + 1, 0, 0)).xyz;
    #else
        float3 moonDir = GetDirection(_MoonAzimuth, _MoonElevation);
        if (_MoonSource == 0)
            moonDir = -sunDir;
    #endif
    return moonDir;
}

float3 RotateAboutAxis(float3 dir, float3 axis, float angle){
    float s, c;
    sincos(angle, s, c);
    return dir * c + cross(axis, dir) * s + axis * dot(axis, dir) * (1 - c);
}

// How far the stars have turned about the pole, in radians
float GetStarTurn(){
    return _StarRotation * UNITY_PI / 180 + GetTurns(_StarSpeed / 360, GetTime().y).x * UNITY_TWO_PI;
}

// A direction in the sky as a J2000 equatorial one: x toward the March equinox, z toward the north celestial pole
float3 GetStarDirection(float3 dir){
    float s, c;
    sincos(_StarAzimuth * UNITY_PI / 180, s, c);
    dir = float3(dir.x * c - dir.z * s, dir.y, dir.x * s + dir.z * c);
    sincos(_StarTilt * UNITY_PI / 180, s, c);
    float2 meridian = float2(dir.y * c - dir.z * s, dir.x);
    float pole = dir.y * s + dir.z * c;
    sincos(GetStarTurn(), s, c);
    float3 today = float3(meridian.x * c - meridian.y * s, meridian.x * s + meridian.y * c, pole);
    // Earth's axis turns about the ecliptic's pole
    return RotateAboutAxis(today, float3(0, -0.3977772, 0.9174821), -_StarPrecession * UNITY_PI / 180);
}

// The star map's cell a direction is in, the same way .design/make_sky_maps.py finds it
uint GetStarCell(float3 dir){
    float3 a = abs(dir);
    uint axis = a.x >= a.y && a.x >= a.z ? 0 : (a.y >= a.z ? 1 : 2);
    float major = axis == 0 ? a.x : (axis == 1 ? a.y : a.z);
    float2 uv = float2(axis == 0 ? dir.y : dir.x, axis == 2 ? dir.y : dir.z) / major;
    float side = axis == 0 ? dir.x : (axis == 1 ? dir.y : dir.z);
    uint2 cell = (uint2)clamp(floor((uv * 0.5 + 0.5) * STAR_CELLS), 0, STAR_CELLS - 1);
    return ((axis * 2 + (side > 0 ? 1 : 0)) * STAR_CELLS + cell.y) * STAR_CELLS + cell.x;
}

// Temperature from B-V (Ballesteros 2012), then the Planck curve at 610, 550 and 465 nm
float3 GetStarColor(float bv){
    float temperature = 4600 * (1 / (0.92 * bv + 1.7) + 1 / (0.92 * bv + 0.62));
    float3 wavelength = float3(0.61, 0.55, 0.465);
    float3 color = 1 / (wavelength * wavelength * wavelength * wavelength * wavelength * (exp(14388 / (wavelength * temperature)) - 1));
    return lerp(color / dot(color, float3(0.2126, 0.7152, 0.0722)), 1, 0.35);
}

// A star's light at this pixel
float3 GetStarLight(float3 starDir, float3 at, float magnitude, float bv, float pixelSize, float faintest){
    // Glare makes bright stars look a little bigger
    float size = 0.0004 + 0.0003 * saturate((3 - magnitude) * 0.25);
    float radius = min(max(size, pixelSize * 0.8), magnitude > STAR_FAINT ? 0.0009 : 0.00175);
    float3 offset = starDir - at;
    float peak = exp2(-1.328771 * STAR_CONTRAST * magnitude) * _StarBrightness * STAR_BRIGHTNESS / (radius * radius);
    peak = STAR_PEAK * log(1 + peak / STAR_PEAK);
    float shown = saturate((faintest - magnitude) * 2 + 0.5);
    return GetStarColor(bv) * (exp(-dot(offset, offset) / (radius * radius)) * peak * shown);
}

// xyz the planet's J2000 direction, w its magnitude
float3 GetPlanetLight(float3 starDir, float4 planet, float bv, float pixelSize, float faintest){
    float3 offset = starDir - planet.xyz;
    float3 light = 0;
    [branch]
    if (dot(offset, offset) < 0.00003)
        light = GetStarLight(starDir, planet.xyz, planet.w, bv, pixelSize, faintest);
    return light;
}

// The SKY2000 catalog, brightest first in each cell
float3 GetStars(float3 starDir, float pixelSize, float elevation){
    float twinkleScale = lerp(1, 0.35, saturate(elevation * 1.5));
    // Density 0.6 shows stars to magnitude 8.2
    float faintest = 8.2 + 2.5 * log10(max(_StarDensity, 1e-4) / 0.6);
    uint cell = GetStarCell(starDir);
    float4 cells = _StarMap.Load(int3((cell >> 1) & 255, cell >> 9, 0));
    float2 list = (cell & 1) ? cells.ba : cells.rg;
    uint start = (uint)list.x;
    uint count = (uint)list.y;
    float3 stars = 0;
    // A star adds nothing past 4 times the largest radius GetStarLight gives this pixel
    float reach = min(max(0.0007, pixelSize * 0.8), 0.00175);
    reach *= reach * 16;
    [loop]
    for (uint i = 0; i < count; i++){
        uint entry = start + i;
        float4 star = _StarMap.Load(int3(entry & 255, STAR_CELL_ROWS + (entry >> 8), 0));
        float magnitude = floor(star.w / 128);
        float bv = (star.w - magnitude * 128) * 0.02 - 0.5;
        magnitude = magnitude * 0.01 - 2;
        [branch]
        if (magnitude > faintest + 0.25)
            break;
        float3 offset = starDir - star.xyz;
        [branch]
        if (dot(offset, offset) < reach){
            float2 h = frac(star.xy * 4357.13 + star.w * 0.0137);
            float twinkle = 1 + _StarTwinkle * twinkleScale * sin(GetFoldedTime() * (3 + 5 * h.x) + h.y * UNITY_TWO_PI);
            stars += GetStarLight(starDir, star.xyz, magnitude, bv, pixelSize, faintest) * twinkle;
        }
    }
    // The planets shine steadily. B-V colors from Mercury to Neptune
    stars += GetPlanetLight(starDir, _SkyPlanet0, 0.93, pixelSize, faintest);
    stars += GetPlanetLight(starDir, _SkyPlanet1, 0.82, pixelSize, faintest);
    stars += GetPlanetLight(starDir, _SkyPlanet2, 1.36, pixelSize, faintest);
    stars += GetPlanetLight(starDir, _SkyPlanet3, 0.83, pixelSize, faintest);
    stars += GetPlanetLight(starDir, _SkyPlanet4, 1.04, pixelSize, faintest);
    stars += GetPlanetLight(starDir, _SkyPlanet5, 0.56, pixelSize, faintest);
    stars += GetPlanetLight(starDir, _SkyPlanet6, 0.41, pixelSize, faintest);
    return stars;
}

// J2000 equatorial to galactic coordinates
static const float3x3 galacticFrame = {
    -0.0548755604, -0.8734370902, -0.4838350155,
    0.4941094279, -0.4448296300, 0.7469822445,
    -0.8676661490, -0.1980763734, 0.4559837762
};

// NASA's star map in galactic coordinates, with the stars taken out
float3 GetMilkyWay(float3 starDir, float3 starDX, float3 starDY){
    float3 g = mul(galacticFrame, starDir);
    float3 gx = mul(galacticFrame, starDX);
    float3 gy = mul(galacticFrame, starDY);
    float flat = max(dot(g.xy, g.xy), 1e-5);
    float2 uv = float2(0.5 - atan2(g.y, g.x) / UNITY_TWO_PI, 0.5 + asin(clamp(g.z, -1, 1)) / UNITY_PI);
    float2 dx = float2((g.y * gx.x - g.x * gx.y) / (flat * UNITY_TWO_PI), gx.z / (sqrt(flat) * UNITY_PI));
    float2 dy = float2((g.y * gy.x - g.x * gy.y) / (flat * UNITY_TWO_PI), gy.z / (sqrt(flat) * UNITY_PI));
    return _MilkyWayTex.SampleGrad(sampler_linear_repeat_aniso8, uv, dx, dy).rgb * (_MilkyWayBrightness * MILKY_WAY_BRIGHTNESS);
}

float3 GetSunDisc(float3 dir, float3 sunDir, float pixelSize){
    float radius = 0.004675 * _SunDiscSize * GetIllusion(sunDir);
    float dist = length(dir - sunDir);
    float3 col = 0;
    [branch]
    if (dist < radius + pixelSize){
        float disc = smoothstep(radius + pixelSize, radius - pixelSize, dist);
        float rim = saturate(dist / max(radius, 1e-6));
        float3 darkening = pow(max(1 - rim * rim, 0.0001), float3(0.2, 0.25, 0.32));
        col = disc * darkening * 40 * _SunDiscStrength;
    }
    return col;
}

// rgb color, a how much of the sky behind it's covered
float4 GetMoon(float3 dir, float3 moonDir, float3 sunDir, float pixelSize){
    float illusion = GetIllusion(moonDir);
    float radius = 0.00456 * _MoonSize * illusion;
    float4 col = 0;
    // Only near the disc, so the rest of the sky skips its frame
    [branch]
    if (dot(dir, moonDir) > sqrt(max(1 - 1.12 * radius * radius, 0))){
        // Its north points at the celestial pole, so it turns across the sky like the real one
        float3 right = normalize(cross(GetDirection(_StarAzimuth, _StarTilt), moonDir) + float3(1e-5, 0, 0));
        float3 up = cross(moonDir, right);
        float2 p = float2(dot(dir, right), dot(dir, up)) / radius;
        float r2 = dot(p, p);
        [branch]
        if (r2 < 1.1 && dot(dir, moonDir) > 0){
            float edge = saturate((1 - sqrt(r2)) * radius / pixelSize + 0.5);
            float lod = max(0, log2(pixelSize * 512 / radius));
            float4 tex = _MoonTex.SampleLevel(sampler_linear_clamp, p * (0.5 / 1.02) + 0.5, lod);
            float3 normal = float3(p, sqrt(saturate(1 - r2)));
            float3 bumped = normalize(normal + float3((tex.gb - 0.5) * 1.25, 0) * saturate(normal.z * 3));
            float3 light = float3(dot(sunDir, right), dot(sunDir, up), -dot(sunDir, moonDir));
            if (_MoonPhaseSource == 1){
                float s, c;
                sincos(_MoonPhase * UNITY_TWO_PI, s, c);
                light = float3(s, 0, -c);
            }
            float nl = saturate(dot(bumped, light)) * saturate(dot(normal, light) * 8 + 0.3);
            float shade = 2 * nl / (nl + max(normal.z, 0.2));
            col.rgb = tex.r * tex.r * (shade + float3(0.004, 0.006, 0.01)) * _MoonTint * _MoonBrightness;
            col.a = edge;
            col.rgb *= edge;
        }
    }
    float dist = length(dir - moonDir) / illusion;
    col.rgb += _MoonTint * _MoonLightColor * (exp(-dist * 22) * 0.02 + exp(-dist * 5) * 0.006) * _MoonBrightness * _MoonGlow * (1 - col.a);
    return col;
}

// Everything past the atmosphere
float3 GetSpace(v2f i, float3 dir, float3 dirDX, float3 dirDY){
    float pixelSize = max(length(dirDX), length(dirDY)) * 0.5 + 1e-7;
    float3 col = 0;
    float night = i.moonDir.w;
    [branch]
    if (night > 0.001){
        float3 starDir = GetStarDirection(dir);
        float3 starDX = GetStarDirection(dirDX);
        float3 starDY = GetStarDirection(dirDY);
        [branch]
        if (_StarsToggle == 1){
            float3 milkyWay = GetMilkyWay(starDir, starDX, starDY);
            col += (GetStars(starDir, pixelSize * 2, dir.y) + milkyWay * night) * night;
        }
    }
    col += GetSunDisc(dir, i.sunDir.xyz, pixelSize) * i.sunColor;
    SKYBOX_PRO_PLANETS(col, i, dir, dirDX, dirDY, night, pixelSize)
    [branch]
    if (_MoonToggle == 1){
        float4 moon = GetMoon(dir, i.moonDir.xyz, i.sunDir.xyz, pixelSize);
        col = col * (1 - moon.a) + moon.rgb;
    }
    SKYBOX_PRO_SPACE(col, i, dir, night, pixelSize)
    return col;
}

#endif
