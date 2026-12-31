#ifndef STANDARD_FRAG_INCLUDED
#define STANDARD_FRAG_INCLUDED

#if PARALLAX_DEPTH_ENABLED
float4 frag (v2f i, bool isFrontFace : SV_IsFrontFace, out float depth : SV_PARALLAX_DEPTH) : SV_Target {
#else
float4 frag (v2f i, bool isFrontFace : SV_IsFrontFace) : SV_Target {
#endif

    UNITY_SETUP_INSTANCE_ID(i);
    UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
    UNITY_APPLY_DITHER_CROSSFADE(i.pos.xy);

    InitializeDefaultSampler(defaultSampler, defaultDetailSampler);

    float3 viewDir, tangentViewDir;
    float3x3 tangentToWorld = ConstructTBNMatrix(i, isFrontFace);
    CalculateViewDirection(i, tangentToWorld, viewDir, tangentViewDir);
    #if WETNESS_ENABLED
        wetness = GetWetness(i.worldPos, i.normal);
    #endif
    float rayDistance = ApplyParallaxHeight(i, viewDir, isFrontFace);
    #if PARALLAX_DEPTH_ENABLED
        depth = GetParallaxDepth(i.pos.z, i.worldPos, viewDir, rayDistance);
    #endif
    InitializeStochasticSampling(i);

    // For triplanar
    // Easier to just make these global instead of making a struct and passing them around
    worldVertexPos = i.worldPos;
    worldVertexNormal = i.normal;
    localVertexPos = i.localPos;
    localVertexNormal = i.localNorm;

    InputData id = (InputData)0;
    InitializeInputData(i, id, tangentToWorld, isFrontFace);

    #if defined(_ALPHADITHER_ON)
        DitherClip(id.alpha, i.pos.xy);
        id.alpha = 1;
    #endif

    #if defined(_SUBSURFACE_ON)
        half shadow = UNITY_SHADOW_ATTENUATION(i, i.worldPos);
        shadow = FadeShadows(i.worldPos, i.lightmapUV, shadow);
        half falloff = GetLightFalloff(i, i.worldPos);
        float atten = falloff * shadow;
        half scatterAtten = falloff * lerp(1, shadow, _ScatterShadow);
    #else
        UNITY_LIGHT_ATTENUATION(atten, i, i.worldPos);
        atten = FadeShadows(i.worldPos, i.lightmapUV, atten);
        half scatterAtten = atten;
    #endif

    LightingData ld = (LightingData)0;
    InitializeLightingData(i, id, ld, viewDir, tangentViewDir, atten, scatterAtten);

    #if defined(LTCGI)
        CalculateLTCGI(i, id, ld);
    #endif
    #if defined(_AREALIT_ON)
        CalculateAreaLit(i, id, ld);
    #endif
    CalculateBRDF(i, id, ld);

    ApplyLighting(id, ld);

    float4 diffuse = id.diffuse;
    diffuse.a = id.alpha;
    diffuse.r += defaultSampler.r; // Stopping samplers from getting optimized out (these values are imperceptibly small)
    diffuse.r += defaultDetailSampler.r;

    if (_UnityFogToggle == 1){
        #if defined(_ALPHAPREMULTIPLY_ON) && defined(BASE_PASS)
            UNITY_APPLY_FOG_COLOR(i.fogCoord, diffuse, unity_FogColor * diffuse.a);
        #else
            UNITY_APPLY_FOG(i.fogCoord, diffuse);
        #endif
    }

    DebugView(i, id, ld, diffuse);
    
    return diffuse;
}

#endif