#ifndef WATER_VISIBILITY_INCLUDED
#define WATER_VISIBILITY_INCLUDED

// Whether the sun and the sky reach a point at or under the surface: the realtime shadow map when the sun has one, the water
// map's baked sun casters when it was baked for this sun, else lit

#if !defined(WATER_DEPTH_PASS)

// Transparent water never gets SHADOWS_SCREEN, so the directional light's cascades are still bound here. They belong to the last
// directional light that drew shadows, so a check makes sure they look along this sun. Opaque water's surface gets the screen's
// shadows in their place (WaterLightmap.cginc), so there the water map's sun casters stand in for them
#if defined(WATER_SCREEN_SHADOWS) && defined(_OPAQUE_MODE_ON)

bool RealtimeShadowMatches(float3 lightDir){
    return false;
}

float GetRealtimeSunVisibility(float3 position, out bool inRange){
    inRange = false;
    return 1;
}

#else

UNITY_DECLARE_SHADOWMAP(_ShadowMapTexture);

bool RealtimeShadowMatches(float3 lightDir){
    float3 depthAxis = unity_WorldToShadow[0][2].xyz;
    return abs(dot(depthAxis, lightDir)) > 0.999 * length(depthAxis);
}

float GetRealtimeSunVisibility(float3 position, out bool inRange){
    float3 fromCenter0 = position - unity_ShadowSplitSpheres[0].xyz;
    float3 fromCenter1 = position - unity_ShadowSplitSpheres[1].xyz;
    float3 fromCenter2 = position - unity_ShadowSplitSpheres[2].xyz;
    float3 fromCenter3 = position - unity_ShadowSplitSpheres[3].xyz;
    float4 distances2 = float4(dot(fromCenter0, fromCenter0), dot(fromCenter1, fromCenter1), dot(fromCenter2, fromCenter2), dot(fromCenter3, fromCenter3));
    bool4 inside = distances2 < unity_ShadowSplitSqRadii;
    int cascade = inside.x ? 0 : inside.y ? 1 : inside.z ? 2 : 3;
    inRange = any(inside);
    float3 coord = mul(unity_WorldToShadow[cascade], float4(position, 1)).xyz;
    return lerp(_LightShadowData.r, 1, UNITY_SAMPLE_SHADOW(_ShadowMapTexture, coord));
}

#endif

// The water map, on the water's xz grid at its surface height, in two textures. The coarse one's r is the sky view: how much
// of the sky's light gets into the water under a point past what's over it, its g the depth scale, a smooth upper bound of
// the seabed, its b the seabed's depth straight down and its a the distance to the water's edge. The moments hold the sun casters on a finer grid: 4 moments of one depth per texel (Peters and Klein 2015),
// stored with their 16-bit transform. z is 0 where something above the surface blocks the sun ray through a point, else the
// first caster under the surface along it, scaled so the surface is 0.01 and the depth scale is 1. Their mipmaps average the
// depths' distribution over each patch. x of the moments' info is 1 with them, 0 without. The coarse texture and its uv are
// declared with the waves (WaterSurface.cginc), whose Edge Calm reads its a
float4 _WaterMap_TexelSize;
float4 _WaterSunMapDir;
float _WaterMapHeight;
MOCHIE_DECLARE_TEX2D_NOSAMPLER(_WaterMapMoments);
float4 _WaterMapMoments_TexelSize;
float4 _WaterMapMomentsInfo;

bool WaterSunMapMatches(float3 lightDir){
    return _WaterSunMapDir.w > 0 && _WaterMapMomentsInfo.x > 0 && dot(lightDir, _WaterSunMapDir.xyz) > 0.9999;
}

float GetWaterMapTexelMeters(){
    return 1 / max(_WaterMapUV.x * _WaterMap_TexelSize.z, 1e-5);
}

float GetMomentTexelMeters(){
    return 1 / max(_WaterMapUV.x * _WaterMapMoments_TexelSize.z, 1e-5);
}

// The lowest and highest share of a patch's casters shallower than depth that any depths with these 4 moments could give
// (Hamburger 4MSM), with depth spread evenly over spread either side, which the moments take by blurring the depths by as
// much. Both are exact where a patch holds one or two depths
float2 GetMomentShadow(float4 stored, float depth, float spread){
    float4 b = mul(stored - float4(0.035955884801, 0, 0, 0), float4x4(
        0.2227744146, 0.1549679261, 0.1451988946, 0.163127443,
        0.0771972861, 0.1394629426, 0.2120202157, 0.2591432266,
        0.7926986636, 0.7963415838, 0.7258694464, 0.6539092497,
        0.0319417555, -0.1722823173, -0.2758014811, -0.3376131734));
    float s2 = spread * spread;
    b += float4(0, s2 / 3, b.x * s2, 2 * b.y * s2 + s2 * s2 / 5);
    b = lerp(b, 0.5, 6e-5);
    float L32D22 = mad(-b.x, b.y, b.z);
    float D22 = mad(-b.x, b.x, b.y);
    float varianceSq = mad(-b.y, b.y, b.w);
    float D33D22 = dot(float2(varianceSq, -L32D22), float2(D22, L32D22));
    float invD22 = 1 / D22;
    float L32 = L32D22 * invD22;
    float3 c = float3(1, depth, depth * depth);
    c.y -= b.x;
    c.z -= b.y + L32 * c.y;
    c.y *= invD22;
    c.z *= D22 / D33D22;
    c.y -= L32 * c.z;
    c.x -= dot(c.yz, b.xy);
    float p = c.y / c.z;
    float q = c.x / c.z;
    float r = sqrt(max(p * p * 0.25 - q, 0));
    float z1 = -p * 0.5 - r;
    float z2 = -p * 0.5 + r;
    float4 pick = z2 < depth ? float4(z1, depth, 1, 1) : (z1 < depth ? float4(depth, z1, 0, 1) : 0);
    float lower = pick.z + pick.w * (pick.x * z2 - b.x * (pick.x + z2) + b.y) / ((z2 - pick.y) * (depth - z1));
    float own = (b.y - b.x * (z1 + z2) + z1 * z2) / ((depth - z1) * (depth - z2));
    return saturate(float2(lower, lower + own));
}

// The depth scale, which changes over meters, so it's read at a 2 m mip
float GetMomentScale(float2 entry){
    float2 uv = entry * _WaterMapUV.xy + _WaterMapUV.zw;
    float mip = log2(max(2 / GetWaterMapTexelMeters(), 1));
    return max(MOCHIE_SAMPLE_TEX2DARRAY_LOD(_WaterMap, float3(uv, 0), mip).g, 0.1);
}

// A point's sun past the casters, from the moments' finest mip. A surface's own depth is a caster there too, so this takes the
// lower bound, which leaves a point at a caster's depth lit. Just past a caster it fades in over about 1% of the depth scale
float GetBakedSunVisibility(float3 position, float3 lightDir){
    float depth = max(_WaterMapHeight - position.y, 0);
    float2 entry = position.xz + lightDir.xz * (depth / max(lightDir.y, 0.01));
    float2 uv = entry * _WaterMapUV.xy + _WaterMapUV.zw;
    float4 stored = _WaterMapMoments.SampleLevel(sampler_WaterMap, uv, 0);
    float shadow = GetMomentShadow(stored, 0.01 + 0.99 * max(depth - 0.02, 0) / GetMomentScale(entry), 0).x;
    return all(uv > 0) && all(uv < 1) ? 1 - shadow : 1;
}

// Under the surface the sun's shadows follow its straight ray, the way lightmaps and the realtime shadows on the seabed take it,
// so the caustics and shafts end where those shadows begin. The realtime shadow map holds every caster along that ray, above the
// water and under it, so the water map only fills in where the map doesn't reach. A point on a surface reads the water map off
// the surface along its normal: the map's texels next to it see the same surface higher or lower, which would shade it in steps
float GetSunVisibility(float3 position, float3 lightDir, float3 normal){
    float lit = 1;
    bool inRange = false;
    [branch]
    if (HasRealtimeSun() && RealtimeShadowMatches(lightDir))
        lit = GetRealtimeSunVisibility(position, inRange);
    [branch]
    if (!inRange)
        lit = WaterSunMapMatches(lightDir) ? GetBakedSunVisibility(position + normal * (1.5 * GetMomentTexelMeters()), lightDir) : 1;
    return lit;
}

bool HasSkyView(){
    return _WaterMapUV.x > 0;
}

// The seabed's depth straight under the water map's surface at a point
float GetWaterMapDepth(float2 xz){
    float2 uv = xz * _WaterMapUV.xy + _WaterMapUV.zw;
    return max(MOCHIE_SAMPLE_TEX2DARRAY_LOD(_WaterMap, float3(uv, 0), 0).b, 0);
}

#if defined(WATER_MOBILE)
float _TransparencyMode;

// Water Mobile's absorption pass (WaterMobileAbsorption.cginc) takes the fog's and absorption's colored share off
// what's behind before the surface draws. It needs transparent water and the water map's depth
bool HasMobileAbsorption(){
    return _TransparencyMode != 0 && _DepthEffectsToggle == 1 && HasSkyView() && (_FogToggle == 1 || _AbsorptionToggle == 1);
}
#endif

// How much of the sky's light reaches a point in the water past what's over it: the sky view over the patch of surface it
// sees the sky through, which widens with depth like Snell's window. The water's fog takes light from every side, and that
// patch's spread is 1.75 times the depth across
#define SKY_VIEW_SPREAD 1.75

float GetSkyVisibility(float3 position){
    float sky = 1;
    [branch]
    if (HasSkyView()){
        float depth = max(_WaterMapHeight - position.y, 0);
        float2 uv = position.xz * _WaterMapUV.xy + _WaterMapUV.zw;
        float mip = log2(max(SKY_VIEW_SPREAD * depth / GetWaterMapTexelMeters(), 1));
        float read = MOCHIE_SAMPLE_TEX2DARRAY_LOD(_WaterMap, float3(uv, 0), mip).r;
        sky = all(uv > 0) && all(uv < 1) ? read : 1;
    }
    return sky;
}

// The shafts: how much of a view's sunlight the water map's sun casters leave for its fog (x) and for the sun's glow (y), and
// how much skylight its sky view leaves (z). Volumetric Lighting turns the sun's shade on for both. The fog's is a fixed march
// spaced by how much of the view each part shows, so it gathers where the light comes from. A step's light comes in through a stretch of surface on one line, and it reads the casters'
// moments at the mip that's as long as that stretch, so it takes the share of the stretch they shade, from above the surface
// and under it. Thin shadows like a pier's plank gaps and a post's shadow under the water then come through smoothly instead of
// flickering between steps. A realtime shadow map can't be averaged like that, so the shafts only take the water map
#define SHAFT_STEPS 16
#define GLOW_STEPS 4

// The share of a stretch of surface around entry that lets the sun through to depth, with depth spread over spread either
// side, both in meters and scaled by the depth scale there. The point sits a little above its depth, so the seabed doesn't
// shade the water just over it
float GetShaftSunShare(float2 entry, float stretch, float depth, float spread, float scale){
    float2 uv = entry * _WaterMapUV.xy + _WaterMapUV.zw;
    float mip = log2(max(stretch * _WaterMapUV.x * _WaterMapMoments_TexelSize.z, 1));
    float4 stored = _WaterMapMoments.SampleLevel(sampler_WaterMap, uv, mip);
    float perMeter = 0.99 / scale;
    // The middle of the bounds, whose error is at most half the gap between them
    float shadow = dot(GetMomentShadow(stored, 0.01 + perMeter * depth - 0.003, perMeter * spread), 0.5);
    return all(uv > 0) && all(uv < 1) ? 1 - shadow : 1;
}

// The depth scale along a view, between the three points the shafts read it at
float GetScaleAlong(float t, float3 scaleAt, float3 scales){
    return t < scaleAt.y ? lerp(scales.x, scales.y, saturate((t - scaleAt.x) / max(scaleAt.y - scaleAt.x, 1e-5)))
        : lerp(scales.y, scales.z, saturate((t - scaleAt.y) / max(scaleAt.z - scaleAt.y, 1e-5)));
}

// The share of the sun the casters leave for the glow along a view. The glow's light comes down the bent sun ray, where the view
// sees the sun, so the march takes that ray's entries, with the fog's depth scales. A step that's half shaded hides the sun
// fully, so the soft map doesn't leave a faint sun behind what covers it
float GetGlowSunShare(float3 start, float3 dir, float len, float3 bent, float seen, float extinction, float3 scaleAt, float3 scales){
    float run = 1 / max(bent.y, 0.01);
    float2 entryStart = start.xz + bent.xz * ((_WaterMapHeight - start.y) * run);
    float2 entryStep = dir.xz - bent.xz * (dir.y * run);
    float entryRate = length(entryStep);
    float depthStart = _WaterMapHeight - start.y;
    float stepStart = 0;
    float sum = 0;
    [unroll]
    for (int s = 0; s < GLOW_STEPS; s++){
        float stepEnd = min(-log(1 - seen * (s + 1) / GLOW_STEPS) / extinction, len);
        float middle = -log(1 - seen * (s + 0.5) / GLOW_STEPS) / extinction;
        float share = GetShaftSunShare(entryStart + entryStep * middle, entryRate * (stepEnd - stepStart), depthStart - dir.y * middle, 0.5 * abs(dir.y) * (stepEnd - stepStart), GetScaleAlong(middle, scaleAt, scales));
        sum += saturate(share * 2 - 1);
        stepStart = stepEnd;
    }
    return sum / GLOW_STEPS;
}

float3 GetUnderwaterShafts(float3 start, float3 dir, float len, float3 lightDir){
    float3 shafts = 1;
    bool shaded = _VolumetricLighting == 1 && lightDir.y > 0.01 && WaterSunMapMatches(lightDir);
    float extinction = 0.693147 / max(_FogDistance, 0.001);
    float seen = 1 - exp(-extinction * min(len, 1e5));
    [branch]
    if (shaded){
        // Where on the surface the sun ray to each point of the view comes through: a straight line along the view
        float run = 1 / max(lightDir.y, 0.01);
        float2 entryStart = start.xz + lightDir.xz * ((_WaterMapHeight - start.y) * run);
        float2 entryStep = dir.xz - lightDir.xz * (dir.y * run);
        float entryRate = length(entryStep);
        float depthStart = _WaterMapHeight - start.y;
        // The depth scale at three points spread by how much of the view each part shows, and between them along the view
        float3 scaleAt = -log(1 - seen * float3(1, 3, 5) / 6) / extinction;
        float3 scales = float3(GetMomentScale(entryStart + entryStep * scaleAt.x), GetMomentScale(entryStart + entryStep * scaleAt.y), GetMomentScale(entryStart + entryStep * scaleAt.z));
        float stepStart = 0;
        float fogSum = 0;
        [loop]
        for (int s = 0; s < SHAFT_STEPS; s++){
            float stepEnd = min(-log(1 - seen * (s + 1) / SHAFT_STEPS) / extinction, len);
            float middle = -log(1 - seen * (s + 0.5) / SHAFT_STEPS) / extinction;
            // The step's share of light the sun casters leave, over its stretch of surface and its range of depths
            fogSum += GetShaftSunShare(entryStart + entryStep * middle, entryRate * (stepEnd - stepStart), depthStart - dir.y * middle, 0.5 * abs(dir.y) * (stepEnd - stepStart), GetScaleAlong(middle, scaleAt, scales));
            stepStart = stepEnd;
        }
        shafts.x = fogSum / SHAFT_STEPS;
        // The glow takes the fog's share away from the sun, and its own march where it's bright
        shafts.y = shafts.x;
        float3 bent = GetWaterLightDir(lightDir);
        float facing = dot(dir, bent);
        [branch]
        if (_FogSunGlow > 0 && facing > 0.42)
            shafts.y = lerp(shafts.y, GetGlowSunShare(start, dir, len, bent, seen, extinction, scaleAt, scales), smoothstep(0.42, 0.55, facing));
    }
    // The sky view changes slowly along a view, since deeper points read it over wider patches of the surface, so three reads
    // spread by how much of the view each part shows give its share
    [branch]
    if (HasSkyView()){
        float3 t = -log(1 - seen * float3(1, 3, 5) / 6) / extinction;
        shafts.z = (GetSkyVisibility(start + dir * t.x) + GetSkyVisibility(start + dir * t.y) + GetSkyVisibility(start + dir * t.z)) / 3;
    }
    return shafts;
}

#endif

#endif // WATER_VISIBILITY_INCLUDED
