#ifndef MOCHIE_MOBILE_SAMPLER_INCLUDED
#define MOCHIE_MOBILE_SAMPLER_INCLUDED

// D3D11 allows 16 samplers, and Light Volumes, AreaLit and LTCGI take 7 of them, so these share one
// Include before AutoLight.cginc
#if defined(SHADER_API_D3D11)
    SamplerState sampler_mochie_trilinear_clamp;

    // LTCGI
    #define LTCGI_SAMPLER sampler_mochie_trilinear_clamp
    #define LTCGI_SAMPLER_RAW _mochie_trilinear_clamp

    // Shadowmask
    #if !defined(LIGHTMAP_ON)
        #define samplerunity_ShadowMask sampler_mochie_trilinear_clamp
    #elif !defined(BAKERY_RNM)
        #define samplerunity_ShadowMask samplerunity_Lightmap
    #endif

    // Screen space shadows
    #undef UNITY_DECLARE_SCREENSPACE_SHADOWMAP
    #undef UNITY_SAMPLE_SCREEN_SHADOW
    #if defined(UNITY_STEREO_INSTANCING_ENABLED)
        #define UNITY_DECLARE_SCREENSPACE_SHADOWMAP(tex) Texture2DArray tex
        #define UNITY_SAMPLE_SCREEN_SHADOW(tex, uv) tex.Sample(sampler_mochie_trilinear_clamp, float3((uv).xy / (uv).w, (float)unity_StereoEyeIndex)).r
    #else
        #define UNITY_DECLARE_SCREENSPACE_SHADOWMAP(tex) Texture2D tex
        #define UNITY_SAMPLE_SCREEN_SHADOW(tex, uv) tex.Sample(sampler_mochie_trilinear_clamp, (uv).xy / (uv).w).r
    #endif
#endif

#endif // MOCHIE_MOBILE_SAMPLER_INCLUDED
