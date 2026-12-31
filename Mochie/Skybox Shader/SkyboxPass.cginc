#ifndef SKYBOX_PASS_INCLUDED
#define SKYBOX_PASS_INCLUDED

// The maps have to stay in this pass, since Unity crashes when a custom render texture's pass is missing
#if defined(SKYBOX_CACHE) || defined(_DRAW_GUIDE) || defined(_DRAW_LIGHT)
    #include "SkyboxMaps.cginc"
#else
    v2f vert (appdata v){
        v2f o = (v2f)0;
        UNITY_SETUP_INSTANCE_ID(v);
        UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
        o.pos = UnityObjectToClipPos(v.vertex);
        o.dir = mul((float3x3)unity_ObjectToWorld, v.vertex.xyz);
        #if !defined(MOBILE_CUBEMAP)
            SetupLighting(o);
            SKYBOX_PRO_VERT(o)
            #if defined(SKYBOX_MOBILE)
                SetupMobileAir(o);
            #elif defined(_CACHED_ON)
                SetupSkyMap(o);
            #endif
        #endif
        return o;
    }

    float4 frag (v2f i) : SV_Target {
        UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
        float3 dir = normalize(i.dir);
        #if defined(MOBILE_CUBEMAP)
            float3 col = _MobileCubemap.Sample(sampler_MobileCubemap, dir).rgb;
        #else
            #if defined(SKYBOX_MOBILE)
                float3 col = GetMobileSky(i, dir);
            #else
                float3 col = GetSky(i, dir, i.pos.xy);
            #endif
            col = ApplyTonemapping(col * _Exposure);
            col = ApplyFiltering(col);
            col = ApplyDither(col, i.pos.xy);
        #endif
        return float4(col, 1);
    }
#endif

#if defined(SKYBOX_PRO)
    #include "Assets/Mochie Pro/Skybox Shader/SkyboxProMaps.cginc"
#endif

#endif