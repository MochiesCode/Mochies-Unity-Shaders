#ifndef WATER_MOBILE_ABSORPTION_INCLUDED
#define WATER_MOBILE_ABSORPTION_INCLUDED

// Water Mobile's absorption pass. A premultiplied blend can only darken what's behind the water evenly, so this pass
// multiplies it by the fog's and absorption's colored share first, over the water map's depth. The surface pass after it only
// takes the surface's own share. Like the surface pass it draws over the depth prepass, so where the waves overlap on screen
// only the front one draws

SamplerState absorption_linear_repeat_sampler;

struct v2fAbsorption {
    float4 pos : SV_POSITION;
    float3 worldPos : TEXCOORD0;
    float4 rest : TEXCOORD1;
    float eyeDepth : TEXCOORD2;
    UNITY_FOG_COORDS(3)
    nointerpolation float3 up : TEXCOORD4;
    nointerpolation float3 absorption : TEXCOORD5;
    #if defined(NETWORK_TIME_INTERPOLATED)
        nointerpolation float networkTime : TEXCOORD6;
    #endif
    UNITY_VERTEX_OUTPUT_STEREO
};

// Without it every vertex lands on one point, so nothing draws
v2fAbsorption vertAbsorption (appdata v){
    v2fAbsorption o = (v2fAbsorption)0;
    UNITY_SETUP_INSTANCE_ID(v);
    UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
    [branch]
    if (HasMobileAbsorption() && v.marker.w < 1.5){
        float2 rest;
        float3 vertex = GetDisplacedVertex(GetGerstnerWaves(), v.vertex.xyz, rest);
        o.pos = UnityObjectToClipPos(vertex);
        o.worldPos = mul(unity_ObjectToWorld, float4(vertex, 1)).xyz;
        o.rest = float4(rest, v.uv);
        o.eyeDepth = o.pos.w;
        o.up = GetSurfaceFrame().xyz;
        o.absorption = GetAbsorptionPerMeter();
        #if defined(NETWORK_TIME_INTERPOLATED)
            o.networkTime = GetTime().y;
        #endif
        UNITY_TRANSFER_FOG(o, o.pos);
    }
    return o;
}

float4 fragAbsorption (v2fAbsorption i, bool isFrontFace : SV_IsFrontFace) : SV_Target {
    UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
    #if defined(NETWORK_TIME_INTERPOLATED)
        SetNetworkTime(i.networkTime);
    #endif
    float3 toCamera = _WorldSpaceCameraPos - i.worldPos;
    float depth = GetWaterMapDepth(i.worldPos.xz);
    // The same straight way through the water as the surface pass takes
    float depthPerDrop = depth / max(dot(toCamera, i.up), 0.001);
    float waterPath = length(toCamera) * depthPerDrop;
    float3 share = GetWaterAbsorption(i.absorption, waterPath, depth) * lerp(1, GetFogVisibility(waterPath), GetFogAmount());
    // Where the water fades to what's behind it, so does its share
    float fade = _Opacity;
    [branch]
    if (_OpacityMask_TexelSize.z > 4){
        float2 uv = IsWorldSpace() ? -i.rest.xy * abs(_GlobalTexCoordScaleWorld) : i.rest.zw * abs(_GlobalTexCoordScaleUV);
        fade *= MOCHIE_SAMPLE_TEX2D_SAMPLER(_OpacityMask, absorption_linear_repeat_sampler, TRANSFORM_TEX(uv, _OpacityMask) + _OpacityMaskScroll * (GetTime().y * 0.1)).r;
    }
    if (_EdgeFadeToggle == 1)
        fade *= GetEdgeFade(i.eyeDepth * depthPerDrop);
    // From below there's no water between the surface and what's behind it
    share = isFrontFace ? lerp(1, share, fade) : 1;
    // Unity's fog covers the water's own light, and what's behind already has its own
    UNITY_APPLY_FOG_COLOR(i.fogCoord, share, float4(1, 1, 1, 1));
    return float4(share, 1);
}

#endif // WATER_MOBILE_ABSORPTION_INCLUDED
