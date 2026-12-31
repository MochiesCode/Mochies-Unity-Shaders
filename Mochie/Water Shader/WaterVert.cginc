#ifndef WATER_VERT_INCLUDED
#define WATER_VERT_INCLUDED

// Precise, so every pass that moves the surface puts it in exactly the same place: otherwise the compiler fuses the math differently
// per pass, and the slivers tessellation makes cover different pixels in the depth prepass, the waterline and the surface
float3 GetDisplacedVertex(GerstnerWaves waves, float3 vertex, out float2 rest){
    WATER_PRO_OCEAN_WAVES(waves)
    rest = GetRestPos(vertex, mul(unity_ObjectToWorld, float4(vertex, 1)).xyz);
    WaterSurface s = GetWaterSurface(waves, rest, WATER_PRO_VERTEX_LOD, false);
    precise float3 displaced = vertex + WaveOffsetToObject(s.offset);
    return displaced;
}

#if defined(WATER_DEPTH_PASS)

v2f vertDepth (appdata v){
    v2f o = (v2f)0;
    UNITY_SETUP_INSTANCE_ID(v);
    UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
    WATER_PRO_OCEAN(v)
    float2 rest;
    precise float4 pos = UnityObjectToClipPos(GetDisplacedVertex(GetGerstnerWaves(), v.vertex.xyz, rest));
    o.pos = pos;
    if (v.marker.w > 1.5)
        o.pos = 0;
    return o;
}

float4 fragDepth (v2f i) : SV_Target {
    return 0;
}

#if defined(WATER_SHADOW_PASS)
float _TransparencyMode;

struct v2fShadow {
    V2F_SHADOW_CASTER;
    UNITY_VERTEX_OUTPUT_STEREO
};

// Unity draws this pass even with the material's ShadowCaster pass off, so transparent water collapses it here
v2fShadow vertShadow (appdata v){
    v2fShadow o = (v2fShadow)0;
    UNITY_SETUP_INSTANCE_ID(v);
    UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
    WATER_PRO_OCEAN(v)
    float2 rest;
    v.vertex.xyz = GetDisplacedVertex(GetGerstnerWaves(), v.vertex.xyz, rest);
    TRANSFER_SHADOW_CASTER(o)
    if (v.marker.w > 1.5 || _TransparencyMode != 0)
        o.pos = 0;
    return o;
}

float4 fragShadow (v2fShadow i) : SV_Target {
    SHADOW_CASTER_FRAGMENT(i)
}
#endif

#else

float2 GetUVSet(appdata v, int set){
    return set == 0 ? v.uv : set == 1 ? v.uv1 : set == 2 ? v.uv2 : v.uv3;
}

void SetDrawValues(inout v2f o, GerstnerWaves waves){
    #if !defined(WATER_DRAW_VALUES_PER_PIXEL)
    o.wave0 = waves.wave[0];
    o.wave1 = waves.wave[1];
    o.wave2 = waves.wave[2];
    o.wave3 = waves.wave[3];
    WaterLight light = GetWaterLight();
    o.lightSun = float4(light.sun, light.sunLit);
    o.lightSky = float4(light.sky, light.sunShare);
    o.lightDir = float4(light.dir, light.disc.y);
    o.absorption = float4(GetAbsorptionPerMeter(), light.disc.x);
    o.frame = GetSurfaceFrame();
    #endif
}

v2f vert (appdata v){
    v2f o = (v2f)0;
    UNITY_SETUP_INSTANCE_ID(v);
    UNITY_TRANSFER_INSTANCE_ID(v, o);
    UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
    WATER_PRO_OCEAN(v)
    GerstnerWaves waves = GetGerstnerWaves();
    float2 rest;
    float3 vertex = GetDisplacedVertex(waves, v.vertex.xyz, rest);
    precise float4 pos = UnityObjectToClipPos(vertex);
    o.pos = pos;
    o.worldPos = mul(unity_ObjectToWorld, float4(vertex, 1)).xyz;
    o.rest = float4(rest, v.uv);
    o.uvExtra = float4(GetUVSet(v, _FlowMapUV), TRANSFORM_TEX(GetUVSet(v, _FoamMapUVSet), _FoamMap));
    float foam = dot(v.color, float4(_FoamVertexColorChannel == 0, _FoamVertexColorChannel == 1, _FoamVertexColorChannel == 2, _FoamVertexColorChannel == 3));
    o.vertexValues = float2(foam, mul(unity_ObjectToWorld, float4(v.vertex.xyz, 1)).y);
    o.uvGrab = ComputeGrabScreenPos(o.pos);
    #if defined(_REFLECTIONS_MIRROR_ON)
        o.reflUV = ComputeNonStereoScreenPos(o.pos);
    #endif
    #if defined(LIGHTMAP_ON)
        o.lightmapUV = v.uv1 * unity_LightmapST.xy + unity_LightmapST.zw;
    #endif
    UNITY_TRANSFER_FOG(o, o.pos);
    #if defined(NETWORK_TIME_INTERPOLATED)
        o.networkTime = GetTime().y;
    #endif
    SetDrawValues(o, waves);
    if (v.marker.w > 1.5)
        o.pos = 0;
    return o;
}

#endif

#endif // WATER_VERT_INCLUDED
